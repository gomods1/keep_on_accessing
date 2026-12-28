using System;
using System.Collections.Generic;
using BepInEx;
using KomAccess.Core;
using KomAccess.Mining;
using UnityEngine;

namespace KomAccess.Kom1
{
    [BepInPlugin("gomsen.keeponmining.access", "Keep on Mining Access", Version)]
    public sealed class Plugin : AccessPlugin
    {
        protected override GameHost CreateHost() => new Host();
    }

    /// <summary>Keep on Mining! (Steam 3769130), as the framework sees it.</summary>
    public sealed partial class Host : GameHost
    {
        public override string Name => "Keep on Mining!";
        public override Type GameType => typeof(SetRockScreen);
        public override long KnownAssemblySize => 1689600;
        public override bool Ready => DataPersistenceManager.instance != null && DataPersistenceManager.instance.gameDataJSON != null && LocalizationScript.languageChosen > 0;

        // LocalizationScript.ChooseLanguage: 1 to 11.
        private static readonly string[] Codes = { "en", "en", "fr", "it", "de", "es", "ja", "ko", "pl", "pt-br", "ru", "zh-hans" };
        public override string LangCode => LocalizationScript.languageChosen < Codes.Length ? Codes[LocalizationScript.languageChosen] : "en";

        private static MainMenu _menu;
        public static MainMenu Menu => _menu != null ? _menu : _menu = UnityEngine.Object.FindAnyObjectByType<MainMenu>(FindObjectsInactive.Include);
        private static SetRockScreen _rocks;
        public static SetRockScreen Rocks => _rocks != null ? _rocks : _rocks = UnityEngine.Object.FindAnyObjectByType<SetRockScreen>(FindObjectsInactive.Include);

        private readonly Kom1Field _field = new Kom1Field();
        public override IMiningField Field => Rocks != null ? _field : null;

        // Between a round's announcement and its first second nothing is open either: the mining screen covers that.
        public override bool Busy => MainMenu.isInTransition;

        public override string DevState() => "session " + SetRockScreen.isInMiningSession + ", end frame " + SetRockScreen.isInSessionEndFrame + ", transition " + MainMenu.isInTransition
            + ", tutorial " + Tutorial.isInTutorial + ", settings " + MainMenu.isInSettings + ", tab " + MainMenu.currentScreen + ", rocks " + SetRockScreen.totalRocksOnScreen
            + ", gold " + GoldAndOreMechanics.totalGoldBars + ", level " + LevelMechanics.level + ", ending " + SetRockScreen.isInEnding + ", time " + SetRockScreen.timeLeft.ToString("0.0");
    }

#if DEV
    public sealed partial class Host
    {
        /// <summary>money N | xp N | time N (seconds left) | unlock (every tab) | lang N (1 to 11)</summary>
        public override bool DevCommand(string[] a)
        {
            switch (a[0])
            {
                case "money":
                    double n = double.Parse(a[1]);
                    GoldAndOreMechanics.totalGoldBars = GoldAndOreMechanics.totalCopperBars = GoldAndOreMechanics.totalIronBars = GoldAndOreMechanics.totalCobaltBars = n;
                    GoldAndOreMechanics.totalUraniumBars = GoldAndOreMechanics.totalIsmiumBar = GoldAndOreMechanics.totalIridiumBars = GoldAndOreMechanics.totalPainiteBars = n;
                    return true;
                case "nodes": foreach (var t in Menu.skillTreeScreen.GetComponentsInChildren<Tooltip>(true)) if (t.isSkillTreeBtn) for (var x = t.transform; x != Menu.skillTreeScreen.transform; x = x.parent) x.gameObject.SetActive(true); return true;
                case "ending": Tree.endingButton.SetActive(true); Ui.UiKit.Click(Tree.endingButton); return true;
                case "bigrock": foreach (var r in UnityEngine.Object.FindObjectsByType<RockMechanics>(FindObjectsSortMode.None)) if (r.isBigRock) r.rockHp = float.Parse(a[1]); return true;
                case "talentpoints": LevelMechanics.totalTalentPoints = int.Parse(a[1]); return true;
                case "time": SetRockScreen.currentTime = SkillTree.mineSessionTime - float.Parse(a[1]); return true;
                case "unlock": foreach (int i in new[] { 2, 3, 4, 5 }) UnityEngine.Object.FindAnyObjectByType<Tutorial>().SetTutorial(i); return true;
                case "lang": LocalizationScript.languageChosen = int.Parse(a[1]); UnityEngine.Object.FindAnyObjectByType<LocalizationScript>().ChooseLanguage(false); return true;
                default: return false;
            }
        }
    }
#endif

    public sealed class Kom1Field : IMiningField
    {
        private static SetRockScreen S => Host.Rocks;
        // In the ending the game keeps the round on while the diamonds and the credits are shown.
        public bool Running => SetRockScreen.isInMiningSession && !(SetRockScreen.isInEnding && TheEnding.bigRockBroken);
        public bool Open => Running || !MainMenu.isInTransition && !Tutorial.isInTutorial && !SetRockScreen.isInSessionEndFrame
            && !S.mainMenu.activeInHierarchy && !S.timeIsUpFrame.activeInHierarchy && !Host.Menu.startScreenCanvas.activeInHierarchy;
        public float TimeLeft => SetRockScreen.timeLeft;
        public Camera Camera => S.mainCamera;

        private CircleCollider2D _circle;
        public float Reach
        {
            get
            {
                if (_circle == null) _circle = S.handCollider_actualCollider.GetComponentInChildren<CircleCollider2D>(true);
                return _circle != null ? _circle.radius * Mathf.Abs(_circle.transform.lossyScale.x) : 0.5f;
            }
        }

        public void Collect(List<Rock> into)
        {
            foreach (var g in SpawnProjectiles.rockArray)
            {
                if (g == null || !g.activeInHierarchy) continue;
                var r = g.GetComponent<RockMechanics>();
                if (r == null || !r.isRockSpawnedIn || r.isRockBroken) continue;
                into.Add(new Rock { Id = g.GetInstanceID(), Pos = g.transform.position, Family = Family(r), Health = r.isBigRock ? r.rockHp / 3500f : r.halfRockHp > 0 ? r.rockHp / (2f * r.halfRockHp) : 1f });
            }
        }

        private static RockFamily Family(RockMechanics r) =>
            r.spawnChest || r.spawnGoldenChest || r.transform.Find("AllArtifacts") != null ? RockFamily.Treasure : r.isFull ? RockFamily.FullOre : r.isChunk ? RockFamily.Ore : RockFamily.Plain;

        public bool End() { if (SetRockScreen.isInEnding) return false; S.EndSession(); return true; }

        public string Gathered() => string.Join(", ", Ui.UiKit.Texts(S.copperOreFrame.transform.parent.gameObject).ToArray());
    }
}
