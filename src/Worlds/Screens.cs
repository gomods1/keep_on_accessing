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

namespace KomAccess.WorldsGame
{
    public sealed partial class Host
    {
        private static readonly string[] Ores = { "gold", "silver", "copper", "sulfur", "obsidian", "titanium", "realgar", "rhodonite", "meteorite", "amberite", "viridium", "mythril", "digitite", "magisite", "edenite", "prismite" };
        private static readonly string[] Gems = { "ruby", "quartz", "amethyst", "peridot", "sphene", "emerald", "fireopal", "diamond", "spinel", "slimestone", "tanzanite", "ammolite", "redopal", "alexandrite", "moonstone", "solarite" };
        private static readonly string[] All = Ores.Concat(Gems).ToArray();
        // The picture of talent points is a book.
        private static readonly string[] Pictures = All.Concat(new[] { "book" }).ToArray();
        public override string[] Materials => Pictures;
        public override Type TooltipType => typeof(Tooltip);

        private static T One<T>(ref T cache) where T : UnityEngine.Object => cache != null ? cache : cache = UnityEngine.Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
        private static TabScenes _tabs; public static TabScenes Tabs => One(ref _tabs);
        private static SettingsOptions _set; public static SettingsOptions Set => One(ref _set);
        private static Worlds _lands; public static Worlds Lands => One(ref _lands);
        private static TheAnvil _anvil; public static TheAnvil Anvil => One(ref _anvil);
        private static TheMarket _market; public static TheMarket Market => One(ref _market);
        private static TheEnding _end; public static TheEnding End => One(ref _end);
        private static Tutorials _tut; public static Tutorials Tut => One(ref _tut);
        private static Artifacts _art; public static Artifacts Art => One(ref _art);
        private static Stats _stats; public static Stats Numbers => One(ref _stats);
        private static LocalizationScript _loc; public static LocalizationScript Words => One(ref _loc);

        private static readonly Dictionary<string, GameObject> Named = new Dictionary<string, GameObject>();
        /// <summary>A child of the upgrade canvas by name, for the few buttons no script has a field for.</summary>
        private static GameObject Child(string name)
        {
            if (!Named.TryGetValue(name, out var g) || g == null) Named[name] = g = Tabs.canvas_UpgradeScreen.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name)?.gameObject;
            return g;
        }

        /// <summary>After the ending the game shows a switch between the skill tree and the Core.</summary>
        private static GameObject CoreSwitch() => UiKit.On(Tabs.skillTreeToggle) ? Tabs.skillTreeToggle.GetComponentInChildren<UnityEngine.UI.Button>()?.gameObject : null;

        private static bool InHub => !SettingsOptions.isInMainMenu && !Transitions.isInTransition && UiKit.On(Tabs.canvas_UpgradeScreen);
        private static GameObject Behind(GameObject g) => SettingsOptions.isInMainMenu || Transitions.isInTransition ? null : g;

        private static double Total(string field) => typeof(OreGemsAndCoins).GetField(field, BindingFlags.Static | BindingFlags.Public | BindingFlags.IgnoreCase)?.GetValue(null) is double d ? d : 0;
        private static void Owned(List<string> l, string[] mats, string after, string key)
        {
            foreach (var m in mats) { double d = Math.Floor(Total("total" + m + after)); if (d >= 1) l.Add(Loc.T(key, FormatNumbers.FormatPoints(d), Loc.T("mat_" + m))); }
        }

        public override double HoverPrice => LocalizationScript.currentHoverPrice;
        public override double Owned(string mat) => Total("total" + mat + (Array.IndexOf(Ores, mat) >= 0 ? "Bars" : ""));

        public override string Money()
        {
            var l = new List<string>();
            Owned(l, Ores, "Bars", "own_bar");
            Owned(l, Gems, "", "own_bar");
            Owned(l, Ores, "Coins", "own_coin");
            return l.Count > 0 ? string.Join(", ", l.ToArray()) : Loc.T("own_none");
        }

        public override List<string> Status() => new List<string>
        {
            Money(), Loc.T("st_level", LevelMechanics.level), Loc.T("st_points", LevelMechanics.totalTalentPoints), Loc.T("st_pickaxe", UiKit.Raw(Anvil.pickaxeNameEquippedText)),
            Loc.T("st_world", UiKit.Raw(Lands.wordlSelectedName)), Loc.T("st_round", SkillTree.miningTimer, SkillTree.totalRocksToSpawn),
        };

        public override void Register()
        {
            var hub = new Hub
            {
                Tabs = () => new[] { Tabs.skillTreeText, Tabs.worldsText, Tabs.anvilText, Tabs.marketText, Tabs.minesText, Tabs.artifactsText, Tabs.challengesText },
                IsOpen = g => g == Tabs.skillTreeText ? TabScenes.isInSkillTree : g == Tabs.worldsText ? TabScenes.isInWorlds : g == Tabs.anvilText ? TabScenes.isInAnvil : g == Tabs.marketText ? TabScenes.isInMarket
                    : g == Tabs.minesText ? TabScenes.isInMines : g == Tabs.artifactsText ? TabScenes.isInArtifacts : TabScenes.isInChallenges,
                Mine = () => Child("KeepOnMining_MenuBTN"),
                Tools = () => new[] { TabScenes.isInSkillTree && !TheEnding.isInTheCoreScreen ? CoreSwitch() : null, Child("InfoHover"), Child("StatsBtn"), Child("SettingsBTN") },
            };
            void Panel(string id, int prio, Func<GameObject> root, string title = null, Action<PanelScreen> set = null) { var p = new PanelScreen(id, prio, root, title); set?.Invoke(p); ScreenRouter.Register(p); }

            Panel("epilepsy", 95, () => Set.epilepsyFrame);
            Panel("steamdeck", 94, () => Set.steamDeckWarningPopUp);
            Panel("reset", 90, () => Set.resetFrame);
            Panel("settings", 80, () => Set.settingsFrame, "scr_settings", p => { p.ReadAll = false; p.Extra = () => new[] { Menus.SettingsScreen.EntryItem() }; p.CloseButton = () => Set.settingsFrame.GetComponentsInChildren<UnityEngine.UI.Button>().FirstOrDefault(b => b.name == "exitSettingsBTN")?.gameObject; });
            Panel("credits", 80, () => Set.creditsFrame);
            Panel("stats", 80, () => Numbers.statFrame, "scr_stats", p => { p.ReadAll = false; p.Columns = true; });
            foreach (var x in new (string, Func<Animation>, string)[] {
                ("first", () => Tut.tutFrame_firstTimelaying, null), ("session", () => Tut.tutFrame_afterFirstSession, "tut_mining_keys"), ("worlds", () => Tut.tutFrame_worlds, null), ("mastery", () => Tut.tutFrame_masteryPoints, null),
                ("pickaxes", () => Tut.tutFrame_pickaxes, "tut_anvil_keys"), ("market", () => Tut.tutFrame_theMarket, null), ("mines", () => Tut.tutFrame_theMines, null), ("artifacts", () => Tut.tutFrame_artifacts, null) })
            {
                var t = x;
                Panel("tut_" + t.Item1, t.Item1 == "first" ? 92 : 75, () => t.Item2()?.gameObject, null, p => { if (t.Item3 != null) p.Append = () => Loc.T(t.Item3); });
            }
            Panel("title", 70, () => Transitions.isInTransition || !SettingsOptions.isInMainMenu ? null : Set.mainMenu, "scr_title", p => { p.ReadAll = false; p.First = "playBtn"; });
            Panel("convert", 68, () => Worlds.isInConvert ? Lands.convertFrame : null);
            Panel("upgrade_card", 68, () => Worlds.isInUpgradeTalentCard ? Lands.allCardsUpgradeFrame : null, null, p => p.CloseButton = () => Lands.upgradeCardCloseButton);
            Panel("results", 60, () => Behind(Mine.timesUpFrame), null, p => { p.Settled = () => UiKit.On(Mine.KEEPONMINING_btn); p.First = Mine.KEEPONMINING_btn.name; });

            ScreenRouter.Register(new TreePage(hub, () => InHub && TabScenes.isInSkillTree && !TheEnding.isInTheCoreScreen, () => Tabs.skillTreeText,
                () => Tabs.skillTreeScreen.GetComponentsInChildren<Tooltip>(false).Where(t => t.isSkillTreeTooltip && !t.isCoreTooltip).Select(t => t.gameObject),
                () => new TreePage.Labels { Name = Words.skillTreeName_text, Desc = Words.skillTreeDesc_text, Price = Words.skillTreePrice_text, Count = Words.skillTreePurchased_text }));
            ScreenRouter.Register(new AnvilPage(hub));
            ScreenRouter.Register(new WorldsPage(hub));
            ScreenRouter.Register(new CorePage(hub));
            ScreenRouter.Register(new ChooseCards());
            Panel("ending_ask", 72, () => Behind(Tabs.endingPopUpFrame), null, p => p.First = "FinalWorldPLAY");
            Panel("ending_done", 74, () => Behind(End.coreEndingFrame), null, p => { p.Settled = () => UiKit.On(End.toTheWorldCoreButton); p.Wait = 20f; p.Append = () => Loc.T("end_core_desc"); });
            Panel("ending_core", 71, () => Behind(End.endingPopUp), null, p => p.Settled = () => UiKit.On(End.toTheWorldCoreButton) || Time.unscaledTime > 0 && End.endingPopUp.GetComponentsInChildren<UnityEngine.UI.Button>().Length > 0);
            ScreenRouter.Register(new MarketPage(hub));
            ScreenRouter.Register(new SimplePage(hub, "mines", () => InHub && TabScenes.isInMines, () => Tabs.minesText, () => Child("minesAndSliders")));
            ScreenRouter.Register(new SimplePage(hub, "artifacts", () => InHub && TabScenes.isInArtifacts, () => Tabs.artifactsText, () => Tabs.artifactsScreen));
            ScreenRouter.Register(new SimplePage(hub, "challenges", () => InHub && TabScenes.isInChallenges, () => Tabs.challengesText, () => Tabs.challengesScreen));
        }

        private bool _chest;
        private int _lvl = -1;
        public override void Tick()
        {
            bool chest = TabScenes.endingIsPlaying && SetMiningSceen.isInMiningSession;
            if (chest && !_chest) Say.Event(Loc.T("end_chest_desc"));
            _chest = chest;
            int now = LevelMechanics.level;
            if (_lvl >= 0 && now == _lvl + 1) Say.Live("level", Loc.T("ev_level", now), 6f, 5, true);
            _lvl = now;
        }

        /// <summary>A tab whose controls explain themselves by tooltip: one section per panel of the tab.</summary>
        internal sealed class SimplePage : TabPage
        {
            private readonly Func<GameObject> _root;
            public SimplePage(Hub hub, string id, Func<bool> on, Func<GameObject> tab, Func<GameObject> root) : base(hub, id, on, tab) { _root = root; }

            protected override void Content(List<NavSection> l)
            {
                if (Id == "mines" && UiKit.On(Tabs.theMineUpgradesFrame))
                {
                    var up = Group("upgrades", () => Loc.T("mines_sec_up"), Tabs.theMineUpgradesFrame);
                    if (up.Items.Count > 0) l.Add(up);
                }
                foreach (Transform t in _root().transform)
                {
                    var panel = t.gameObject;
                    string title = UiKit.Texts(panel, true).FirstOrDefault();
                    var s = Group(panel.name, () => { string k = "obj_" + panel.name.ToLowerInvariant(); return Loc.Has(k) ? Loc.T(k) : title ?? UiKit.Pretty(panel.name); }, panel);
                    if (s.Items.Count > 0) l.Add(s);
                }
            }
        }

        /// <summary>Items: what you have and can use in the next round, and the shop. Names come from the tooltip text, which the game writes even for what it shows as a shadow.</summary>
        internal sealed class MarketPage : TabPage
        {
            public MarketPage(Hub hub) : base(hub, "market", () => InHub && TabScenes.isInMarket, () => Tabs.marketText) { }

            private static string Read(Tooltip t, out string desc) => Read(t.marketItemNumber, t.isItemUpgrade, out desc);
            private static string Read(int item, bool upgrade, out string desc)
            {
                Words.MarketTooltipText(item, upgrade);
                desc = UiKit.Raw(Words.marketTooltipDesc);
                return UiKit.Raw(Words.marketTooltipName);
            }

            private static string Price(GameObject g) => string.Join(", ", g.GetComponentsInChildren<TMP_Text>(false).Select(UiKit.Named).Where(s => !string.IsNullOrEmpty(s) && s.Any(char.IsDigit)).ToArray());

            private static NavItem Thing(Tooltip t, Func<string, string> label, Func<string> after)
            {
                var g = t.gameObject;
                return new NavItem(UiKit.Path(g), () => label(Read(t, out _)))
                {
                    Details = () => { Read(t, out var d); return new List<string> { d }; },
                    OnFocus = () => UiKit.Hover(g),
                    Activate = () => { string was = Current.Money(); return UiKit.Click(g, () => Say.Text(Current.Money() != was ? after() : Loc.T("mar_refused", Price(g)))) ? null : Loc.T("ui_cannot"); },
                };
            }

            protected override void Content(List<NavSection> l)
            {
                var have = new NavSection("have", () => Loc.T("mar_sec_have"));
                var shop = new NavSection("shop", () => Loc.T("mar_sec_shop"));
                foreach (var x in Tabs.marketScreen.GetComponentsInChildren<Tooltip>(false).Where(t => t.isMarketTooltip && t.GetComponent<UnityEngine.UI.Button>() != null))
                {
                    var t = x;
                    int n = t.marketItemNumber;
                    // The inventory's tooltips do not know their own item: its number is the place of the button in the game's list.
                    var button = t.GetComponent<UnityEngine.UI.Button>();
                    bool mine = t.name.IndexOf("inventory", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (mine) { int at = Array.IndexOf(Market.inventoryButton, button); n = button == Market.damageButton ? 0 : button == Market.oreButton ? 1 : at >= 0 ? at + 2 : n; }
                    Func<int> count = () => n < TheMarket.inventoryItemCount.Length ? TheMarket.inventoryItemCount[n] : 0;
                    if (mine)
                    {
                        if (count() < 1) continue;
                        have.Add(new NavItem("inv" + n, () => Loc.T("mar_have", Read(n, false, out _), count()))
                        {
                            Details = () => { Read(n, false, out var d); return new List<string> { d }; },
                            OnFocus = () => UiKit.Hover(t.gameObject),
                            Activate = () => { int was = count(); return UiKit.Click(t.gameObject, () => { Say.Text(count() < was ? Loc.T("mar_used", count()) : Loc.T("ui_cannot")); Rebuild(true); }) ? null : Loc.T("ui_cannot"); },
                        });
                    }
                    else shop.Add(Thing(t, name => Loc.T(t.isItemUpgrade ? "mar_upgrade" : "mar_buy", name, Price(t.gameObject), count()), () => Loc.T(t.isItemUpgrade ? "mar_upgraded" : "mar_bought", count(), Price(t.gameObject))));
                }
                if (have.Items.Count == 0) have.Add(NavItem.Text("nothing", () => Loc.T("mar_none")));
                l.Add(have);
                l.Add(shop);
                var more = new NavSection("more", () => Loc.T("mar_sec_more"));
                foreach (var s in Tabs.marketScreen.GetComponentsInChildren<UnityEngine.UI.Selectable>(false))
                    if (!(s is UnityEngine.UI.Scrollbar) && !(s.GetComponent<Tooltip>() is Tooltip q && q.isMarketTooltip)) more.Add(s is UnityEngine.UI.Slider ? UiKit.Item(s.gameObject, () => UiKit.Raw(Market.craftingPercentText)) : TipItem(s.gameObject));
                l.Add(more);
            }
        }

        /// <summary>The twelve worlds in their order. Choosing one sets where the next round is mined; a new one costs talent points and opens in order.</summary>
        internal sealed class WorldsPage : TabPage
        {
            public WorldsPage(Hub hub) : base(hub, "worlds", () => InHub && TabScenes.isInWorlds && !Worlds.isInChooseCards, () => Tabs.worldsText) { }
            protected override string FirstFocus => "world" + Worlds.levelSelected;

            private static T F<T>(string name) => typeof(Worlds).GetField(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance)?.GetValue(Lands) is T v ? v : default;
            private static bool Unlocked(int n) => n == 1 || F<bool>("isWorld" + n + "Unlocked");

            private static string Label(Tooltip t, int n)
            {
                UiKit.Hover(t.gameObject);
                string name = Unlocked(n) ? UiKit.Raw(t.worldsTooltipNameText) : Loc.T("wor_unknown", n);
                if (Worlds.levelSelected == n) return Loc.T("wor_selected", name);
                if (Unlocked(n)) return Loc.T("wor_open", name);
                return Unlocked(n - 1) ? Loc.T("wor_price", name, F<int>("world" + n + "Price"), LevelMechanics.totalTalentPoints) : Loc.T("wor_locked", name);
            }

            private string Press(int n)
            {
                if (Worlds.levelSelected == n) return Loc.T("wor_already");
                if (Unlocked(n)) { Lands.SelectLevel(n); return Loc.T("wor_now", UiKit.Raw(Lands.wordlSelectedName)); }
                if (!Unlocked(n - 1)) return Loc.T("wor_order");
                int price = F<int>("world" + n + "Price");
                if (LevelMechanics.totalTalentPoints < price) return Loc.T("wor_poor", price, LevelMechanics.totalTalentPoints);
                Lands.PurchaseNewWorl(n);
                return Loc.T("wor_bought");
            }

            protected override void Content(List<NavSection> l)
            {
                var s = new NavSection("worlds", () => Loc.T("wor_sec"));
                foreach (var x in Tabs.worldsScreen.GetComponentsInChildren<Tooltip>(false).Where(t => t.isWorldsTooltip && t.worldNumberHover >= 1 && t.worldNumberHover <= 13).OrderBy(t => t.worldNumberHover))
                {
                    var t = x;
                    int n = t.worldNumberHover;
                    if (n == 13 && !Worlds.isSecretWorldUnlocked) continue;
                    s.Add(new NavItem("world" + n, () => Label(t, n)) { Details = () => { UiKit.Hover(t.gameObject); return Tips.Lines(t.gameObject).Skip(Unlocked(n) ? 1 : 0).ToList(); }, OnFocus = () => UiKit.Hover(t.gameObject), Activate = () => Press(n) });
                }
                l.Add(s);
                var c = new NavSection("cards", () => Loc.T("wor_sec_cards"));
                foreach (var g in Lands.collectedCards) if (UiKit.On(g)) c.Add(TipItem(g.GetComponentInChildren<Tooltip>()?.gameObject ?? g));
                l.Add(c);
                if (UiKit.On(Lands.convertFrame)) l.Add(Group("convert", () => Loc.T("wor_sec_mastery"), Lands.convertFrame));
            }
        }

        /// <summary>After a new world is bought: two talent cards out of those that are dealt.</summary>
        internal sealed class ChooseCards : ModScreen
        {
            public override string Id => "choose_cards";
            public override string Name => UiKit.Joined(Lands.chooseTalentCardsText);
            public override int Priority => 65;
            public override bool IsActive() => Worlds.isInChooseCards;
            // The cards are dealt one after another.
            protected override bool ReadyToAnnounce() => Lands.cards.Count(UiKit.On) > 0 && Time.unscaledTime - EnteredAt > 1.8f;
            protected override float MaxWait => 6f;

            protected override List<NavSection> BuildSections()
            {
                var s = new NavSection("cards", () => Loc.T("wor_sec_cards"));
                for (int k = 0; k < Lands.cards.Length; k++)
                {
                    int i = k;
                    var g = Lands.cards[i];
                    if (!UiKit.On(g)) continue;
                    s.Add(new NavItem("card" + i, () => { var w = UiKit.Texts(g); w.Reverse(); string t = TextClean.Sentences(w); return UiKit.On(Lands.cardGlow[i]) ? Loc.T("wor_card_on", t) : t; })
                    {
                        Activate = () => UiKit.Click(g, () => Say.Text(Loc.T(UiKit.On(Lands.cardGlow[i]) ? "ui_checked" : "ui_unchecked") + ". " + UiKit.Raw(Lands.chooseSelectedText))) ? null : Loc.T("ui_cannot"),
                    });
                }
                var b = new NavSection("ok", () => Loc.T("sec_controls"));
                b.Add(UiKit.Item(Lands.chooseSelectedBTN, () => UiKit.Raw(Lands.chooseSelectedText)));
                return new List<NavSection> { s, b };
            }
        }

        /// <summary>The Core: 32 upgrades, one for each bar and gem, after the ending.</summary>
        internal sealed class CorePage : TabPage
        {
            public CorePage(Hub hub) : base(hub, "core", () => InHub && TabScenes.isInSkillTree && TheEnding.isInTheCoreScreen, () => Tabs.skillTreeText) { }
            public override string Name => Loc.T("core_title", TheEnding.theCoreLevel);

            protected override void Content(List<NavSection> l)
            {
                var s = new NavSection("core", () => Loc.T("core_sec"));
                for (int k = 0; k < End.coreUpgrades.Length && k < All.Length; k++)
                {
                    int i = k;
                    var g = End.coreUpgrades[i];
                    if (!UiKit.On(g)) continue;
                    Func<string> price = () => FormatNumbers.FormatPoints(TheEnding.corePrices[i]);
                    s.Add(new NavItem("core" + i, () => { Tips.Fill(g); return Loc.T(Current.Owned(All[i]) >= TheEnding.corePrices[i] ? "tree_can" : "tree_cannot", UiKit.Raw(Words.skillTreeName_text), price(), Loc.T("mat_" + All[i])); })
                    {
                        Details = () => { Tips.Fill(g); return new List<string> { UiKit.Raw(Words.skillTreeDesc_text), Loc.T("core_times", TheEnding.coreUpgradePurchased[i]) }; },
                        OnFocus = () => UiKit.Hover(g),
                        Activate = () =>
                        {
                            int was = TheEnding.coreUpgradePurchased[i];
                            End.UpgradeTheCore(i);
                            return TheEnding.coreUpgradePurchased[i] > was ? Loc.T("core_bought", TheEnding.coreUpgradePurchased[i], price(), Loc.T("mat_" + All[i])) : Loc.T("tree_too_much", price(), Loc.T("mat_" + All[i]), FormatNumbers.FormatPoints(Current.Owned(All[i])));
                        },
                    });
                }
                l.Add(s);
                var t = new NavSection("core_more", () => Loc.T("sec_controls"));
                t.Add(new NavItem("all", () => Loc.T("core_all")) { Activate = () => { End.ButAllButton(); return Loc.T("core_all_done", TheEnding.theCoreLevel); } });
                t.Add(new NavItem("toggle", () => Loc.T("core_tree")) { Activate = () => { End.SkillTreeToggle(); return null; } });
                l.Add(t);
            }
        }

        internal sealed class AnvilPage : TabPage
        {
            public AnvilPage(Hub hub) : base(hub, "anvil", () => InHub && TabScenes.isInAnvil, () => Tabs.anvilText) { }
            protected override string FirstFocus => "pick" + TheAnvil.pickaxeNumberEquipped;

            private static void Pick(int i) { if (TheAnvil.pickaxeNumberSelected == i) return; TabScenes.dontPlayPickaxeSound = true; Anvil.SelectPickaxe(i); }

            private static string Price() => string.Join(", ", new[] { Anvil.pickaxePrice1Text, Anvil.pickaxePrice2Text, Anvil.pickaxePrice3Text }.SelectMany(g => UiKit.Texts(g)).ToArray());

            private static string Label(int i)
            {
                Pick(i);
                string n = UiKit.Raw(Anvil.pickaxeNameDisplayText);
                if (TheAnvil.pickaxeNumberEquipped == i) return Loc.T("anv_equipped", n);
                if (TheAnvil.pickaxeCrafted[i]) return Loc.T("anv_owned", n);
                return Loc.T("anv_price", n, Price());
            }

            protected override void Content(List<NavSection> l)
            {
                var s = new NavSection("pickaxes", () => Loc.T("anv_sec_pickaxes"));
                for (int k = 0; k < Anvil.pickaxeButtons.Length; k++)
                {
                    int i = k;
                    if (!UiKit.On(Anvil.pickaxeButtons[i])) continue;
                    s.Add(new NavItem("pick" + i, () => Label(i))
                    {
                        Details = () => { Pick(i); return UiKit.Texts(Anvil.pickaxeNameDisplayText.transform.parent.gameObject).Skip(1).Concat(UiKit.Texts(Child("EquipBonus_parent"))).ToList(); },
                        Activate = () => Press(i),
                    });
                }
                l.Add(s);
                var worn = Group("worn", () => Loc.T("anv_sec_worn"), Anvil.equippedPickaxesParent);
                foreach (var x in UiKit.Texts(Anvil.equippedPickaxesParent, true)) { string t = x; worn.Add(NavItem.Text("worn" + t, () => t)); }
                l.Add(worn);
            }

            private static string Press(int i)
            {
                Pick(i);
                if (TheAnvil.pickaxeNumberEquipped == i) return Loc.T("anv_already");
                bool had = TheAnvil.pickaxeCrafted[i];
                if (!UiKit.Click(had ? Anvil.equipButton : Anvil.craftButton, () =>
                {
                    if (TheAnvil.pickaxeNumberEquipped == i) Say.Text(Loc.T("anv_now", UiKit.Raw(Anvil.pickaxeNameEquippedText)));
                    else if (TheAnvil.isInCrafting || TheAnvil.pickaxeCrafted[i]) Say.Text(Loc.T("anv_crafting"));
                    else Say.Text(Loc.T("anv_too_much", Price(), Host.Current.Money()));
                })) return Loc.T("ui_cannot");
                return null;
            }
        }
    }
}
