using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace KomAccess.Core
{
    /// <summary>
    /// The mod's own strings: one keyed table per language, embedded from Lang/*.txt ("key = text",
    /// {0} placeholders, "\n" for a line break). The framework's strings and the game mod's own are merged. The game's language
    /// (GameHost.LangCode) picks the table; English fills gaps and logs the missing key once.
    /// Game text always comes from the game's own localization.
    /// </summary>
    public static class Loc
    {
        private static readonly Dictionary<string, Dictionary<string, string>> Tables = new Dictionary<string, Dictionary<string, string>>();
        private static readonly HashSet<string> Warned = new HashSet<string>();

        public static void Init(params Assembly[] assemblies)
        {
            foreach (var asm in assemblies)
            foreach (var res in asm.GetManifestResourceNames())
            {
                if (!res.EndsWith(".txt")) continue;
                string lang = res.Substring(0, res.Length - 4);
                lang = lang.Substring(lang.LastIndexOf('.') + 1).ToLowerInvariant();
                if (!Tables.TryGetValue(lang, out var table)) Tables[lang] = table = new Dictionary<string, string>();
                using (var s = asm.GetManifestResourceStream(res))
                using (var r = new StreamReader(s))
                {
                    string line;
                    while ((line = r.ReadLine()) != null)
                    {
                        line = line.Trim();
                        if (line.Length == 0 || line.StartsWith("#")) continue;
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        table[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim().Replace("\\n", "\n");
                    }
                }
                Log.Info("Loaded " + table.Count + " mod strings for language " + lang);
            }
        }

        /// <summary>False until the game has loaded its settings: nothing localized may be spoken before that.</summary>
        public static bool Ready => GameHost.Current != null && GameHost.Current.Ready;

        /// <summary>The game's language (GameHost), or the player's override.</summary>
        public static string LangCode
        {
            get
            {
                string forced = ModConfig.LanguageOverride;
                if (!string.IsNullOrEmpty(forced) && forced != "auto") return forced;
                return Ready ? GameHost.Current.LangCode : "en";
            }
        }

        /// <summary>Chinese and Japanese end a sentence with their own full stop, without a space.</summary>
        public static bool FullWidth => LangCode == "zh-hans" || LangCode == "ja";

        /// <summary>A number with decimals, written the way the language does.</summary>
        public static string Dec(double n, string format = "0.#")
        {
            string t = n.ToString(format, System.Globalization.CultureInfo.InvariantCulture);
            string l = LangCode;
            return l == "en" || l == "zh-hans" || l == "ja" || l == "ko" ? t : t.Replace('.', ',');
        }

        public static System.Globalization.CultureInfo Culture => System.Globalization.CultureInfo.InvariantCulture;

        public static string T(string key, params object[] args)
        {
            string s = null;
            string lang = LangCode;
            if (Tables.TryGetValue(lang, out var t)) t.TryGetValue(key, out s);
            if (s == null && Tables.TryGetValue("en", out var en))
            {
                en.TryGetValue(key, out s);
                if (s != null && lang != "en" && Warned.Add(lang + ":" + key))
                    Log.Warn("String " + key + " missing in " + lang + "; using English.");
            }
            if (s == null)
            {
                if (Warned.Add("?:" + key)) Log.Warn("Missing string: " + key);
                return key;
            }
            if (args != null && args.Length > 0)
            {
                try { s = string.Format(s, args); }
                catch (FormatException) { Log.Warn("Bad format for string " + key); }
            }
            return s;
        }

        /// <summary>Count-aware lookup: "key_1" for one, "key_few" for 2 to 4 in Russian, else "key", when those strings exist.</summary>
        public static string N(string key, long n, params object[] more)
        {
            var args = new object[1 + (more?.Length ?? 0)];
            args[0] = n;
            if (more != null) Array.Copy(more, 0, args, 1, more.Length);
            return T(Form(key, n), args);
        }

        /// <summary>The key's form for this number.</summary>
        public static string Form(string key, long n)
        {
            if (n < 0) n = -n;
            string f = null;
            if (LangCode == "pl") f = n == 1 ? "_1" : n % 10 >= 2 && n % 10 <= 4 && (n % 100 < 12 || n % 100 > 14) ? "_few" : null;
            else if (LangCode == "ru") f = n % 100 >= 11 && n % 100 <= 14 ? null : n % 10 == 1 ? "_1" : n % 10 >= 2 && n % 10 <= 4 ? "_few" : null;
            else if (n == 1) f = "_1";
            return f != null && Has(key + f) ? key + f : key;
        }

        /// <summary>Gendered lookup: "key_f" for a female subject when the current language has it (Spanish adjectives).</summary>
        public static string G(string key, bool female, params object[] args)
        {
            if (female && Tables.TryGetValue(LangCode, out var t) && t.ContainsKey(key + "_f")) return T(key + "_f", args);
            return T(key, args);
        }

        public static bool Has(string key)
        {
            if (Tables.TryGetValue(LangCode, out var t) && t.ContainsKey(key)) return true;
            return Tables.TryGetValue("en", out var en) && en.ContainsKey(key);
        }

        /// <summary>Every language table and its keys, for the release check.</summary>
        public static IEnumerable<KeyValuePair<string, Dictionary<string, string>>> AllTables => Tables;
    }
}
