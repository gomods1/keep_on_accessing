using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using KomAccess.Core;
using KomAccess.Mining;
using KomAccess.Ui;
using UnityEngine;

namespace KomAccess.WorldsGame
{
    [BepInPlugin("gomsen.keeponmining.worlds.access", "Keep on Mining Worlds Access", Version)]
    public sealed class Plugin : AccessPlugin
    {
        protected override GameHost CreateHost() => new Host();
    }

    /// <summary>Keep on Mining! - Worlds (Steam 4286550), as the framework sees it.</summary>
    public sealed partial class Host : GameHost
    {
        public override string Name => "Keep on Mining! Worlds";
        public override Type GameType => typeof(SetMiningSceen);
        public override long KnownAssemblySize => 2072064;
        public override bool Ready => DataPersistenceManager.instance != null && DataPersistenceManager.instance.gameDataJSON != null && TabScenes.playSound;
        public override string LangCode =>
            LocalizationScript.isFrench ? "fr" : LocalizationScript.isItalian ? "it" : LocalizationScript.isGerman ? "de" : LocalizationScript.isSpanish ? "es" : LocalizationScript.isJapanese ? "ja"
            : LocalizationScript.isKorean ? "ko" : LocalizationScript.isPolish ? "pl" : LocalizationScript.isPortugese ? "pt-br" : LocalizationScript.isRussian ? "ru"
            : LocalizationScript.isTurkish ? "tr" : LocalizationScript.isChinese ? "zh-hans" : "en";

        private static SetMiningSceen _mine;
        public static SetMiningSceen Mine => _mine != null ? _mine : _mine = UnityEngine.Object.FindAnyObjectByType<SetMiningSceen>(FindObjectsInactive.Include);

        private readonly WorldsField _field = new WorldsField();
        public override IMiningField Field => Mine != null ? _field : null;

        public override bool Busy => Transitions.isInTransition;

        public override string DevState() => "session " + SetMiningSceen.isInMiningSession + ", transition " + Transitions.isInTransition + ", main menu " + SettingsOptions.isInMainMenu
            + ", settings " + SettingsOptions.isInSettings + ", epilepsy " + SettingsOptions.isInEpilepsy + ", rocks " + SetMiningSceen.totalRocksOnScreen + ", world " + Worlds.levelSelected
            + ", time " + SetMiningSceen.timeLeft.ToString("0.0") + ", reach " + _field.Reach.ToString("0.00") + ", choosing " + Worlds.isInChooseCards;
    }

#if DEV
    public sealed partial class Host
    {
        /// <summary>money N (bars, coins, gems of every kind) | time N (seconds left) | tabs (unlock all) | talentpoints N</summary>
        public override bool DevCommand(string[] a)
        {
            switch (a[0])
            {
                case "money":
                    double n = double.Parse(a[1]);
                    foreach (var f in typeof(OreGemsAndCoins).GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public))
                        if (f.FieldType == typeof(double) && f.Name.StartsWith("total")) f.SetValue(null, n);
                    return true;
                case "time": SetMiningSceen.currentTime = SkillTree.miningTimer - float.Parse(a[1]); return true;
                case "world": Worlds.levelSelected = int.Parse(a[1]); Lands.SelectLevel(Worlds.levelSelected); return true;
                case "nodes": foreach (var t in Tabs.skillTreeScreen.GetComponentsInChildren<Tooltip>(true)) if (t.isSkillTreeTooltip && !t.isCoreTooltip) for (var x = t.transform; x != Tabs.skillTreeScreen.transform; x = x.parent) x.gameObject.SetActive(true); return true;
                case "unend": TheEnding.isEndingCompleted = false; TheEnding.isInTheCoreScreen = false; return true;
                case "chest": UnityEngine.Object.FindAnyObjectByType<TreasureChestMechanics>().hp = 1f; return true;
                case "break": foreach (var r in UnityEngine.Object.FindObjectsByType<RockMechanics>(FindObjectsSortMode.None)) r.rockHP = 0.1f; return true;
                case "level": LevelMechanics.level = int.Parse(a[1]); Tabs.CheckTabsUnlocked(); return true;
                case "talentpoints": LevelMechanics.totalTalentPoints = int.Parse(a[1]); return true;
                case "tabs":
                    TabScenes.isWorldsUnlocked = TabScenes.isTheTownUnlocked = TabScenes.isTheMarketUnlocked = TabScenes.isArtifactsUnlocked = TabScenes.isTheMineUnlocked = TabScenes.isTheAnvilUnlocked = true;
                    UnityEngine.Object.FindAnyObjectByType<TabScenes>().CheckTabsUnlocked();
                    return true;
                default: return false;
            }
        }
    }
#endif

    public sealed class WorldsField : IMiningField
    {
        private static SetMiningSceen S => Host.Mine;
        public bool Running => SetMiningSceen.isInMiningSession;
        public bool Open => Running || !SettingsOptions.isInMainMenu && !UiKit.On(Host.Tabs.canvas_UpgradeScreen) && !UiKit.On(S.timesUpFrame);
        // The final world has no time limit (the game counts down from 10000 seconds).
        public float TimeLeft => TabScenes.endingIsPlaying ? 0f : SetMiningSceen.timeLeft;
        public Camera Camera => Camera.main;

        private CircleCollider2D _circle;
        public float Reach
        {
            get
            {
                if (_circle == null) _circle = S.handCollider.GetComponentInChildren<CircleCollider2D>(true);
                return _circle != null ? _circle.radius * Mathf.Abs(_circle.transform.lossyScale.x) : 0.5f;
            }
        }

        private TreasureChestMechanics _chest;

        public void Collect(List<Rock> into)
        {
            // The final world: one treasure chest instead of rocks.
            if (TabScenes.endingIsPlaying)
            {
                if (_chest == null) _chest = UnityEngine.Object.FindAnyObjectByType<TreasureChestMechanics>();
                if (_chest != null && _chest.gameObject.activeInHierarchy && !_chest.isChestBroken)
                    into.Add(new Rock { Id = _chest.GetInstanceID(), Pos = _chest.transform.position, Family = RockFamily.Treasure, Health = _chest.hp / Mathf.Max(1f, TheEnding.finalChestHP) });
            }
            foreach (var g in SpawnProjectiles.rockArray)
            {
                if (g == null || !g.activeInHierarchy) continue;
                var r = g.GetComponent<RockMechanics>();
                if (r == null || !r.isRockSpawnedIn || r.isRockBroken) continue;
                into.Add(new Rock { Id = g.GetInstanceID(), Pos = g.transform.position, Family = r.artifactSpawnOnThisRock ? RockFamily.Treasure : r.isFull || r.didGemSpawn ? RockFamily.FullOre : r.isChunk ? RockFamily.Ore : RockFamily.Plain, Health = 1f });
            }
        }

        public bool End() { if (TabScenes.endingIsPlaying) return false; S.EndSession(); return true; }

        public string Gathered() => string.Join(", ", Ui.UiKit.Texts(Host.Lands.allOresFrame).Concat(Ui.UiKit.Texts(Host.Lands.allGemsFrame)).ToArray());
    }
}
