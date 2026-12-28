using System;
using System.Collections.Generic;
using KomAccess.Core;
using KomAccess.Nav;
using KomAccess.Speech;
using TMPro;
using UnityEngine;

namespace KomAccess.Ui
{
    /// <summary>
    /// The skill tree of both games. On screen it is a large map to drag around; here it is what the player decides by: upgrades that can be bought now, those that
    /// cost too much yet, and the complete ones. Name, price and count come from the tooltip each upgrade fills.
    /// </summary>
    public sealed class TreePage : TabPage
    {
        /// <summary>The four labels of the upgrade tooltip, which have the same names in both games.</summary>
        public struct Labels { public TMP_Text Name, Desc, Price, Count; }

        private sealed class Upgrade
        {
            public GameObject Go;
            public string Name, Desc, Price, Currency, CountText;
            public int Have, Max;
            public bool Can, Done;
        }

        private readonly Func<IEnumerable<GameObject>> _nodes;
        private readonly Func<Labels> _labels;
        private readonly List<Upgrade> _all = new List<Upgrade>();
        private int _count = -1;

        public TreePage(Hub hub, Func<bool> on, Func<GameObject> tab, Func<IEnumerable<GameObject>> nodes, Func<Labels> labels) : base(hub, "tree", on, tab) { _nodes = nodes; _labels = labels; }

        protected override void OnEnter() => _count = -1;

        /// <summary>Fills the tooltip of every upgrade once, when the page opens and after each purchase, never every frame.</summary>
        private void Scan()
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            _all.Clear();
            var back = UiKit.Hovered;
            UiKit.Unhover();
            foreach (var g in _nodes()) if (UiKit.On(g)) _all.Add(Read(g, new Upgrade { Go = g }));
            _count = _all.Count;
            UiKit.Hover(back);
            Log.Info("Skill tree: " + _all.Count + " upgrades read in " + watch.ElapsedMilliseconds + " ms.");
        }

        private Upgrade Read(GameObject g, Upgrade u)
        {
            Tips.Fill(g);
            var l = _labels();
            u.Name = UiKit.Raw(l.Name);
            u.Desc = UiKit.Raw(l.Desc);
            u.CountText = UiKit.Raw(l.Count);
            u.Price = Tips.Number(UiKit.Raw(l.Price));
            string mat = Tips.Currency(g);
            u.Currency = mat == null ? "" : Loc.T("mat_" + mat);
            // Not from the colour of the price: the games paint that a frame later.
            u.Can = mat == null || GameHost.Current.Owned(mat) >= GameHost.Current.HoverPrice;
            u.Done = Tips.Count(u.CountText, out u.Have, out u.Max) && u.Have >= u.Max;
            Tips.Unfill(g);
            return u;
        }

        private static string Say1(Upgrade u) => u.Done ? Loc.T("tree_done", u.Name) : Loc.T(u.Can ? "tree_can" : "tree_cannot", u.Name, u.Price, u.Currency);

        protected override void Content(List<NavSection> l)
        {
            int n = 0;
            foreach (var g in _nodes()) if (UiKit.On(g)) n++;
            if (n != _count) Scan();
            var can = new NavSection("can", () => Loc.T("tree_sec_can"));
            var not = new NavSection("not", () => Loc.T("tree_sec_not"));
            var done = new NavSection("done", () => Loc.T("tree_sec_done"));
            foreach (var x in _all)
            {
                var u = x;
                (u.Done ? done : u.Can ? can : not).Add(new NavItem(UiKit.Path(u.Go), () => Say1(u))
                {
                    Details = () => new List<string> { u.Desc, u.CountText },
                    OnFocus = () => UiKit.Hover(u.Go),
                    Activate = () => Buy(u),
                });
            }
            l.Add(can);
            l.Add(not);
            l.Add(done);
        }

        private string Buy(Upgrade u)
        {
            if (u.Done) return Loc.T("tree_is_done");
            int before = u.Have;
            if (!UiKit.Click(u.Go, () =>
            {
                UiKit.Unhover();
                Read(u.Go, u);
                if (u.Have <= before && !u.Done) { UiKit.Hover(u.Go); Say.Text(Loc.T("tree_too_much", u.Price, u.Currency, GameHost.Current.Money())); return; }
                Say.Text(u.Done ? Loc.T("tree_bought_done", u.Have, u.Max) : Loc.T("tree_bought", u.Have, u.Max, u.Price, u.Currency));
                int old = _count;
                Scan();
                if (_count > old) Say.Text(Loc.N("tree_new", _count - old));
                Rebuild(true);
                UiKit.Hover(u.Go);
                Nav.FillCurrentBuffer();
            })) return Loc.T("ui_cannot");
            return null;
        }
    }
}
