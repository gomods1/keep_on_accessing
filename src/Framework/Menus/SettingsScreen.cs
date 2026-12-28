using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using KomAccess.Audio;
using KomAccess.Core;
using KomAccess.Nav;
using KomAccess.Speech;
using UnityEngine;

namespace KomAccess.Menus
{
    /// <summary>
    /// The mod's settings, the same in both games. Opened from the "Accessibility settings" entry each mod adds to the game's own settings,
    /// or with F4. Changes apply and save at once.
    /// </summary>
    public sealed class SettingsScreen : ModScreen
    {
        public static bool Open;
        public override string Id => "mod_settings";
        public override int Priority => 100;
        public override string Name => Loc.T("set_title");
        protected override float RebuildInterval => 0f;
        public override bool IsActive() => Open;
        public static NavItem EntryItem() => new NavItem("mod_settings_entry", () => Loc.T("set_entry")) { Activate = () => { Open = true; return null; } };

        private static string OnOff(bool b) => Loc.T(b ? "ui_checked" : "ui_unchecked");
        private static NavItem Toggle(string id, ConfigEntry<bool> e) => new NavItem(id, () => Loc.T("ui_checkbox", Loc.T("set_" + id), OnOff(e.Value)))
        {
            Activate = () => { e.Value = !e.Value; ModConfig.Save(); return OnOff(e.Value); },
            Details = () => new List<string> { Loc.T("set_" + id + "_help") },
        };
        private static NavItem Number(string id, ConfigEntry<int> e, int min, int max, int step, Action after = null) => new NavItem(id, () => Loc.T("ui_slider", Loc.T("set_" + id), e.Value))
        {
            Adjust = d => { e.Value = Math.Max(min, Math.Min(max, e.Value + d * step)); ModConfig.Save(); after?.Invoke(); return e.Value.ToString(); },
            Details = () => new List<string> { Loc.T("set_" + id + "_help") },
        };

        protected override List<NavSection> BuildSections()
        {
            var mining = new NavSection("mining", () => Loc.T("set_sec_mining"));
            mining.Add(Toggle("cues", ModConfig.CuesEntry));
            mining.Add(Number("cue_volume", ModConfig.CueVolumeEntry, 0, 100, 10, () => Cues.Play("rock")));
            mining.Add(Number("hand_speed", ModConfig.HandSpeedEntry, 1, 10, 1));
            mining.Add(Toggle("time", ModConfig.TimeEntry));
            mining.Add(Toggle("automine", ModConfig.AutoMineEntry));
            var sounds = new NavSection("sounds", () => Loc.T("set_sec_sounds"));
            foreach (var c in new[] { "rock", "ore", "full", "treasure", "edge", "none", "tick" })
                sounds.Add(new NavItem("cue_" + c, () => Loc.T("cue_" + c)) { Activate = () => { Cues.Play(c); return null; } });
            var speech = new NavSection("speech", () => Loc.T("set_sec_speech"));
            speech.Add(Toggle("hints", ModConfig.HintsEntry));
            speech.Add(Toggle("braille", ModConfig.BrailleEntry));
            speech.Add(new NavItem("lang", () => Loc.T("ui_selector", Loc.T("set_language"), LangName(ModConfig.LanguageEntry.Value)))
            {
                Adjust = dir =>
                {
                    var codes = new List<string> { "auto" };
                    foreach (var t in Loc.AllTables) codes.Add(t.Key);
                    int i = codes.IndexOf(ModConfig.LanguageEntry.Value);
                    i = ((i < 0 ? 0 : i) + dir + codes.Count) % codes.Count;
                    ModConfig.LanguageEntry.Value = codes[i];
                    ModConfig.Save();
                    return LangName(codes[i]);
                },
                Details = () => new List<string> { Loc.T("set_language_help") },
            });
            var close = new NavSection("close", () => Loc.T("set_sec_close"));
            close.Add(new NavItem("close", () => Loc.T("set_close")) { Activate = () => { Close(); return null; } });
            return new List<NavSection> { mining, sounds, speech, close };
        }

        private static string LangName(string code)
        {
            switch (code)
            {
                case "en": return "English";
                case "de": return "Deutsch";
                case "fr": return "Français";
                case "it": return "Italiano";
                case "es": return "Español";
                case "pt-br": return "Português";
                case "ru": return "Русский";
                case "pl": return "Polski";
                case "tr": return "Türkçe";
                case "zh-hans": return "简体中文";
                case "ja": return "日本語";
                case "ko": return "한국어";
                default: return Loc.T("set_lang_auto");
            }
        }

        private static void Close()
        {
            Open = false;
            Keys.ModalFrame = Time.frameCount;
            Say.Text(Loc.T("set_closed"));
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt || !(Keys.Down(KeyCode.Escape) || Keys.Down(KeyCode.Backspace))) return false;
            Close();
            return true;
        }
    }
}
