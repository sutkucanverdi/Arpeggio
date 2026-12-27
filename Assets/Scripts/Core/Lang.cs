using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// The game is written in English, and every text on screen passes through T. Resources/Languages/tr.txt holds the Turkish of each one:
    /// whole texts first, then the parts between wide gaps ("Music     On"), then texts with something in them ("{0} of 5 voices").
    /// </summary>
    public static class Lang
    {
        private const string Key = "arpeggio_language";
        private static bool _ready, _turkish;
        private static readonly Dictionary<string, string> _words = new Dictionary<string, string>(), _cache = new Dictionary<string, string>();
        private static readonly List<(Regex like, string text)> _patterns = new List<(Regex, string)>();
        private static readonly Regex Gap = new Regex(" {3,}", RegexOptions.CultureInvariant), Letters = new Regex("[A-Za-z]{3}", RegexOptions.CultureInvariant);

        public static event Action Changed;
        /// <summary>Texts that were shown without a translation, for whoever adds new ones.</summary>
        public static readonly HashSet<string> Missing = new HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _ready = false; Changed = null; _words.Clear(); _cache.Clear(); _patterns.Clear(); Missing.Clear(); }

        /// <summary>English until the player chooses otherwise.</summary>
        public static bool Turkish
        {
            get { if (!_ready) { _ready = true; _turkish = PlayerPrefs.GetInt(Key, 0) == 1; } return _turkish; }
            set { if (Turkish == value) return; _turkish = value; PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }
        }

        public static string T(string s)
        {
            if (!Turkish || string.IsNullOrEmpty(s)) return s;
            if (_words.Count == 0) Load();
            if (_words.TryGetValue(s, out var t) || _cache.TryGetValue(s, out t)) return t;
            if (_cache.Count > 1500) _cache.Clear();
            return _cache[s] = Find(s);
        }

        private static string Find(string s)
        {
            if (Gap.IsMatch(s))
            {
                var b = new System.Text.StringBuilder(); int at = 0;
                foreach (Match m in Gap.Matches(s)) { b.Append(T(s.Substring(at, m.Index - at))).Append(m.Value); at = m.Index + m.Length; }
                return b.Append(T(s.Substring(at))).ToString();
            }
            foreach (var (like, text) in _patterns)
            {
                var m = like.Match(s); if (!m.Success) continue; string r = text;
                for (int i = 0; i + 1 < m.Groups.Count; i++) r = r.Replace("{" + i + "}", T(m.Groups[i + 1].Value));
                return r;
            }
            if (s.Length > 2 && s[0] == '*' && s.IndexOf('*', 1) == s.Length - 1) return "*" + T(s.Substring(1, s.Length - 2)) + "*";
            if (s[0] != '<' && Letters.IsMatch(s)) Missing.Add(s);
            return s;
        }

        private static void Load()
        {
            var file = Resources.Load<TextAsset>("Languages/tr"); if (file == null) { Debug.LogError("[Lang] Missing Resources/Languages/tr.txt"); _words["-"] = "-"; return; }
            var found = new List<(string en, string tr)>();
            foreach (var raw in file.text.Split('\n'))
            {
                string line = raw.Trim('\r', '\uFEFF'); int cut = line.IndexOf(" => ", StringComparison.Ordinal); if (cut < 0 || line[0] == '#') continue;
                string en = line.Substring(0, cut).Replace("\\n", "\n"), tr = line.Substring(cut + 4).Replace("\\n", "\n");
                if (en.Contains("{0}")) found.Add((en, tr)); else _words[en] = tr;
            }
            found.Sort((a, b) => b.en.Length.CompareTo(a.en.Length)); // the most exact one first
            foreach (var (en, tr) in found) _patterns.Add((new Regex("^" + Regex.Replace(Regex.Escape(en), @"\\\{\d\}", "(.+?)") + "$", RegexOptions.CultureInvariant | RegexOptions.Singleline), tr));
        }

        private static readonly string[] Months = { "Oca", "Şub", "Mar", "Nis", "May", "Haz", "Tem", "Ağu", "Eyl", "Eki", "Kas", "Ara" };
        public static string Date(DateTime d) => Turkish ? $"{d.Day} {Months[d.Month - 1]} {d.Year}, {d:HH\\:mm}" : d.ToString("d MMM yyyy, HH:mm", System.Globalization.CultureInfo.InvariantCulture);
    }
}
