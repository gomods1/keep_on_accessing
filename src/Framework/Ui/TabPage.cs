using System;
using System.Collections.Generic;
using KomAccess.Core;
using KomAccess.Nav;
using KomAccess.Speech;
using UnityEngine;
using UnityEngine.UI;

namespace KomAccess.Ui
{
    /// <summary>What the pages between two rounds have in common in a game: its tabs, the button that starts a round, its small tool buttons.</summary>
    public sealed class Hub
    {
        public Func<IEnumerable<GameObject>> Tabs;
        public Func<GameObject, bool> IsOpen;
        public Func<GameObject> Mine;
        public Func<IEnumerable<GameObject>> Tools;
    }

    /// <summary>One tab between two rounds: its own content first, then the tabs, then mining and the tools.</summary>
    public abstract class TabPage : ModScreen
    {
        protected readonly Hub Hub;
        private readonly string _id;
        private readonly Func<bool> _on;
        private readonly Func<GameObject> _tab;
        protected TabPage(Hub hub, string id, Func<bool> on, Func<GameObject> tab) { Hub = hub; _id = id; _on = on; _tab = tab; }

        public override string Id => _id;
        public override string Name => TextClean.Soft(UiKit.Joined(_tab()));
        public override bool IsActive() => _on();
        protected override bool ReadyToAnnounce() => Time.unscaledTime - EnteredAt > 0.15f;
        protected override void OnExit() => UiKit.Unhover();
        protected override string Hint() => Loc.T("hint_hub");

        protected sealed override List<NavSection> BuildSections()
        {
            var l = new List<NavSection>();
            Content(l);
            var tabs = new NavSection("tabs", () => Loc.T("sec_tabs"));
            foreach (var g in Hub.Tabs())
            {
                if (!UiKit.On(g)) continue;
                var b = g;
                tabs.Add(UiKit.Item(b, () =>
                {
                    string n = TextClean.Soft(UiKit.Joined(b));
                    return string.IsNullOrEmpty(n) ? Loc.T("ui_tab_locked") : Loc.T(Hub.IsOpen(b) ? "ui_tab_on" : "ui_tab", n);
                }));
            }
            l.Add(tabs);
            var act = new NavSection("actions", () => Loc.T("sec_actions"));
            if (UiKit.On(Hub.Mine())) act.Add(UiKit.Item(Hub.Mine()));
            foreach (var g in Hub.Tools()) if (UiKit.On(g)) act.Add(TipItem(g));
            l.Add(act);
            return l;
        }

        protected abstract void Content(List<NavSection> l);

        /// <summary>A control whose name and facts are in the tooltip it opens. extra: said after the name (how many you have, a price).</summary>
        protected static NavItem TipItem(GameObject g, Func<string> extra = null)
        {
            Func<List<string>> read = () => { UiKit.Hover(g); return Tips.Lines(g); };
            if (extra == null) extra = () => string.Join(", ", UiKit.Words(g).ToArray());
            return UiKit.Item(g, () =>
            {
                var tip = read();
                string more = extra(), own = tip.Count > 0 ? tip[0] : UiKit.Texts(g).Count > 0 && !string.IsNullOrEmpty(more) ? more : UiKit.Label(g);
                return string.IsNullOrEmpty(more) || more == own ? own : own + ", " + more;
            }, read);
        }

        /// <summary>A section with every control under an object, named by their tooltips or their own words.</summary>
        protected static NavSection Group(string id, Func<string> name, GameObject root, Func<GameObject, string> extra = null)
        {
            var s = new NavSection(id, name);
            if (UiKit.On(root))
                foreach (var c in root.GetComponentsInChildren<Selectable>(false))
                {
                    if (c is Scrollbar) continue;
                    var g = c.gameObject;
                    s.Add(TipItem(g, extra == null ? (Func<string>)null : () => extra(g)));
                }
            return s;
        }

        /// <summary>A section of plain lines.</summary>
        protected static NavSection Lines(string id, Func<string> name, IList<string> lines)
        {
            var s = new NavSection(id, name);
            for (int i = 0; i < lines.Count; i++) { string t = lines[i]; s.Add(NavItem.Text(id + i, () => t)); }
            return s;
        }
    }
}
