using System;
using System.Collections.Generic;
using KomAccess.Core;
using KomAccess.Nav;
using KomAccess.Speech;
using UnityEngine;
using UnityEngine.UI;

namespace KomAccess.Ui
{
    /// <summary>
    /// A window the game opens on top: a dialog, a tutorial, the settings, the results of a round. Its first text is its title, the other texts are
    /// its message, its controls are the items. Texts can also be read one by one in a section of their own.
    /// </summary>
    public class PanelScreen : ModScreen
    {
        private readonly string _id, _title;
        private readonly int _priority;
        private readonly Func<GameObject> _root;
        /// <summary>Say all texts when it opens. Off for windows full of settings, where only the title is said.</summary>
        public bool ReadAll = true;
        /// <summary>More items after the game's own, such as the entry of the mod's settings.</summary>
        public Func<IEnumerable<NavItem>> Extra;
        /// <summary>The control Escape and Backspace press.</summary>
        public Func<GameObject> CloseButton;
        /// <summary>Controls that only a mouse needs, by object name.</summary>
        public HashSet<string> Skip = new HashSet<string>();
        /// <summary>Not before this is true (results that still count up).</summary>
        public Func<bool> Settled;
        /// <summary>Statistics in two columns; the texts come before the controls.</summary>
        public bool Columns;
        /// <summary>The mod's own words after the window's: how to do with keys what it explains with the mouse.</summary>
        public Func<string> Append;
        /// <summary>The control to start on, by object name.</summary>
        public string First;

        /// <summary>title: a string key, or null to take the window's first text.</summary>
        public PanelScreen(string id, int priority, Func<GameObject> root, string title = null) { _id = id; _priority = priority; _root = root; _title = title; }

        public override string Id => _id;
        public override int Priority => _priority;
        protected GameObject Root => _root();
        public override string Name { get { if (_title != null) return Loc.T(_title); var t = UiKit.Texts(Root, true); return t.Count > 0 ? t[0] : Loc.T("fallback_title"); } }
        public override bool IsActive() => UiKit.On(_root());
        protected override bool ReadyToAnnounce() => Time.unscaledTime - EnteredAt > 0.15f && (Settled == null || Settled());
        /// <summary>Seconds to wait for Settled before it is announced anyway.</summary>
        public float Wait = 6f;
        protected override float MaxWait => Wait;

        protected override string Message()
        {
            if (!ReadAll) return null;
            var t = UiKit.Texts(Root, true);
            if (_title == null && t.Count > 0) t.RemoveAt(0);
            if (Append != null) t.Add(Append());
            return TextClean.Sentences(t);
        }

        protected override string FirstFocus
        {
            get
            {
                if (First == null || Root == null) return null;
                foreach (var s in Root.GetComponentsInChildren<Selectable>()) if (s.name == First) return UiKit.Path(s.gameObject);
                return null;
            }
        }

        protected override List<NavSection> BuildSections()
        {
            var root = Root;
            var l = new List<NavSection>();
            if (root == null) return l;
            var c = new NavSection("controls", () => Loc.T("sec_controls"));
            foreach (var s in root.GetComponentsInChildren<Selectable>(false))
                if (!(s is Scrollbar) && !Skip.Contains(s.name)) c.Add(Control(s.gameObject));
            if (Extra != null) foreach (var x in Extra()) c.Add(x);
            l.Add(c);
            var texts = Columns ? UiKit.Columns(root) : UiKit.Texts(root, true);
            if (Append != null) texts.Add(Append());
            var t = new NavSection("texts", () => Loc.T("sec_texts"));
            for (int i = 0; i < texts.Count; i++) { string line = texts[i]; t.Add(NavItem.Text("text" + i, () => line)); }
            if (Columns) l.Insert(0, t); else l.Add(t);
            return l;
        }

        /// <summary>The window's own close button, by its name. Never the one that leaves the game.</summary>
        private GameObject Closer()
        {
            if (Root != null)
                foreach (var s in Root.GetComponentsInChildren<Selectable>(false))
                {
                    string n = s.name.ToLowerInvariant();
                    if ((n.Contains("close") || n.Contains("exit")) && !n.Contains("game")) return s.gameObject;
                }
            return null;
        }

        protected virtual NavItem Control(GameObject g) => UiKit.Item(g);

        protected override void OnExit() => UiKit.Unhover();

        protected override bool HandleScreenKeys()
        {
            // Escape opens and closes the settings in the game's own code; everywhere else it does what Backspace does.
            if (Keys.Ctrl || Keys.Alt || !(Keys.Down(KeyCode.Backspace) || Keys.Down(KeyCode.Escape) && Id != "settings")) return false;
            var b = CloseButton != null ? CloseButton() : Closer();
            if (b == null) { Say.Text(Loc.T("ui_no_close")); return true; }
            if (!UiKit.Click(b)) Say.Text(Loc.T("ui_cannot"));
            return true;
        }
    }
}
