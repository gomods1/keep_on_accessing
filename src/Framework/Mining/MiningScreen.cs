using System.Collections.Generic;
using KomAccess.Audio;
using KomAccess.Core;
using KomAccess.Nav;
using KomAccess.Speech;
using UnityEngine;

namespace KomAccess.Mining
{
    /// <summary>
    /// A mining round. Arrows glide the hand, Space jumps it to the nearest rock it does not touch yet (the user's choice, DECISIONS.md).
    /// Rocks nearby are heard: pan = left or right of the hand, pitch = closeness, muffled = below the hand, timbre = kind of rock.
    /// </summary>
    public sealed class MiningScreen : ModScreen
    {
        public static bool Running => Field != null && Field.Running;
        private static IMiningField Field => GameHost.Current?.Field;
        public override string Id => "mining";
        public override string Name => Loc.T("mining_title");
        public override int Priority => 50;
        public override bool IsActive() => Field != null && Field.Open;
        protected override bool Silent => true;
        protected override float RebuildInterval => 0f;
        protected override float Grace => 0f;
        protected override List<NavSection> BuildSections() => new List<NavSection>();

        private readonly List<Rock> _rocks = new List<Rock>(), _near = new List<Rock>();
        private bool _ran;
        private float _sweepAt, _autoAt, _lastTime;
        private int _step, _heard;
        private Vector2 _heardAt;
        private Rect _edge;

        protected override void OnEnter() { _ran = false; }
        protected override void OnExit() { VirtualPointer.Active = false; }

        protected override void OnUpdate()
        {
            var f = Field;
            if (f == null) return;
            if (!f.Running)
            {
                VirtualPointer.Active = false;
                _ran = false;
                return;
            }
            _rocks.Clear();
            f.Collect(_rocks);
            if (!_ran) Begin(f);
            Edge(f.Camera);
            Glide();
            if (ModConfig.AutoMine) Auto(f);
            VirtualPointer.Camera = f.Camera;
            VirtualPointer.Active = true;
            Sweep(f);
            Clock(f);
        }

        private void Begin(IMiningField f)
        {
            _ran = true;
            _lastTime = f.TimeLeft;
            _sweepAt = 0f;
            _step = 0;
            Edge(f.Camera);
            // The round starts on a rock: with 15 seconds, none are spent on finding the first one.
            VirtualPointer.World = _edge.center;
            if (Nearest(f, false, out var r)) VirtualPointer.World = r.Pos;
        }

        private void Edge(Camera c)
        {
            if (c == null) return;
            Vector3 a = c.ViewportToWorldPoint(Vector3.zero), b = c.ViewportToWorldPoint(Vector3.one);
            _edge = Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        private void Glide()
        {
            if (Keys.Ctrl) return;
            var d = new Vector2((Keys.Held(KeyCode.RightArrow) ? 1 : 0) - (Keys.Held(KeyCode.LeftArrow) ? 1 : 0),
                                (Keys.Held(KeyCode.UpArrow) ? 1 : 0) - (Keys.Held(KeyCode.DownArrow) ? 1 : 0));
            if (d == Vector2.zero) return;
            // Speed 5 crosses the screen in about two seconds, 10 in one.
            float speed = _edge.width * 0.1f * ModConfig.HandSpeed;
            var p = VirtualPointer.World + d.normalized * speed * Time.unscaledDeltaTime;
            var q = new Vector2(Mathf.Clamp(p.x, _edge.xMin, _edge.xMax), Mathf.Clamp(p.y, _edge.yMin, _edge.yMax));
            if (q != p && Time.unscaledTime > _edgeAt) { _edgeAt = Time.unscaledTime + 0.5f; Cues.Play("edge", 0.8f, Mathf.Clamp((p.x - q.x) * 100f, -1f, 1f)); }
            VirtualPointer.World = q;
        }
        private float _edgeAt;

        /// <summary>The nearest rock; beyond = only those the hand does not touch yet.</summary>
        private bool Nearest(IMiningField f, bool beyond, out Rock best)
        {
            best = default;
            float d = float.MaxValue;
            foreach (var r in _rocks)
            {
                float x = (r.Pos - VirtualPointer.World).magnitude;
                if (beyond && x <= f.Reach || x >= d) continue;
                d = x;
                best = r;
            }
            return d < float.MaxValue;
        }

        private void Jump(IMiningField f)
        {
            if (!Nearest(f, true, out var r)) { Cues.Play("none"); return; }
            VirtualPointer.World = r.Pos;
            Cues.Play(Cues.For(r.Family), 1f, 0f, 0f, 1.5f);
            _sweepAt = Time.unscaledTime + 0.25f;
        }

        /// <summary>Assist, off by default: moves on when nothing is left under the hand.</summary>
        private void Auto(IMiningField f)
        {
            if (Time.unscaledTime < _autoAt) return;
            foreach (var r in _rocks) if ((r.Pos - VirtualPointer.World).magnitude <= f.Reach * 0.8f) return;
            if (!Nearest(f, false, out var n)) return;
            float step = _edge.width * 0.1f * ModConfig.HandSpeed * Time.unscaledDeltaTime;
            VirtualPointer.World = Vector2.MoveTowards(VirtualPointer.World, n.Pos, step);
            if (VirtualPointer.World == n.Pos) _autoAt = Time.unscaledTime + 0.1f;
        }

        /// <summary>The three nearest rocks around the hand, one after another; faster when they are closer.</summary>
        private void Sweep(IMiningField f)
        {
            if (!ModConfig.Cues || Time.unscaledTime < _sweepAt) return;
            if (_step == 0)
            {
                _near.Clear();
                foreach (var r in _rocks) if ((r.Pos - VirtualPointer.World).magnitude > f.Reach) _near.Add(r);
                _near.Sort((a, b) => (a.Pos - VirtualPointer.World).sqrMagnitude.CompareTo((b.Pos - VirtualPointer.World).sqrMagnitude));
            }
            // A hand that rests hears a new rock, or one that broke, at once; the same three again only as a slow reminder of the nearest.
            if (_step == 0)
            {
                int key = 17;
                for (int i = 0; i < 3 && i < _near.Count; i++) key = key * 31 + _near[i].Id;
                bool same = key == _heard && (VirtualPointer.World - _heardAt).sqrMagnitude < 0.0004f;
                _heard = key;
                _heardAt = VirtualPointer.World;
                if (same && _near.Count > 0) { Sound(_near[0], 0.6f); _sweepAt = Time.unscaledTime + 1.1f; return; }
            }
            if (_step >= _near.Count || _step >= 3)
            {
                float d = _near.Count > 0 ? (_near[0].Pos - VirtualPointer.World).magnitude / _edge.width : 1f;
                _step = 0;
                _sweepAt = Time.unscaledTime + Mathf.Lerp(0.15f, 0.7f, Mathf.Clamp01(d * 3f));
                return;
            }
            Sound(_near[_step], 0.75f - 0.15f * _step);
            _step++;
            _sweepAt = Time.unscaledTime + 0.11f;
        }

        private void Sound(Rock r, float gain)
        {
            Vector2 v = r.Pos - VirtualPointer.World;
            float half = Mathf.Max(0.01f, _edge.width * 0.5f), near = Mathf.Clamp01(1f - v.magnitude / half);
            float muffle = Mathf.Clamp01(-v.y / (_edge.height * 0.35f));
            Cues.Play(Cues.For(r.Family), gain * (0.5f + 0.5f * near), Mathf.Clamp(v.x / (half * 0.6f), -1f, 1f), muffle, Mathf.Lerp(0.6f, 1.6f, near));
        }

        private void Clock(IMiningField f)
        {
            float t = f.TimeLeft;
            if (ModConfig.TimeWarnings)
                foreach (int s in new[] { 10, 5 })
                    if (_lastTime > s && t <= s) Say.Live("time", Loc.T("mining_left", s), 1f, 9);
            for (int s = 3; s >= 1; s--) if (_lastTime > s && t <= s) Cues.Play("tick", 0.9f);
            _lastTime = t;
        }

        protected override bool HandleScreenKeys()
        {
            var f = Field;
            if (f == null || !f.Running) return false;
            if (Keys.Down(KeyCode.Space)) { Jump(f); return true; }
            if (Keys.Pressed(KeyCode.T)) { Say.Text(f.TimeLeft > 0f ? Loc.T("mining_left", Mathf.CeilToInt(f.TimeLeft)) : Loc.T("mining_no_limit")); return true; }
            if (Keys.Pressed(KeyCode.R)) { Say.Text(Loc.N("mining_rocks", _rocks.Count) + (_rocks.Count == 1 ? ", " + Loc.T("mining_health", Mathf.CeilToInt(100f * Mathf.Clamp01(_rocks[0].Health))) : "")); return true; }
            if (Keys.Pressed(KeyCode.O)) { Say.Text(f.Gathered()); return true; }
            if (Keys.Pressed(KeyCode.Backspace)) { Say.Text(Loc.T(f.End() ? "mining_ended" : "ui_cannot")); return true; }
            // Arrows glide here, so the list keys must not answer "nothing to navigate".
            foreach (var k in new[] { KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.Return, KeyCode.Tab }) if (Keys.Down(k)) return true;
            return false;
        }
    }
}
