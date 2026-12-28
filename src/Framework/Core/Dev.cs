#if DEV
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using KomAccess.Nav;
using UnityEngine;
using UnityEngine.UI;

namespace KomAccess.Core
{
    /// <summary>
    /// Development builds only: tools/dev.py writes dev-cmd.txt, the mod runs its lines in order and writes dev-done.txt with the first line's id
    /// when the last one has finished. Works without window focus. Commands:
    /// key ctrl+up | hold right MS | wait MS | screen ID [SECONDS] | ok ID (close that window if it opens) | running (until the timer runs) | focus ID-PREFIX | state | dump NAME | shot NAME | speed N, and those of the game (GameHost.DevCommand).
    /// </summary>
    public static class Dev
    {
        private static readonly Queue<string> Queue = new Queue<string>();
        private static string _id, _screen;
        private static bool _running, _soft;
        private static float _end, _holdEnd, _speed = 1f;
        private static string At(string f) => Path.Combine(AccessPlugin.Dir, f);

        public static void Tick()
        {
            Application.runInBackground = true;
            if (UnityEngine.Screen.fullScreen) UnityEngine.Screen.SetResolution(1280, 720, false);
            Keys.Injected.Clear();
            if (Time.unscaledTime > _holdEnd) Keys.InjectedHeld.Clear();
            if (_speed != 1f && Time.timeScale == 1f) Time.timeScale = _speed;
            if (_id == null) Load();
            if (_id == null) return;
            if (_screen != null)
            {
                if (ScreenRouter.Active?.Id == _screen) { _screen = null; _end = 0f; }
                else if (Time.unscaledTime < _end) return;
                else if (_soft) { _screen = null; _end = 0f; }
                else { Log.Speech("dev", "TIMEOUT waiting for screen " + _screen + ", now " + (ScreenRouter.Active?.Id ?? "none")); _screen = null; Queue.Clear(); }
            }
            if (_running)
            {
                if (GameHost.Current.Field != null && GameHost.Current.Field.Running) { _running = false; _end = 0f; }
                else if (Time.unscaledTime < _end) return;
                else { Log.Speech("dev", "TIMEOUT: no round is running"); _running = false; Queue.Clear(); }
            }
            if (Time.unscaledTime < _end) return;
            if (Queue.Count == 0) { File.WriteAllText(At("dev-done.txt"), _id); _id = null; return; }
            string line = Queue.Dequeue();
            try { Run(line); }
            catch (Exception ex) { Log.Speech("dev", "FAILED " + line + ": " + (ex.InnerException ?? ex).Message); Log.Error("dev " + line + ": " + ex); }
        }

        private static void Load()
        {
            string p = At("dev-cmd.txt");
            if (!File.Exists(p)) return;
            string[] lines;
            try { lines = File.ReadAllLines(p); File.Delete(p); } catch (IOException) { return; }
            if (lines.Length == 0) return;
            _id = lines[0];
            for (int i = 1; i < lines.Length; i++) if (lines[i].Trim().Length > 0) Queue.Enqueue(lines[i].Trim());
        }

        private static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

        private static void Run(string line)
        {
            string[] a = line.Split(' ');
            switch (a[0])
            {
                case "key":
                    foreach (var n in a[1].Split('+')) Keys.Injected.Add(Code(n));
                    Log.Speech("key", a[1]);
                    _end = Time.unscaledTime + 0.06f;
                    break;
                case "hold":
                    foreach (var n in a[1].Split('+')) { Keys.InjectedHeld.Add(Code(n)); Keys.Injected.Add(Code(n)); }
                    Log.Speech("key", "hold " + a[1] + " " + a[2]);
                    _end = _holdEnd = Time.unscaledTime + F(a[2]) / 1000f;
                    break;
                case "wait": _end = Time.unscaledTime + F(a[1]) / 1000f; break;
                case "ok": // closes this window if it opens within a second
                    _screen = a[1]; _soft = true; _end = Time.unscaledTime + 1f;
                    { var rest = Queue.ToArray(); Queue.Clear(); Queue.Enqueue("okpress " + a[1]); foreach (var r in rest) Queue.Enqueue(r); }
                    break;
                case "okpress": if (ScreenRouter.Active?.Id == a[1]) { ScreenRouter.Active.Nav.ActivateCurrent(); _end = Time.unscaledTime + 0.4f; } break;
                case "screen": _soft = false; _screen = a[1]; _end = Time.unscaledTime + (a.Length > 2 ? F(a[2]) : 5f); break;
                case "running": _running = true; _end = Time.unscaledTime + 7f; break;
                case "focus": if (ScreenRouter.Active == null || !ScreenRouter.Active.Nav.FocusPrefix(line.Substring(6))) Log.Speech("dev", "no item " + line.Substring(6)); break;
                case "state": Log.Speech("dev", "screen " + (ScreenRouter.Active?.Id ?? "none") + ", focus " + (ScreenRouter.Active?.Nav.Current?.Id ?? "none") + ", " + GameHost.Current.DevState()); break;
                case "dump": File.WriteAllText(At("dump_" + a[1] + ".txt"), Texts(), Encoding.UTF8); break;
                case "shot": ScreenCapture.CaptureScreenshot(At("shot_" + a[1] + ".png")); _end = Time.unscaledTime + 0.4f; break;
                case "speed": _speed = F(a[1]); Time.timeScale = _speed; break;
                case "automine": ModConfig.AutoMineEntry.Value = a[1] == "1"; break;
                case "cuelog": ModConfig.DebugLogEntry.Value = a[1] == "1"; break;
                case "click": { var g = Find(line.Substring(6)); Log.Speech("dev", g == null ? "no object " + a[1] : "click " + Ui.UiKit.Click(g)); _end = Time.unscaledTime + 0.15f; break; }
                case "hover": { var g = Find(line.Substring(6)); Ui.UiKit.Hover(g); Log.Speech("dev", g == null ? "no object " + a[1] : "hovered"); break; }
                case "root": { var g = Find(line.Substring(5)); if (g == null) Log.Speech("dev", "no object " + a[1]); else { var sb = new StringBuilder(); Walk(g.transform, g.name, sb); Log.Speech("dev", "\n" + sb); } break; }
                default: if (!GameHost.Current.DevCommand(a)) Log.Speech("dev", "unknown command " + a[0]); break;
            }
        }

        private static KeyCode Code(string n)
        {
            switch (n)
            {
                case "up": return KeyCode.UpArrow; case "down": return KeyCode.DownArrow; case "left": return KeyCode.LeftArrow; case "right": return KeyCode.RightArrow;
                case "enter": return KeyCode.Return; case "esc": return KeyCode.Escape; case "ctrl": return KeyCode.LeftControl; case "shift": return KeyCode.LeftShift;
                case "alt": return KeyCode.LeftAlt; case "back": return KeyCode.Backspace;
            }
            if (n.Length == 1 && char.IsDigit(n[0])) return KeyCode.Alpha0 + (n[0] - '0');
            return (KeyCode)Enum.Parse(typeof(KeyCode), n, true);
        }

        /// <summary>An active object by name, or by the end of its path when the name is not unique.</summary>
        private static GameObject Find(string name)
        {
            foreach (var x in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!name.Contains("/")) { if (x.name == name) return x.gameObject; continue; }
                string p = x.name;
                for (var q = x.parent; q != null; q = q.parent) p = q.name + "/" + p;
                if (p.EndsWith(name)) return x.gameObject;
            }
            return null;
        }

        /// <summary>Every visible text and control with its place in the hierarchy.</summary>
        private static string Texts()
        {
            var sb = new StringBuilder();
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) Walk(root.transform, root.name, sb);
            return sb.ToString();
        }

        /// <summary>What a button does: the methods set on it in the editor.</summary>
        private static string Calls(Button b)
        {
            string s = "";
            if (b != null) for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++) s += " -> " + b.onClick.GetPersistentTarget(i)?.GetType().Name + "." + b.onClick.GetPersistentMethodName(i);
            return s;
        }

        private static void Walk(Transform t, string path, StringBuilder sb)
        {
            if (!t.gameObject.activeInHierarchy) return;
            var txt = t.GetComponent<TMPro.TMP_Text>();
            var sel = t.GetComponent<Selectable>();
            if (txt != null) sb.Append("T ").Append(path).Append(" = ").Append((txt.text ?? "").Replace("\n", "\\n")).Append('\n');
            if (sel != null) sb.Append(sel.GetType().Name).Append(sel.IsInteractable() && sel.enabled ? " " : " (off) ").Append(path).Append(Calls(sel as Button)).Append('\n');
            var img = t.GetComponent<Image>();
            if (img != null && img.sprite != null && img.enabled) sb.Append("IMG ").Append(path).Append(" = ").Append(img.sprite.name).Append('\n');
            if (t.GetComponent(GameHost.Current.TooltipType) != null) sb.Append("TIP ").Append(path).Append('\n');
            foreach (Transform c in t) Walk(c, path + "/" + c.name, sb);
        }
    }
}
#endif
