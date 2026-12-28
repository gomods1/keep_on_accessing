using BepInEx.Configuration;

namespace KomAccess.Core
{
    /// <summary>
    /// Mod settings, the same in both games, stored by BepInEx per game. Players change them in the game (Menus/SettingsScreen, F4);
    /// nothing here is meant to be edited by hand.
    /// </summary>
    public static class ModConfig
    {
        private static ConfigFile _cfg;
        public static ConfigEntry<bool> DebugLogEntry, DevUnknownBuildEntry, BrailleEntry, HintsEntry, CuesEntry, AutoMineEntry, TimeEntry;
        public static ConfigEntry<string> SpeechBackendEntry, LanguageEntry;
        public static ConfigEntry<float> SpeechPaceEntry;
        public static ConfigEntry<int> CueVolumeEntry, HandSpeedEntry;

        public static void Init(ConfigFile cfg)
        {
            _cfg = cfg;
            DebugLogEntry = cfg.Bind("Debug", "DebugLog", false, "Verbose mod log.");
            DevUnknownBuildEntry = cfg.Bind("Debug", "SimulateUnknownBuild", false, "Testing only (needs DebugLog): act as if the game build were not the verified one.");
            SpeechBackendEntry = cfg.Bind("Speech", "Backend", "Auto", "Prism backend name, or Auto.");
            SpeechPaceEntry = cfg.Bind("Speech", "PaceFactor", 1.0f, "Estimated speaking time factor for lines that come during mining.");
            BrailleEntry = cfg.Bind("Speech", "Braille", true, "Also send speech to braille where the screen reader supports it.");
            LanguageEntry = cfg.Bind("Speech", "Language", "auto", "Mod language: auto follows the game.");
            HintsEntry = cfg.Bind("Speech", "Hints", true, "One-line usage hints when a screen opens.");
            CuesEntry = cfg.Bind("Mining", "Cues", true, "Sounds for the rocks around the hand.");
            CueVolumeEntry = cfg.Bind("Mining", "CueVolume", 70, "Volume of the mod's sounds, 0 to 100.");
            HandSpeedEntry = cfg.Bind("Mining", "HandSpeed", 5, "How fast the arrows glide the hand, 1 to 10.");
            TimeEntry = cfg.Bind("Mining", "TimeWarnings", true, "Say when 10 and 5 seconds are left.");
            AutoMineEntry = cfg.Bind("Assists", "AutoMine", false, "Assist: the hand goes to rocks by itself.");
        }

        public static void Save() => _cfg?.Save();
        public static bool DebugLog => DebugLogEntry?.Value ?? false;
        public static bool DevUnknownBuild => DebugLog && (DevUnknownBuildEntry?.Value ?? false);
        public static string SpeechBackend => SpeechBackendEntry?.Value ?? "Auto";
        public static float SpeechPaceFactor => SpeechPaceEntry?.Value ?? 1f;
        public static bool Braille => BrailleEntry?.Value ?? true;
        public static string LanguageOverride => LanguageEntry?.Value ?? "auto";
        public static bool Hints => HintsEntry?.Value ?? true;
        // Read by the audio thread too: plain values, never the config entries themselves.
        public static bool Cues => CuesEntry?.Value ?? true;
        public static float CueVolume => (CueVolumeEntry?.Value ?? 70) / 100f;
        public static int HandSpeed => HandSpeedEntry?.Value ?? 5;
        public static bool TimeWarnings => TimeEntry?.Value ?? true;
        public static bool AutoMine => AutoMineEntry?.Value ?? false;
    }
}
