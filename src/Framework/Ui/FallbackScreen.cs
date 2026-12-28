using System.Collections.Generic;
using KomAccess.Core;
using KomAccess.Nav;
using KomAccess.Speech;
using UnityEngine;
using UnityEngine.UI;

namespace KomAccess.Ui
{
    /// <summary>
    /// Any window no screen was written for: every control and text that can be seen, grouped by the panel it belongs to, in the order of the
    /// hierarchy. Clumsy, but never a dead keyboard. The log names it, so that it gets a screen of its own.
    /// </summary>
    public sealed class FallbackScreen : ModScreen
    {
        public override string Id => "fallback";
        public override string Name => Loc.T("fallback_title");
        public override int Priority => -100;
        public override bool IsActive() => Object.FindAnyObjectByType<Selectable>() != null;

        protected override List<NavSection> BuildSections()
        {
            var all = new List<NavSection>();
            NavSection s = null;
            Transform panel = null;
            foreach (var c in Object.FindObjectsByType<Selectable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!UiKit.On(c)) continue;
                if (s == null || c.transform.parent != panel)
                {
                    panel = c.transform.parent;
                    string id = panel != null ? UiKit.Path(panel.gameObject) : "root", name = panel != null ? UiKit.Pretty(panel.name) : "";
                    s = all.Find(x => x.Id == id);
                    if (s == null) all.Add(s = new NavSection(id, () => name));
                }
                s.Add(UiKit.Item(c.gameObject));
            }
            return all;
        }

        protected override void OnEnter() => Log.Info("No screen for what is open now: using the fallback.");
    }
}
