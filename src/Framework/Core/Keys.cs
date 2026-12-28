using System.Collections.Generic;
using UnityEngine;

namespace KomAccess.Core
{
    /// <summary>The mod's reading of the keyboard, the same in both games (both have the legacy input manager switched on).</summary>
    public static class Keys
    {
#if DEV
        /// <summary>Keys pressed by the test channel for exactly one frame, and keys it holds down.</summary>
        public static readonly HashSet<KeyCode> Injected = new HashSet<KeyCode>(), InjectedHeld = new HashSet<KeyCode>();
#endif
        public static bool Down(KeyCode k)
        {
#if DEV
            if (Injected.Contains(k)) return true;
#endif
            return Input.GetKeyDown(k);
        }

        public static bool Held(KeyCode k)
        {
#if DEV
            if (Injected.Contains(k) || InjectedHeld.Contains(k)) return true;
#endif
            return Input.GetKey(k);
        }

        public static bool Ctrl => Held(KeyCode.LeftControl) || Held(KeyCode.RightControl);
        public static bool Shift => Held(KeyCode.LeftShift) || Held(KeyCode.RightShift);
        public static bool Alt => Held(KeyCode.LeftAlt) || Held(KeyCode.RightAlt);
        /// <summary>Enter, the number pad's Enter or Space.</summary>
        public static bool Submit => Down(KeyCode.Return) || Down(KeyCode.KeypadEnter) || Down(KeyCode.Space);
        /// <summary>Key pressed with exactly the given modifiers.</summary>
        public static bool Pressed(KeyCode k, bool ctrl = false, bool shift = false, bool alt = false) =>
            Down(k) && Ctrl == ctrl && Shift == shift && Alt == alt;
        /// <summary>A mod window (help, settings) is open or closed this frame: the game must not see Escape.</summary>
        public static int ModalFrame = -10;
        public static bool ModalActive => Time.frameCount - ModalFrame <= 1;
    }
}
