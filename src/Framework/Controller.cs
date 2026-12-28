using System;
using KomAccess.Audio;
using KomAccess.Core;
using KomAccess.Help;
using KomAccess.Nav;
using KomAccess.Speech;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KomAccess
{
    /// <summary>While a transition covers everything. Says nothing; keys wait.</summary>
    public sealed class BusyScreen : ModScreen
    {
        public override string Id => "busy";
        public override string Name => "";
        public override int Priority => 98;
        public override bool IsActive() => GameHost.Current.Busy;
        protected override bool Silent => true;
        protected override float RebuildInterval => 0f;
        protected override System.Collections.Generic.List<NavSection> BuildSections() => new System.Collections.Generic.List<NavSection>();
        protected override bool HandleScreenKeys() => true;
    }

    /// <summary>The per-frame driver on a persistent object. Everything that touches the game runs here, on its main thread.</summary>
    public sealed class Controller : MonoBehaviour
    {
        private bool _greeted;
        private float _readyAt = -1f;

        private void Start()
        {
            ScreenRouter.Register(new Menus.SettingsScreen());
            ScreenRouter.Register(new BusyScreen());
            ScreenRouter.Register(new Mining.MiningScreen());
            GameHost.Current.Register();
            ScreenRouter.Register(new Ui.FallbackScreen());
            Buffers.Status.Refresher = GameHost.Current.Status;
        }

        private void Update()
        {
            try
            {
#if DEV
                Dev.Tick();
#endif
                if (!_greeted)
                {
                    if (!Loc.Ready) return;
                    if (_readyAt < 0f) _readyAt = Time.unscaledTime;
                    if (Time.unscaledTime - _readyAt < 0.5f) return;
                    _greeted = true;
                    Say.Event(Loc.T("mod_loaded", GameHost.Current.Name, AccessPlugin.Version));
                    if (!BuildCheck.Known) Say.Event(Loc.T("mod_unknown_build"));
                }
                // The mod moves the focus. The game's own keyboard navigation would click a second time.
                if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = false;
                GameHost.Current.Tick();
                if (HelpMode.Open || Menus.SettingsScreen.Open) Keys.ModalFrame = Time.frameCount;
                if (HelpMode.HandleKeys() || GlobalKeys()) ScreenRouter.UpdateNoInput();
                else ScreenRouter.Update();
                Deferred.Tick();
                Say.Tick();
            }
            catch (Exception ex) { Log.Error("Controller.Update: " + ex); }
        }

        /// <summary>Keys that work everywhere. Returns true when one was used this frame.</summary>
        private static bool GlobalKeys()
        {
            if (Keys.Ctrl)
            {
                if (Keys.Down(KeyCode.UpArrow)) { Buffers.Deeper(); return true; }
                if (Keys.Down(KeyCode.DownArrow)) { Buffers.TowardTop(); return true; }
                if (Keys.Down(KeyCode.LeftArrow)) { Buffers.Switch(-1); return true; }
                if (Keys.Down(KeyCode.RightArrow)) { Buffers.Switch(1); return true; }
                return false;
            }
            if (Keys.Pressed(KeyCode.F1)) { HelpMode.Toggle(); return true; }
            if (Keys.Pressed(KeyCode.F2)) { Say.Text(Say.Last); return true; }
            if (Keys.Pressed(KeyCode.F4) && !Mining.MiningScreen.Running) { Menus.SettingsScreen.Open = !Menus.SettingsScreen.Open; return true; }
            if (Keys.Pressed(KeyCode.M))
            {
                string m = GameHost.Current.Money();
                if (!string.IsNullOrEmpty(m)) { Say.Text(m); return true; }
            }
            return false;
        }

        private void OnApplicationQuit()
        {
            AudioEngine.Stop();
            Say.Shutdown();
            Log.Close();
        }
    }
}
