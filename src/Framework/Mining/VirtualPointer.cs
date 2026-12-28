using HarmonyLib;
using KomAccess.Core;
using KomAccess.Patches;
using UnityEngine;

namespace KomAccess.Mining
{
    /// <summary>
    /// The mining hand. Both games put it where Input.mousePosition is, every frame, so while a round runs the mod answers that call.
    /// Outside a round the real mouse is left alone.
    /// </summary>
    public static class VirtualPointer
    {
        public static bool Active;
        public static Vector2 World;
        public static Camera Camera;

        public static void Apply(Harmony h) =>
            PatchRegistry.TryPatch(h, "UnityEngine.Input", "get_mousePosition", typeof(VirtualPointer), prefix: nameof(Prefix));

        private static bool Prefix(ref Vector3 __result)
        {
            if (!Active || Camera == null) return true;
            Vector3 s = Camera.WorldToScreenPoint(new Vector3(World.x, World.y, 0f));
            __result = new Vector3(s.x, s.y, 0f);
            return false;
        }
    }
}
