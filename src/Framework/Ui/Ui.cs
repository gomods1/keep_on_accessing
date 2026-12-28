using System;
using System.Collections.Generic;
using KomAccess.Core;
using KomAccess.Nav;
using KomAccess.Speech;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KomAccess.Ui
{
    /// <summary>Reading and pressing Unity UI, for both games: labels, hover (which fills the games' tooltips) and clicks.</summary>
    public static class UiKit
    {
        public static bool On(GameObject g) => g != null && g.activeInHierarchy;
        public static bool On(Component c) => c != null && c.gameObject.activeInHierarchy;

        /// <summary>Text of one label as it is set now, whether or not it has been drawn yet. Null when hidden.</summary>
        public static string Text(TMP_Text t) => On(t) && t.enabled ? TextClean.Para(t.text) : null;
        /// <summary>Text of a label even while its panel is hidden (the games keep names in hidden labels).</summary>
        public static string Raw(TMP_Text t)
        {
            string s = t == null ? null : TextClean.Para(t.text);
            // The games write ????? for what the player has not discovered.
            return !string.IsNullOrEmpty(s) && s.Trim('?', ' ').Length == 0 ? Loc.T("unknown") : s;
        }
        private static readonly char[] Digits = "0123456789".ToCharArray();

        private static readonly System.Text.RegularExpressions.Regex Bare = new System.Text.RegularExpressions.Regex(@"^[+\-xX=]?\s*[\d.,\s]+[A-Za-z]{0,3}$");

        /// <summary>Which material an object is about, from its own name or its parent's ("GoldOreGathered_text"): both games draw only its picture.</summary>
        public static string Material(Transform t)
        {
            // The picture itself knows best: the sprite is named "Gold coin" or "Amberite bar". A dark one stands for what the player has not discovered.
            var at = t;
            var pics = new List<Image>(t.GetComponentsInChildren<Image>(false));
            if (t.parent != null) foreach (Transform c in t.parent) { var i = c.GetComponent<Image>(); if (i != null && On(i)) pics.Add(i); }
            foreach (var i in pics) if ((i.name.IndexOf("dark", StringComparison.OrdinalIgnoreCase) >= 0 || i.name.IndexOf("locked", StringComparison.OrdinalIgnoreCase) >= 0) && i.transform.IsChildOf(t) && i.transform != t) return Loc.T("mat_unknown");
            foreach (var i in pics)
            {
                string n = i.sprite != null ? i.sprite.name.Replace(" ", "") : null, m = n == null ? null : Known(n);
                if (m != null) return n.IndexOf("coin", StringComparison.OrdinalIgnoreCase) >= 0 ? Loc.T("mat_coin", Loc.T("mat_" + m)) : Loc.T("mat_" + m);
            }
            for (int up = 0; up < 2 && at != null; up++, at = at.parent) { string m = Known(at.name); if (m != null) return Loc.T("mat_" + m); }
            return null;
        }

        private static string Known(string name)
        {
            foreach (var m in GameHost.Current.Materials) if (name.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0) return m.ToLowerInvariant();
            return null;
        }

        /// <summary>The words on a control, and those beside it when it is the only control of its panel (a price above a "buy" button).</summary>
        public static List<string> Words(GameObject g)
        {
            var l = Texts(g);
            var p = g.transform.parent;
            if (p != null && p.GetComponentsInChildren<Selectable>(false).Length == 1) foreach (var s in Texts(p.gameObject, true)) if (!l.Contains(s)) l.Add(s);
            return l;
        }

        /// <summary>Statistics drawn as two columns, one object with the names and the next one with the numbers in the same order: one line each. Other texts are headings.</summary>
        public static List<string> Columns(GameObject root)
        {
            var l = new List<string>();
            if (!On(root)) return l;
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(false))
            {
                string s = Text(t);
                var col = t.transform.parent;
                if (string.IsNullOrEmpty(s) || s.Trim('?', ' ').Length == 0 || t.GetComponentInParent<Selectable>() != null || Numbers(col)) continue;
                Transform values = null;
                if (col != null && col.parent != null && col.childCount > 1)
                    for (int i = col.GetSiblingIndex() + 1; i < col.parent.childCount && values == null; i++) if (Numbers(col.parent.GetChild(i))) values = col.parent.GetChild(i);
                int at = t.transform.GetSiblingIndex();
                if (values != null && at < values.childCount) s = s.TrimEnd(' ', ':') + ": " + Raw(values.GetChild(at).GetComponent<TMP_Text>());
                l.Add(s);
            }
            return l;
        }

        /// <summary>A column of numbers: several texts, none of them words.</summary>
        private static bool Numbers(Transform col)
        {
            if (col == null || col.childCount < 2) return false;
            int n = 0;
            foreach (Transform c in col)
            {
                var t = c.GetComponent<TMP_Text>();
                if (t == null || string.IsNullOrEmpty(t.text)) continue;
                if (t.text.IndexOfAny(Digits) < 0) return false;
                n++;
            }
            return n > 1;
        }

        /// <summary>A label's text; a number that stands beside a picture of a material gets that material's name.</summary>
        public static string Named(TMP_Text t) => Named(t, Text(t));
        private static string Named(TMP_Text t, string s)
        {
            if (string.IsNullOrEmpty(s) || !Bare.IsMatch(s) || s.EndsWith("XP")) return s;
            string m = Material(t.transform);
            return m == null ? s : s.TrimStart('=', ' ') + " " + m;
        }

        /// <summary>True for what a tooltip that has just been switched on will show: Worlds hides the tooltip's inner frame ("frame_anim") for its first frames.</summary>
        private static bool Opens(Transform t, Transform root)
        {
            for (; t != null && t != root; t = t.parent)
                if (!t.gameObject.activeSelf && !(t.parent == root && t.name.IndexOf("anim", StringComparison.OrdinalIgnoreCase) >= 0)) return false;
            return true;
        }

        /// <summary>Every visible text under an object, in the order of the hierarchy. A caption that ends in a colon takes the next text along.
        /// skip: leave out what belongs to controls.</summary>
        public static List<string> Texts(GameObject root, bool skipControls = false, bool opening = false)
        {
            var l = new List<string>();
            if (!On(root)) return l;
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(opening))
            {
                if (opening && !Opens(t.transform, root.transform)) continue;
                if (skipControls) { var c = t.GetComponentInParent<Selectable>(); if (c != null && c.gameObject != root) continue; }
                string s = Named(t, opening ? TextClean.Para(t.text) : Text(t));
                if (string.IsNullOrEmpty(s) || s[0] == '=') continue;
                if (s.Trim('?', ' ').Length == 0)
                {
                    if (l.Count == 0 || ":\uff1a".IndexOf(l[l.Count - 1][l[l.Count - 1].Length - 1]) < 0) continue;
                    s = Loc.T("unknown");
                }
                if (l.Count > 0 && ":\uff1a".IndexOf(l[l.Count - 1][l[l.Count - 1].Length - 1]) >= 0) { l[l.Count - 1] += " " + s; continue; }
                // "Ores gathered" and the numbers under it are one fact.
                if (l.Count > 0 && Bare.IsMatch(TextClean.Para(t.text) ?? ""))
                {
                    string last = l[l.Count - 1];
                    if (last.IndexOfAny(Digits) < 0) { l[l.Count - 1] = last + ": " + s; continue; }
                    if (last.Contains(": ") && Material(t.transform) != null) { l[l.Count - 1] = last + ", " + s; continue; }
                }
                if (l.Count == 0 || l[l.Count - 1] != s) l.Add(s);
            }
            return l;
        }

        public static string Joined(GameObject root) => TextClean.Sentences(Texts(root));

        /// <summary>The words on a control, or its object name made readable when it only has a picture.</summary>
        public static string Label(GameObject g)
        {
            var l = Texts(g);
            if (l.Count > 0) return string.Join(" ", l.ToArray());
            string key = "obj_" + g.name.ToLowerInvariant().Replace(" ", "");
            if (Loc.Has(key)) return Loc.T(key);
            Log.Debug("No words for control " + Path(g));
            return Pretty(g.name);
        }

        public static string Pretty(string name)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (c == '_' || c == '-') { sb.Append(' '); continue; }
                if (i > 0 && char.IsUpper(c) && char.IsLower(name[i - 1])) sb.Append(' ');
                sb.Append(c);
            }
            return sb.ToString().Trim();
        }

        private static GameObject _hover;
        public static GameObject Hovered => _hover;
        private static PointerEventData Pointer() => new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, clickCount = 1 };

        /// <summary>Puts the game's hover on this object, and takes it off the last one first, so nothing unheard stays armed.</summary>
        public static void Hover(GameObject g)
        {
            if (_hover == g && g != null) return;
            Unhover();
            if (!On(g)) return;
            _hover = g;
            ExecuteEvents.Execute(g, Pointer(), ExecuteEvents.pointerEnterHandler);
        }

        public static void Unhover()
        {
            var old = _hover;
            _hover = null;
            if (old != null) ExecuteEvents.Execute(old, Pointer(), ExecuteEvents.pointerExitHandler);
        }

        /// <summary>A whole mouse click: down now, up and click on the next frame. False when the game would not take it.</summary>
        public static bool Click(GameObject g, Action after = null)
        {
            if (!On(g)) return false;
            var s = g.GetComponent<Selectable>();
            if (s != null && (!s.enabled || !s.IsInteractable())) return false;
            Hover(g);
            ExecuteEvents.Execute(g, Pointer(), ExecuteEvents.pointerDownHandler);
            Deferred.Run(() =>
            {
                if (g == null) return;
                ExecuteEvents.Execute(g, Pointer(), ExecuteEvents.pointerUpHandler);
                if (g.activeInHierarchy) ExecuteEvents.Execute(g, Pointer(), ExecuteEvents.pointerClickHandler);
                // A pressed button stays selected, and the next Enter would press it again.
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                if (after != null) Deferred.Run(after);
            });
            return true;
        }

        /// <summary>An item for a control that a mouse would click, slide or open. Its details are the tooltip it opens, when there is one.</summary>
        public static NavItem Item(GameObject g, Func<string> label = null, Func<List<string>> details = null)
        {
            string id = Path(g);
            Func<string> name = () => { string t = label?.Invoke(); return string.IsNullOrEmpty(t) ? Label(g) : t; };
            // A slider or a list has no words of its own but its value.
            string own = "obj_" + g.name.ToLowerInvariant().Replace(" ", "");
            if (label == null && (g.GetComponent<Slider>() != null || g.GetComponent<TMP_Dropdown>() != null) && Loc.Has(own)) name = () => Loc.T(own);
            var slider = g.GetComponent<Slider>();
            if (slider != null)
                return new NavItem(id, () => Loc.T("ui_slider", name(), Percent(slider)))
                {
                    Adjust = d => { slider.value = Mathf.Clamp(slider.value + d * (slider.maxValue - slider.minValue) / 20f, slider.minValue, slider.maxValue); return Percent(slider); },
                    Details = details, OnFocus = () => Hover(g),
                };
            var drop = g.GetComponent<TMP_Dropdown>();
            if (drop != null)
                return new NavItem(id, () => Loc.T("ui_selector", name(), Chosen(drop)))
                {
                    Adjust = d => { drop.value = Mathf.Clamp(drop.value + d, 0, drop.options.Count - 1); return Chosen(drop); },
                    Details = details, OnFocus = () => Hover(g),
                };
            if (Mark(g) != null)
                return new NavItem(id, () => Loc.T("ui_checkbox", name(), Loc.T(UiKit.On(Mark(g)) ? "ui_checked" : "ui_unchecked")))
                {
                    Activate = () => Click(g, () => Say.Text(Loc.T(UiKit.On(Mark(g)) ? "ui_checked" : "ui_unchecked"))) ? null : Loc.T("ui_cannot"),
                    Details = details, OnFocus = () => Hover(g),
                };
            return new NavItem(id, () =>
            {
                var s = g != null ? g.GetComponent<Selectable>() : null;
                return s != null && (!s.enabled || !s.IsInteractable()) ? Loc.T("ui_disabled", name()) : name();
            })
            {
                Activate = () => Click(g) ? null : Loc.T("ui_cannot"),
                Details = details, OnFocus = () => Hover(g),
            };
        }

        /// <summary>The check mark of a toggle that is only a button with a picture, shown or hidden.</summary>
        private static GameObject Mark(GameObject g)
        {
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
                if (t.gameObject != g && t.name.IndexOf("checkmark", StringComparison.OrdinalIgnoreCase) >= 0) return t.gameObject;
            return null;
        }

        private static string Percent(Slider s) => Mathf.RoundToInt(100f * (s.value - s.minValue) / Mathf.Max(0.0001f, s.maxValue - s.minValue)) + " %";
        private static string Chosen(TMP_Dropdown d) => d.value >= 0 && d.value < d.options.Count ? d.options[d.value].text : "";

        public static string Path(GameObject g)
        {
            string p = g.name + "#" + g.transform.GetSiblingIndex();
            for (var t = g.transform.parent; t != null; t = t.parent) p = t.name + "/" + p;
            return p;
        }
    }
}
