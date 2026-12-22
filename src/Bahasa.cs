using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace Tepi
{
    // Language files in lang\<code>.txt: text only
    sealed class LangFile
    {
        public string Name = "", Translator = "";
        public bool EnglishFallback = true;
        public Dictionary<string, string> Text;
        public int Bad, Mismatch, Empty, Dupes;
        public bool Truncated;
        public readonly List<int> BadLines = new List<int>();
    }

    static partial class Lang
    {
        public const int FileMax = 2 << 20, EntryMax = 10000, TextMax = 4000, ListMax = 40;
        public const string TemplateName = "templat.txt";

        // Loaded language; null for Indonesian and English
        static volatile Dictionary<string, string> pack;
        public static string Code = "id";
        public static int Gen;

        public static string Folder { get { return Path.Combine(Settings.Dir, "lang"); } }

        // ab, abc, or ab-XYZ; never a path
        public static bool ValidCode(string code)
        {
            if (code == null || code == "id" || code == "en") return false;
            int dash = code.IndexOf('-');
            string head = dash < 0 ? code : code.Substring(0, dash), tail = dash < 0 ? "" : code.Substring(dash + 1);
            if (head.Length < 2 || head.Length > 3 || (dash >= 0 && (tail.Length < 2 || tail.Length > 8))) return false;
            foreach (char c in head) if (c < 'a' || c > 'z') return false;
            foreach (char c in tail) if ((c < 'a' || c > 'z') && (c < '0' || c > '9')) return false;
            return true;
        }

        public static bool Loaded { get { return pack != null; } }

        // Last loaded file: entries, bad lines, mismatches
        public static int[] Stats = new int[3];

        // Pick a language; a file is read only here
        public static void Use(string code)
        {
            code = (code ?? "").Trim().ToLowerInvariant();
            if (code.Length == 0) code = "id";
            Dictionary<string, string> d = null;
            bool english = code == "en";
            if (code != "id" && code != "en")
            {
                LangFile f = ValidCode(code) ? Load(Path.Combine(Folder, code + ".txt"), code) : null;
                Stats = f == null ? new int[3] : new[] { f.Text.Count, f.Bad, f.Mismatch };
                // Missing or empty file: English
                if (f != null && f.Text.Count > 0) { d = f.Text; english = f.EnglishFallback; }
                else { english = true; code = "en"; }
            }
            pack = d;
            English = english;
            Code = code;
            Gen++;
        }

        static string Pack(string id)
        {
            var d = pack;
            string s;
            return d != null && d.TryGetValue(id, out s) ? s : null;
        }

        // Files in the lang folder: code and name
        public static List<string[]> Files()
        {
            var list = new List<string[]>();
            try
            {
                if (!Directory.Exists(Folder)) return list;
                foreach (var path in Directory.EnumerateFiles(Folder, "*.txt"))
                {
                    if (list.Count >= ListMax) break;
                    string code = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                    if (!ValidCode(code)) continue;
                    string name = HeaderName(path);
                    if (name == null) continue;
                    list.Add(new[] { code, name.Length > 0 ? name : code });
                }
            }
            catch (Exception ex) { Log.Write("lang list: " + ex.Message); }
            list.Sort((a, b) => string.Compare(a[1], b[1], StringComparison.CurrentCultureIgnoreCase));
            return list;
        }

        // Header only; null when too large
        static string HeaderName(string path)
        {
            try
            {
                if (new FileInfo(path).Length > FileMax) return null;
                using (var r = new StreamReader(path, new UTF8Encoding(false, true), true))
                    for (int n = 0; n < 40; n++)
                    {
                        string line = r.ReadLine();
                        if (line == null) break;
                        string key, value;
                        if (!ParseLine(line, out key, out value)) continue;
                        if (key == "id") break;
                        if (key == "name") return Clean(value, 40);
                    }
            }
            catch (Exception) { }
            return "";
        }

        static string Clean(string s, int max)
        {
            var sb = new StringBuilder();
            foreach (char c in s) if (!char.IsControl(c) && sb.Length < max) sb.Append(c);
            return sb.ToString().Trim();
        }

        public static LangFile Load(string path, string tag)
        {
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists) { Log.Write("lang " + tag + ": file missing"); return null; }
                if (info.Length > FileMax) { Log.Write("lang " + tag + ": over " + (FileMax >> 20) + " MB, not loaded"); return null; }
                string text = new UTF8Encoding(false, true).GetString(File.ReadAllBytes(path));
                var f = Parse(text);
                Log.Write("lang " + tag + ": " + f.Text.Count + " entries, " + f.Bad + " bad lines, " + f.Mismatch + " placeholder mismatches" + (f.Truncated ? ", truncated" : ""));
                return f;
            }
            catch (Exception ex) { Log.Write("lang " + tag + ": " + ex.GetType().Name); return null; }
        }

        // key = "value", one per line
        public static LangFile Parse(string text)
        {
            var f = new LangFile { Text = new Dictionary<string, string>(StringComparer.Ordinal) };
            if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1);
            string id = null;
            bool entries = false;
            int ids = 0, no = 0, start = 0;
            while (start <= text.Length)
            {
                int end = text.IndexOf('\n', start);
                if (end < 0) end = text.Length;
                string line = text.Substring(start, end - start);
                start = end + 1;
                no++;
                if (line.EndsWith("\r")) line = line.Substring(0, line.Length - 1);
                string t = line.Trim(' ', '\t');
                if (t.Length == 0 || t[0] == '#') continue;
                string key, value;
                bool ok = ParseLine(line, out key, out value);
                if (ok && !entries && (key == "name" || key == "translator" || key == "fallback"))
                {
                    if (key == "name") f.Name = Clean(value, 40);
                    else if (key == "translator") f.Translator = Clean(value, 80);
                    else if (value == "en" || value == "id") f.EnglishFallback = value == "en";
                    else ok = false;
                }
                else if (ok && key == "id" && value.Length > 0)
                {
                    if (++ids > EntryMax) { f.Truncated = true; break; }
                    entries = true;
                    id = value;
                }
                else if (ok && key == "en" && id != null) { }
                else if (ok && key == "tr" && id != null)
                {
                    if (value.Length == 0) f.Empty++;
                    else if (Holes(id) != Holes(value)) f.Mismatch++;
                    else if (f.Text.ContainsKey(id)) f.Dupes++;
                    else f.Text[id] = value;
                    id = null;
                }
                else ok = false;
                if (!ok)
                {
                    // A broken line drops its entry
                    f.Bad++;
                    if (f.BadLines.Count < 20) f.BadLines.Add(no);
                    id = null;
                }
            }
            return f;
        }

        static bool ParseLine(string line, out string key, out string value)
        {
            key = value = null;
            int eq = line.IndexOf('=');
            if (eq <= 0) return false;
            key = line.Substring(0, eq).Trim(' ', '\t').ToLowerInvariant();
            string rest = line.Substring(eq + 1).Trim(' ', '\t');
            if (key.Length == 0 || key.Length > 12 || rest.Length < 2 || rest[0] != '"' || rest[rest.Length - 1] != '"') return false;
            return Unescape(rest.Substring(1, rest.Length - 2), out value);
        }

        // \n \r \t \\ \" only
        static bool Unescape(string s, out string value)
        {
            value = null;
            if (s.Length > TextMax * 2) return false;
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c != '\\') { if (char.IsControl(c) && c != '\t') return false; sb.Append(c); continue; }
                if (++i >= s.Length) return false;
                switch (s[i])
                {
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case '\\': sb.Append('\\'); break;
                    case '"': sb.Append('"'); break;
                    default: return false;
                }
            }
            if (sb.Length > TextMax) return false;
            value = sb.ToString();
            return true;
        }

        static string Escape(string s)
        {
            return s.Replace("\\", "\\\\").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
        }

        // Placeholder signature; same means safe to format
        public static string Holes(string s)
        {
            var used = new SortedSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '}') { if (i + 1 < s.Length && s[i + 1] == '}') { i++; continue; } return Raw(s); }
                if (c != '{') continue;
                if (i + 1 < s.Length && s[i + 1] == '{') { i++; continue; }
                int j = s.IndexOf('}', i + 1);
                if (j < 0) return Raw(s);
                string item = s.Substring(i, j - i + 1);
                if (!ValidItem(item)) return Raw(s);
                used.Add(item);
                i = j;
            }
            return string.Join("", used);
        }

        // {n}, {n,width} or {n:format}; nothing else
        static bool ValidItem(string item)
        {
            int i = 1, d = 0;
            while (i < item.Length && item[i] >= '0' && item[i] <= '9') { i++; d++; }
            if (d < 1 || d > 2) return false;
            if (item[i] == ',')
            {
                i++;
                if (item[i] == '-') i++;
                d = 0;
                while (item[i] >= '0' && item[i] <= '9') { i++; d++; }
                if (d < 1 || d > 3) return false;
            }
            if (item[i] == ':') return item.IndexOf('{', i) < 0;
            return i == item.Length - 1;
        }

        // Not a format string: braces must match exactly
        static string Raw(string s)
        {
            var raw = new StringBuilder("raw:");
            foreach (char c in s) if (c == '{' || c == '}') raw.Append(c);
            return raw.ToString();
        }

        // Every English pair, translation left empty
        public static string WriteTemplate()
        {
            Directory.CreateDirectory(Folder);
            string path = Path.Combine(Folder, TemplateName);
            var sb = new StringBuilder();
            sb.Append("# Tepi language file. Copy to <code>.txt, for example es.txt, and fill every tr line.\r\n");
            sb.Append("# id is the Indonesian source, en is the English reference, tr is your translation.\r\n");
            sb.Append("# Keep {0}, {1} and the \\n escapes. An empty tr falls back.\r\n");
            sb.Append("name = \"\"\r\n");
            sb.Append("translator = \"\"\r\n");
            sb.Append("fallback = \"en\"\r\n");
            foreach (var kv in en)
            {
                sb.Append("\r\nid = \"").Append(Escape(kv.Key)).Append("\"\r\n");
                sb.Append("en = \"").Append(Escape(kv.Value)).Append("\"\r\n");
                sb.Append("tr = \"\"\r\n");
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            return path;
        }

        public static int EnglishCount { get { return en.Count; } }
    }

    partial class Island
    {
        partial class PrefsWindow
        {
            // Indonesia, English, then the lang folder
            void LanguageRows(Action<KitRow> add)
            {
                var files = Lang.Files();
                if (files.Count == 0)
                    add(Row(Lang.T("Bahasa"), null, Seg(new[] { "Indonesia", "English" }, Lang.English ? 1 : 0, i => { island.SetLanguage(i == 1 ? "en" : "id"); Relayout(); })));
                else
                {
                    var names = new List<string> { "Indonesia", "English" };
                    var codes = new List<string> { "id", "en" };
                    foreach (var f in files) { names.Add(f[1]); codes.Add(f[0]); }
                    int at = codes.IndexOf(Lang.Code);
                    if (at < 0) at = Lang.English ? 1 : 0;
                    add(Row(Lang.T("Bahasa"), null, Popup(names.ToArray(), at, i => { island.SetLanguage(codes[i]); Relayout(); })));
                }
            }

            // Cadangan dan setel ulang › Lanjutan
            void LanguageFileRows(Action<KitRow> add)
            {
                string detail = Lang.Loaded
                    ? Lang.F("{0} teks, {1} baris rusak, {2} placeholder salah", Lang.Stats[0], Lang.Stats[1], Lang.Stats[2])
                    : Lang.T("Berkas teks di folder lang");
                KitRow row = null;
                row = Row(Lang.T("Bahasa lain"), detail, Button(Lang.T("Buat berkas terjemahan"), false, delegate
                {
                    try
                    {
                        string path = Lang.WriteTemplate();
                        row.Detail = Lang.F("{0} teks ditulis ke {1}", Lang.EnglishCount, Lang.TemplateName);
                        Process.Start("explorer.exe", "/select,\"" + path + "\"");
                    }
                    catch (Exception ex) { row.Detail = Lang.T("Templat gagal ditulis"); Log.Write("lang template: " + ex.Message); }
                    row.Invalidate();
                }));
                row.Glyph = (char)0xE8C1;
                add(row);
            }
        }
    }
}
