using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Tepi
{
    // Translation under each lyric line: one AI call per song, kept on disk
    partial class Island
    {
        internal bool TranslateOn { get { return turReading || settings.GetBool("lyrics.translate", false); } }

        static string TrLang { get { return Lang.English ? "en" : "id"; } }

        static readonly string TrFolder = Path.Combine(Settings.Dir, "lyrics", "terjemahan");

        string trAsked = "";
        bool trWarned;

        void MaybeTranslate(Lyrics l)
        {
            if (turReading || turSong != null) return;
            if (!TranslateOn || l == null || l.Lines.Count == 0 || l.Translated) return;
            var unique = new List<string>();
            var seen = new HashSet<string>();
            int chars = 0;
            foreach (var ln in l.Lines)
            {
                string t = ln.Text.Trim();
                if (t.Length == 0 || !seen.Add(t)) continue;
                unique.Add(t);
                chars += t.Length;
            }
            // Long texts are not songs; spare the quota
            if (unique.Count == 0 || unique.Count > 150 || chars > 8000) return;
            string code = TrLang, file = TrFile(unique, code);
            if (trAsked == file) return;
            trAsked = file;
            var lyr = l;
            ThreadPool.QueueUserWorkItem(delegate
            {
                string error = null;
                var map = ReadTr(file, unique);
                if (map == null)
                {
                    map = AskTr(unique, code, out error);
                    if (map != null) WriteTr(file, unique, map);
                }
                Post(delegate
                {
                    if (map == null)
                    {
                        Log.Write("lyrics translate: " + error);
                        if (!trWarned && error != null) { trWarned = true; ShowWarn(IcoTr, Lang.T("Terjemahan lirik belum jalan"), error, true); }
                        return;
                    }
                    ApplyTr(lyr, map);
                    if (lyricWin != null && !lyricWin.IsDisposed) lyricWin.Changed();
                    Kick();
                });
            });
        }

        const char IcoTr = '\uE8C1';

        // Same text as the original: no second line
        static void ApplyTr(Lyrics l, Dictionary<string, string> map)
        {
            foreach (var ln in l.Lines)
            {
                string tr;
                ln.Tr = map.TryGetValue(ln.Text.Trim(), out tr) && !Same(tr, ln.Text) ? tr : null;
            }
            l.Translated = true;
        }

        static bool Same(string a, string b)
        {
            Func<string, string> norm = s => new string(Array.FindAll(s.ToLowerInvariant().ToCharArray(), char.IsLetterOrDigit));
            return norm(a) == norm(b);
        }

        static string TrFile(List<string> lines, string code)
        {
            using (var sha = SHA1.Create())
            {
                var h = sha.ComputeHash(Encoding.UTF8.GetBytes(string.Join("\n", lines.ToArray())));
                var sb = new StringBuilder();
                for (int i = 0; i < 10; i++) sb.Append(h[i].ToString("x2"));
                return Path.Combine(TrFolder, sb + "-" + code + ".txt");
            }
        }

        // Cache: one translation per line, in order
        static Dictionary<string, string> ReadTr(string file, List<string> lines)
        {
            try
            {
                if (!File.Exists(file)) return null;
                var got = File.ReadAllLines(file, Encoding.UTF8);
                if (got.Length != lines.Count) return null;
                var map = new Dictionary<string, string>();
                for (int i = 0; i < lines.Count; i++) map[lines[i]] = got[i];
                return map;
            }
            catch (Exception) { return null; }
        }

        static void WriteTr(string file, List<string> lines, Dictionary<string, string> map)
        {
            try
            {
                Directory.CreateDirectory(TrFolder);
                var outLines = new string[lines.Count];
                for (int i = 0; i < lines.Count; i++) { string t; outLines[i] = map.TryGetValue(lines[i], out t) ? t.Replace("\n", " ") : lines[i]; }
                File.WriteAllLines(file, outLines, new UTF8Encoding(false));
            }
            catch (Exception ex) { Log.Write("lyrics translate save: " + ex.Message); }
        }

        // Numbered lines out, numbered lines back
        static Dictionary<string, string> AskTr(List<string> lines, string code, out string error)
        {
            string lang = code == "en" ? "English" : "Indonesian";
            string system = "You translate song lyrics into " + lang + ". Translate each numbered line on its own, natural and short, keeping its meaning. If a line is already in " + lang + ", repeat it unchanged. Reply with only the lines, in the same format: number|translation. No notes.";
            var sb = new StringBuilder();
            for (int i = 0; i < lines.Count; i++) sb.Append(i + 1).Append('|').Append(lines[i]).Append('\n');
            string reply = Ai.Chat(system, sb.ToString(), out error);
            if (reply == null) return null;
            var map = new Dictionary<string, string>();
            foreach (var raw in reply.Split('\n'))
            {
                string row = raw.Trim();
                int bar = row.IndexOf('|');
                int n;
                if (bar <= 0 || !int.TryParse(row.Substring(0, bar).Trim().TrimEnd('.'), out n) || n < 1 || n > lines.Count) continue;
                string t = row.Substring(bar + 1).Trim();
                if (t.Length > 0) map[lines[n - 1]] = t;
            }
            // Half or more missing: the reply went wrong
            if (map.Count * 2 < lines.Count) { error = Lang.T("Jawaban AI tidak sesuai format"); return null; }
            return map;
        }
    }
}
