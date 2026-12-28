using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using KomAccess.Core;
using KomAccess.Mining;

namespace KomAccess.Audio
{
    /// <summary>The mod's sounds: short WAV files embedded in the framework (48 kHz, mono, 16 bit), rendered by tools/make_cues. See CUES.md.</summary>
    public static class Cues
    {
        private static readonly Dictionary<string, float[]> Sounds = new Dictionary<string, float[]>();
        public static IEnumerable<string> Names => Sounds.Keys;

        public static void Init(Assembly asm)
        {
            foreach (var res in asm.GetManifestResourceNames())
            {
                if (!res.StartsWith("cue.") || !res.EndsWith(".wav")) continue;
                try
                {
                    using (var s = asm.GetManifestResourceStream(res))
                    using (var m = new MemoryStream()) { s.CopyTo(m); Sounds[res.Substring(4, res.Length - 8)] = Wav(m.ToArray()); }
                }
                catch (Exception ex) { Log.Warn("Cue " + res + ": " + ex.Message); }
            }
            Log.Info("Loaded " + Sounds.Count + " cues.");
            AudioEngine.Start();
        }

        private static float[] Wav(byte[] b)
        {
            int ch = 1, rate = AudioEngine.Rate, bits = 16;
            for (int p = 12; p + 8 <= b.Length;)
            {
                string id = System.Text.Encoding.ASCII.GetString(b, p, 4);
                int n = BitConverter.ToInt32(b, p + 4);
                if (id == "fmt ") { ch = BitConverter.ToInt16(b, p + 10); rate = BitConverter.ToInt32(b, p + 12); bits = BitConverter.ToInt16(b, p + 22); }
                if (id == "data")
                {
                    if (bits != 16 || rate != AudioEngine.Rate) throw new FormatException("needs 16 bit, " + AudioEngine.Rate + " Hz; is " + bits + " bit, " + rate + " Hz");
                    var o = new float[Math.Min(n, b.Length - p - 8) / (2 * ch)];
                    for (int i = 0; i < o.Length; i++) { float v = 0; for (int c = 0; c < ch; c++) v += BitConverter.ToInt16(b, p + 8 + (i * ch + c) * 2); o[i] = v / ch / 32768f; }
                    return o;
                }
                p += 8 + n + (n & 1);
            }
            throw new FormatException("no data");
        }

        public static string For(RockFamily f)
        {
            switch (f)
            {
                case RockFamily.Ore: return "ore";
                case RockFamily.FullOre: return "full";
                case RockFamily.Treasure: return "treasure";
                default: return "rock";
            }
        }

        public static void Play(string name, float gain = 1f, float pan = 0f, float muffle = 0f, float pitch = 1f)
        {
            if (!Sounds.TryGetValue(name, out var s)) return;
            AudioEngine.Play(s, gain, pan, muffle, pitch);
#if DEV
            if (ModConfig.DebugLog) Log.Event("cue " + name + " pan " + pan.ToString("0.00") + " muffle " + muffle.ToString("0.00") + " pitch " + pitch.ToString("0.00"));
#endif
        }
    }
}
