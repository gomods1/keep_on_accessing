using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KomAccess.Core;
using KomAccess.Nav;
using KomAccess.Speech;
using KomAccess.Ui;
using TMPro;
using UnityEngine;

namespace KomAccess.Kom1
{
    public sealed partial class Host
    {
        // In this game's object names "silver" is what the player knows as iron (Lang/en.txt: mat_silver).
        private static readonly string[] Mats = { "gold", "copper", "iron", "silver", "cobalt", "uranium", "ismium", "iridium", "painite" };
        public override string[] Materials => Mats;
        public override Type TooltipType => typeof(Tooltip);

        private static T One<T>(ref T cache) where T : UnityEngine.Object => cache != null ? cache : cache = UnityEngine.Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
        private static Tutorial _tut; public static Tutorial Tut => One(ref _tut);
        private static TheAnvil _anvil; public static TheAnvil Anvil => One(ref _anvil);
        private static TheMine _mine; public static TheMine Mine => One(ref _mine);
        private static LevelMechanics _level; public static LevelMechanics Level => One(ref _level);
        private static SkillTree _tree; public static SkillTree Tree => One(ref _tree);
        private static Artifacts _art; public static Artifacts Art => One(ref _art);
        private static LocalizationScript _loc; public static LocalizationScript Words => One(ref _loc);
        private static TheEnding _end; public static TheEnding End => One(ref _end);

        private static bool AtTitle => UiKit.On(Menu.startScreenCanvas);
        private static bool InHub => !AtTitle && UiKit.On(Menu.theMainMenu) && !MainMenu.isInTransition;
        /// <summary>A panel of the hub or a round: the title screen lies over panels that are already switched on beneath it.</summary>
        private static GameObject Behind(GameObject g) => AtTitle || MainMenu.isInTransition ? null : g;

        public override double HoverPrice => LocalizationScript.currentHoverPrice;

        public override double Owned(string mat)
        {
            switch (mat)
            {
                case "gold": return GoldAndOreMechanics.totalGoldBars;
                case "copper": return GoldAndOreMechanics.totalCopperBars;
                case "iron": return GoldAndOreMechanics.totalIronBars;
                case "cobalt": return GoldAndOreMechanics.totalCobaltBars;
                case "uranium": return GoldAndOreMechanics.totalUraniumBars;
                case "ismium": return GoldAndOreMechanics.totalIsmiumBar;
                case "iridium": return GoldAndOreMechanics.totalIridiumBars;
                case "painite": return GoldAndOreMechanics.totalPainiteBars;
                default: return 0;
            }
        }

        public override string Money()
        {
            var l = new List<string>();
            foreach (var m in Mats) if (Owned(m) >= 1) l.Add(FormatNumbers.FormatPoints(Math.Floor(Owned(m))) + " " + Loc.T("mat_" + m));
            return l.Count > 0 ? string.Join(", ", l.ToArray()) : Loc.T("own_none");
        }

        public override List<string> Status()
        {
            var l = new List<string> { Money() };
            l.Add(Loc.T("st_level", LevelMechanics.level, UiKit.Raw(Level.needToReachText)));
            l.Add(Loc.T("st_points", LevelMechanics.totalTalentPoints));
            l.Add(Loc.T("st_pickaxe", UiKit.Raw(Anvil.equippedPickaxeName)));
            l.Add(Loc.T("st_round", SkillTree.mineSessionTime, SkillTree.totalRocksToSpawn));
            return l;
        }

        public override void Register()
        {
            var hub = new Hub
            {
                Tabs = () => new[] { Menu.skillTreeBtnUI, Menu.talentsBtnUI, Menu.theAnimBtnUI, Menu.theMineBtnUI, Menu.artifactsBtnU }.Select(b => b.gameObject),
                IsOpen = g => g == Menu.skillTreeBtnUI.gameObject ? MainMenu.isInUpgrades : g == Menu.talentsBtnUI.gameObject ? MainMenu.isInTalents : g == Menu.theAnimBtnUI.gameObject ? MainMenu.isInTheAnvil
                    : g == Menu.theMineBtnUI.gameObject ? MainMenu.isInTheMine : MainMenu.isInArtifacts,
                Mine = () => Menu.keepOnMiningBtnUI.gameObject,
                Tools = () => new[] { Tree.endingButton, Menu.statsBtnUI.gameObject, Menu.settingsBtnUI.gameObject },
            };
            void Panel(string id, int prio, Func<GameObject> root, string title = null, Action<PanelScreen> set = null) { var p = new PanelScreen(id, prio, root, title); set?.Invoke(p); ScreenRouter.Register(p); }

            Panel("reset", 90, () => Menu.resetFrame, null, p => p.First = Menu.resetNoBtn.name);
            Panel("settings", 80, () => Menu.settingsFrame, "scr_settings", p => { p.ReadAll = false; p.CloseButton = () => Menu.closeSettingsBtn.gameObject; p.Extra = () => new[] { Menus.SettingsScreen.EntryItem() }; });
            Panel("credits", 80, () => Menu.creditsFrame, null, p => p.CloseButton = () => Menu.creditsExitBtn);
            Panel("stats", 80, () => Menu.statsFrame, "scr_stats", p => { p.ReadAll = false; p.Columns = true; p.CloseButton = () => Menu.statsExitBtn; });
            Panel("endless", 78, () => Tree.endlessUpgradesPopUp);
            // The keyboard's own way to do what these texts explain with the mouse comes after them.
            Panel("tut_mining", 75, () => Behind(Tut.miningSessionTutorialFrame), null, p => p.Append = () => Loc.T("tut_mining_keys"));
            Panel("tut_ore", 75, () => Behind(Tut.oreAndCraftingTurotialFrame));
            Panel("tut_talent", 75, () => Behind(Tut.talentTurotialFrame));
            Panel("tut_anvil", 75, () => Behind(Tut.theAnvilTutorialFrame), null, p => p.Append = () => Loc.T("tut_anvil_keys"));
            Panel("tut_mine", 75, () => Behind(Tut.theMineTutorialFrame));
            Panel("tut_artifact", 75, () => Behind(Tut.artifactTutorialFrame));
            Panel("artifact_found", 70, () => Behind(Art.artifactFoundFrame));
            Panel("ending_craft", 74, () => End.craftButton.gameObject.activeInHierarchy ? End.craftButton.gameObject.transform.parent.gameObject : null, "end_craft", p => p.Append = () => Loc.T("end_craft_desc"));
            Panel("ending_credits", 74, () => End.creditsBlackFrame);
            Panel("results", 60, () => Behind(Rocks.timeIsUpFrame), null, p => { p.Settled = () => SetRockScreen.isInSessionEndFrame; p.First = Rocks.keepMiningButton.name; });
            Panel("title", 55, () => MainMenu.isInTransition ? null : Menu.startScreenCanvas, "scr_title", p => { p.ReadAll = false; p.First = Menu.playBtnMainMenu.name; });

            ScreenRouter.Register(new TreePage(hub, () => InHub && MainMenu.isInUpgrades, () => Menu.skillTreeBtnUI.gameObject,
                () => Menu.skillTreeScreen.GetComponentsInChildren<Tooltip>(false).Where(t => t.isSkillTreeBtn).Select(t => t.gameObject),
                () => new TreePage.Labels { Name = Words.skillTreeName_text, Desc = Words.skillTreeDesc_text, Price = Words.skillTreePrice_text, Count = Words.skillTreePurchased_text }));
            ScreenRouter.Register(new TalentPage(hub));
            ScreenRouter.Register(new AnvilPage(hub));
            ScreenRouter.Register(new MinePage(hub));
            ScreenRouter.Register(new ArtifactPage(hub));
        }

        private bool _big;
        private int _lvl = -1;
        public override void Tick()
        {
            AnvilPage.TickCraft();
            bool big = SetRockScreen.isInEnding && SetRockScreen.isInMiningSession && !TheEnding.bigRockBroken;
            if (big && !_big) Say.Event(Loc.T("end_rock_desc"));
            _big = big;
            int now = LevelMechanics.level;
            if (_lvl >= 0 && now == _lvl + 1) Say.Live("level", Loc.T("ev_level", now, LevelMechanics.didLevelUpTotalTalentPoints), 6f, 5, true);
            _lvl = now;
        }

        internal sealed class TalentPage : TabPage
        {
            public TalentPage(Hub hub) : base(hub, "talents", () => InHub && MainMenu.isInTalents, () => Menu.talentsBtnUI.gameObject) { }

            private bool _shown, _choosing;
            protected override void OnEnter() { _shown = LevelMechanics.isTalentCardsShown; _choosing = LevelMechanics.isInChoose1; }

            /// <summary>The cards turn over by themselves about a second after the button, and the chosen one flies to the others.</summary>
            protected override void OnUpdate()
            {
                if (LevelMechanics.isTalentCardsShown && !_shown)
                {
                    Rebuild(false);
                    Say.Text(UiKit.Joined(Level.choose1Parent));
                    Nav.AnnounceCurrent(withSection: true);
                }
                if (_choosing && !LevelMechanics.isInChoose1)
                {
                    Rebuild(false);
                    Say.Text(Loc.T("tal_chosen", UiKit.Raw(Level.talentLevelText)));
                    Nav.AnnounceCurrent();
                }
                _shown = LevelMechanics.isTalentCardsShown;
                _choosing = LevelMechanics.isInChoose1;
            }

            protected override void Content(List<NavSection> l)
            {
                var c = new NavSection("cards", () => Loc.T("tal_sec_cards"));
                if (LevelMechanics.isInChoose1)
                {
                    foreach (var x in Level.storeCard)
                    {
                        if (!UiKit.On(x) || LevelMechanics.isTalentCardsShown == false) continue;
                        var card = x;
                        c.Add(UiKit.Item(card, () => TextClean.Sentences(UiKit.Texts(card))));
                    }
                    if (c.Items.Count == 0) c.Add(NavItem.Text("wait", () => Loc.T("tal_wait")));
                }
                else if (LevelMechanics.cardsLeft == 0) c.Add(NavItem.Text("all", () => UiKit.Joined(Level.allTalentCardsChosenBlockBtn)));
                else c.Add(UiKit.Item(Menu.revealTalentCards.gameObject, () => UiKit.Joined(Menu.revealTalentCards.gameObject) + ", " + Loc.T("st_points", LevelMechanics.totalTalentPoints)));
                l.Add(c);
                var own = new NavSection("own", () => Loc.T("tal_sec_own"));
                foreach (var t in Menu.unlockedTalentsParet.GetComponentsInChildren<Tooltip>(false)) own.Add(TipItem(t.gameObject));
                l.Add(own);
                l.Add(Lines("level", () => Loc.T("tal_sec_level"), new[] { UiKit.Raw(Level.talentLevelText) + " " + UiKit.Raw(Level.rockDurabilityTooltipText), Loc.T("st_level", LevelMechanics.level, UiKit.Raw(Level.needToReachText)) }));
            }
        }

        internal sealed class AnvilPage : TabPage
        {
            public AnvilPage(Hub hub) : base(hub, "anvil", () => InHub && MainMenu.isInTheAnvil, () => Menu.theAnimBtnUI.gameObject) { }
            protected override string FirstFocus => "pick" + Math.Min(13, Newest() + 1);

            private static object F(string name) => typeof(TheAnvil).GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance)?.GetValue(Anvil);
            private static bool Is(int i, string what) => F("pickaxe" + (i + 1) + "_" + what) is bool b && b;
            private static int Newest() { int n = 0; for (int i = 0; i < 14; i++) if (Is(i, "crafted")) n = i; return n; }

            /// <summary>Turns the game's own pickaxe wheel to this one; it shows the name and the numbers.</summary>
            private static void Turn(int i)
            {
                for (int guard = 0; guard < 14 && Anvil.pickaxeNumber != i; guard++) Anvil.PickaxeSlection(Anvil.pickaxeNumber < i);
            }

            private static List<KeyValuePair<string, double>> Price(int i)
            {
                var l = new List<KeyValuePair<string, double>>();
                foreach (var m in Mats)
                    if (F("pickaxe" + (i + 1) + "_" + m + "Price") is double d && d > 0) l.Add(new KeyValuePair<string, double>(m, Math.Round(d * LevelMechanics.blacksmithDecrease)));
                return l;
            }

            private static string PriceText(int i) => string.Join(", ", Price(i).Select(p => FormatNumbers.FormatPoints(p.Value) + " " + Loc.T("mat_" + p.Key)).ToArray());
            private static bool CanPay(int i) => Price(i).All(p => Host.Current.Owned(p.Key) >= p.Value);

            private static string Label(int i)
            {
                Turn(i);
                string n = UiKit.Raw(Anvil.topPickaxeName);
                if (Is(i, "equipped")) return Loc.T("anv_equipped", n);
                if (Is(i, "crafted")) return Loc.T("anv_owned", n);
                string p = PriceText(i);
                return p.Length == 0 ? Loc.T("anv_no_price", n) : Loc.T(CanPay(i) ? "anv_can" : "anv_cannot", n, p);
            }

            protected override void Content(List<NavSection> l)
            {
                var s = new NavSection("pickaxes", () => Loc.T("anv_sec_pickaxes"));
                for (int k = 0; k < 14; k++)
                {
                    int i = k;
                    s.Add(new NavItem("pick" + i, () => Label(i))
                    {
                        Details = () => { Turn(i); return UiKit.Texts(Anvil.mineTime_displayText.transform.parent.gameObject); },
                        Activate = () => Press(i),
                    });
                }
                l.Add(s);
                if (UiKit.On(Anvil.skinRightBTN))
                {
                    var k = new NavSection("skin", () => Loc.T("anv_sec_skin"));
                    k.Add(new NavItem("skin", () => UiKit.Raw(Anvil.skinText)) { Adjust = d => { Anvil.SelectSkins(d > 0); return UiKit.Raw(Anvil.skinText); } });
                    l.Add(k);
                }
                var worn = new List<string> { UiKit.Raw(Anvil.equippedPickaxeName) };
                worn.AddRange(UiKit.Texts(Anvil.currentMineTime_text.transform.parent.gameObject));
                l.Add(Lines("worn", () => Loc.T("anv_sec_worn"), worn));
            }

            private static int _craft = -1;
            private static float _craftEnd;

            /// <summary>Equips or crafts. The game crafts while the right mouse button (or its on-screen button for phones) is held: the mod holds that button for the player.</summary>
            private static string Press(int i)
            {
                Turn(i);
                if (Is(i, "equipped")) return Loc.T("anv_already");
                if (_craft >= 0) return Loc.T("anv_busy");
                if (!Is(i, "crafted") && (Price(i).Count == 0 || !CanPay(i))) return Loc.T("anv_too_much", PriceText(i), Host.Current.Money());
                _craft = i;
                bool equip = Is(i, "crafted");
                _craftEnd = Time.unscaledTime + (equip ? 0.5f : 12f);
                CraftMobileButton.isPressing = true;
                return equip ? null : Loc.T("anv_crafting");
            }

            public static void TickCraft()
            {
                if (_craft < 0) return;
                int i = _craft;
                if (Is(i, "equipped")) { Release(); Say.Text(Loc.T("anv_now", UiKit.Raw(Anvil.equippedPickaxeName))); }
                else if (Is(i, "crafted") && !TheAnvil.isCurrentlyCrafting && !TheAnvil.isInCraftingAnim) CraftMobileButton.isPressing = true;
                else if (Is(i, "crafted")) CraftMobileButton.isPressing = false;
                if (_craft >= 0 && Time.unscaledTime > _craftEnd) { Release(); Say.Text(Loc.T("ui_cannot")); }
            }

            private static void Release() { _craft = -1; CraftMobileButton.isPressing = false; }
        }

        internal sealed class MinePage : TabPage
        {
            /// <summary>The game's own titles of these two are English in every language, so the mod says them.</summary>
            private static NavItem Upgrade(GameObject g, string key, Func<double> price) => new NavItem(key, () =>
                Loc.T(Current.Owned("gold") >= price() ? "tree_can" : "tree_cannot", Loc.T(key), FormatNumbers.FormatPoints(price()), Loc.T("mat_gold")))
            {
                Details = () => { UiKit.Unhover(); UiKit.Hover(g); return Tips.Lines(g).Skip(1).ToList(); },
                OnFocus = () => UiKit.Hover(g),
                Activate = () =>
                {
                    double was = price();
                    if (was > Current.Owned("gold")) return Loc.T("tree_too_much", FormatNumbers.FormatPoints(was), Loc.T("mat_gold"), Current.Money());
                    return UiKit.Click(g, () => Say.Text(Loc.T(price() > was ? "mine_bought" : "ui_cannot", FormatNumbers.FormatPoints(price()), Loc.T("mat_gold")))) ? null : Loc.T("ui_cannot");
                },
            };

            public MinePage(Hub hub) : base(hub, "mine", () => InHub && MainMenu.isInTheMine, () => Menu.theMineBtnUI.gameObject) { }

            protected override void Content(List<NavSection> l)
            {
                var s = new NavSection("mine", () => Loc.T("mine_sec"));
                if (!TheMine.isTheMineUnlocked) s.Add(UiKit.Item(Menu.unlockTheMineButton.gameObject));
                else
                {
                    s.Add(Upgrade(Mine.speedBUTTON, "mine_speed", () => TheMine.mineTimePrice));
                    s.Add(Upgrade(Mine.barsBUTTON, "mine_bars", () => TheMine.mineMaterialsPrice));
                    s.Add(NavItem.Text("progress", () => Loc.T("mine_progress", Mathf.RoundToInt(100f * Mine.mineSlider.normalizedValue))));
                }
                if (UiKit.On(Menu.bigRockButton)) s.Add(UiKit.Item(Menu.bigRockButton.gameObject));
                l.Add(s);
                var chances = new List<string>();
                foreach (var m in Mats)
                {
                    var t = typeof(TheMine).GetField(m + "Chance_text")?.GetValue(Mine) as TMP_Text;
                    string v = UiKit.Text(t);
                    if (!string.IsNullOrEmpty(v)) chances.Add(Loc.T("mat_" + m) + " " + v);
                }
                l.Add(Lines("chances", () => Loc.T("mine_sec_chances"), chances));
            }
        }

        internal sealed class ArtifactPage : TabPage
        {
            public ArtifactPage(Hub hub) : base(hub, "artifacts", () => InHub && MainMenu.isInArtifacts, () => Menu.artifactsBtnU.gameObject) { }

            protected override void Content(List<NavSection> l)
            {
                var s = new NavSection("artifacts", () => Loc.T("art_sec", Artifacts.artifactsFound));
                foreach (var t in Menu.artifactScreen.GetComponentsInChildren<Tooltip>(false).Where(t => t.isArtifact).OrderBy(t => t.artifactNumber)) s.Add(TipItem(t.gameObject));
                if (s.Items.Count == 0) s.Add(NavItem.Text("none", () => Loc.T("art_none")));
                l.Add(s);
            }
        }
    }
}
