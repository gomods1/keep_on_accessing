using System;
using System.IO;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using KomAccess.Audio;
using KomAccess.Core;
using KomAccess.Speech;
using UnityEngine;

namespace KomAccess
{
    /// <summary>Base of both mods' plugins: starts the framework around the game's host.</summary>
    public abstract class AccessPlugin : BaseUnityPlugin
    {
        public const string Version = "0.1.0";
        public static string Dir { get; private set; }
        protected abstract GameHost CreateHost();

        private void Awake()
        {
            Dir = Path.GetDirectoryName(Info.Location);
            ModConfig.Init(Config);
            Log.Init(Logger, Dir);
            var host = GameHost.Current = CreateHost();
            Log.Info(host.Name + " access mod " + Version + " starting.");
            BuildCheck.Run(host);
            Loc.Init(typeof(AccessPlugin).Assembly, GetType().Assembly);
            Buffers.Init();
            Say.Init(Dir);
            Cues.Init(typeof(AccessPlugin).Assembly);
            Patches.PatchRegistry.ApplyAll(new Harmony(Info.Metadata.GUID), typeof(AccessPlugin).Assembly, GetType().Assembly);
            var go = new GameObject("KomAccess");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<Controller>();
        }
    }

    /// <summary>Compares the game's assembly with the build the mod was verified on.</summary>
    public static class BuildCheck
    {
        public static bool Known = true;
        public static void Run(GameHost host)
        {
            try
            {
                long size = new FileInfo(host.GameType.Assembly.Location).Length;
                Known = size == host.KnownAssemblySize && !ModConfig.DevUnknownBuild;
                Log.Info("Game assembly: " + size + " bytes" + (Known ? " (the verified build)." : " (NOT the verified build)."));
            }
            catch (Exception ex) { Log.Warn("Build check failed: " + ex.Message); }
        }
    }
}
