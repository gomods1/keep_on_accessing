using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using KomAccess.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KomAccess.Ui
{
    /// <summary>
    /// The games explain almost everything in a tooltip that opens on hover. Both have a class named Tooltip on the hovered object with fields for the
    /// panels it opens (GameObject ...oolt..., the first game misspells two of them) and for the material its price is in (bool goldPrice, copperPrice...). Read by reflection, so this serves both.
    /// </summary>
    public static class Tips
    {
        private static List<FieldInfo> _panels, _prices;

        private static void Init()
        {
            if (_panels != null) return;
            _panels = new List<FieldInfo>();
            _prices = new List<FieldInfo>();
            foreach (var f in GameHost.Current.TooltipType.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (f.FieldType == typeof(GameObject) && f.Name.IndexOf("oolt", StringComparison.Ordinal) >= 0 && f.Name.IndexOf("mobile", StringComparison.OrdinalIgnoreCase) < 0) _panels.Add(f);
                if (f.FieldType == typeof(bool) && f.Name.EndsWith("Price")) _prices.Add(f);
            }
            Log.Info("Tooltip class: " + _panels.Count + " panels, " + _prices.Count + " price materials.");
        }

        public static Component On(GameObject g) => g == null ? null : g.GetComponent(GameHost.Current.TooltipType);

        /// <summary>The texts of the tooltip this object has opened (it must be hovered).</summary>
        public static List<string> Lines(GameObject g)
        {
            Init();
            var l = new List<string>();
            var tip = On(g);
            if (tip == null) return l;
            foreach (var f in _panels)
            {
                var p = f.GetValue(tip) as GameObject;
                if (p != null) foreach (var s in UiKit.Texts(p, false, true)) if (!l.Contains(s)) l.Add(s);
            }
            return l;
        }

        /// <summary>The material this object's price is in ("gold"), or null.</summary>
        public static string Currency(GameObject g)
        {
            Init();
            var tip = On(g);
            if (tip == null) return null;
            foreach (var f in _prices)
                if ((bool)f.GetValue(tip)) return f.Name.Substring(0, f.Name.Length - 5).ToLowerInvariant();
            return null;
        }

        /// <summary>Fills the tooltip without the hover sound and the animation that come with a real hover.</summary>
        public static void Fill(GameObject g) => (On(g) as IPointerEnterHandler)?.OnPointerEnter(null);
        public static void Unfill(GameObject g) => (On(g) as IPointerExitHandler)?.OnPointerExit(null);

        private static readonly Regex Num = new Regex(@"[\d][\d.,]*\s?[A-Za-z]{0,3}\s*$"), Pair = new Regex(@"(\d+)\s*/\s*(\d+)");
        /// <summary>The number at the end of "Price: 250K".</summary>
        public static string Number(string s) { var m = Num.Match(s ?? ""); return m.Success ? m.Value.Trim() : null; }
        /// <summary>"Purchased: 2/5".</summary>
        public static bool Count(string s, out int have, out int max)
        {
            var m = Pair.Match(s ?? "");
            have = m.Success ? int.Parse(m.Groups[1].Value) : 0;
            max = m.Success ? int.Parse(m.Groups[2].Value) : 0;
            return m.Success;
        }
    }
}
