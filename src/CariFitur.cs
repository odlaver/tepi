using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Tepi
{
    // Loose word search over the features
    sealed class CariFitur
    {
        sealed class Item
        {
            public Fitur F;
            public string Nama, Frasa;
            public string[] Judul, Kata, Teks;
            public int At, Score;
        }

        internal static readonly string[] Umum =
        {
            "ga", "gak", "nggak", "tidak", "nya", "di", "ke", "yang", "yg", "dan", "untuk", "biar", "supaya", "cara",
            "matiin", "matikan", "mematikan", "nyalain", "nyalakan", "hidupkan", "aktifkan", "ubah", "ganti", "atur",
            "aplikasi", "app", "tepi", "how", "to", "the", "a", "my", "is", "turn", "off", "on", "enable", "disable", "change", "set",
        };

        readonly List<Item> items = new List<Item>();

        public CariFitur(List<Fitur> all)
        {
            var words = Naskah.Kata();
            foreach (var f in all)
            {
                string kata, nama = Norm(Naskah.Nama(f.Id));
                words.TryGetValue(f.Id, out kata);
                items.Add(new Item
                {
                    F = f, At = items.Count, Nama = nama, Judul = Split(nama), Kata = Split(Norm(kata ?? "")),
                    Frasa = " " + Norm(kata ?? "") + " ",
                    Teks = Split(Norm(Naskah.Jelas(f.Id) + " " + Naskah.Cara(f.Id)))
                });
            }
        }

        // Rows: id, name, everyday words, text
        public CariFitur(List<string[]> rows)
        {
            foreach (var r in rows)
            {
                string nama = Norm(r[1]), kata = Norm(r[2]);
                items.Add(new Item { F = new Fitur { Id = r[0] }, At = items.Count, Nama = nama, Judul = Split(nama), Kata = Split(kata), Frasa = " " + kata + " ", Teks = Split(Norm(r[3])) });
            }
        }

        // Ids with scores; loose and text-only hits left out
        public List<KeyValuePair<string, int>> Nilai(string query)
        {
            bool close;
            var list = new List<KeyValuePair<string, int>>();
            foreach (var f in Rank(query, out close))
            {
                int score = items.Find(i => i.F == f).Score;
                if (!close && score >= 50) list.Add(new KeyValuePair<string, int>(f.Id, score));
            }
            return list;
        }

        // Lower case letters and digits only
        internal static string Norm(string s)
        {
            var b = new StringBuilder(s.Length);
            foreach (char c in s.ToLowerInvariant().Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(char.IsLetterOrDigit(c) ? c : ' ');
            return b.ToString().Trim();
        }

        internal static string[] Split(string s) { return s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); }

        // Best hits first; close means partial
        public List<Fitur> Rank(string query, out bool close)
        {
            close = false;
            var all = Split(Norm(query));
            var kept = Array.FindAll(all, w => Array.IndexOf(Umum, w) < 0);
            var words = kept.Length > 0 ? kept : all;
            var hits = new List<Item>();
            if (words.Length == 0) return new List<Fitur>();
            string whole = string.Join(" ", all);
            Gather(hits, words, whole, false);
            if (hits.Count == 0) Gather(hits, words, whole, true);
            if (hits.Count == 0 && words.Length > 1)
            {
                foreach (var it in items)
                {
                    int sum = 0;
                    foreach (var w in words) sum += Value(it, w, false);
                    if (sum >= 50) { it.Score = sum; hits.Add(it); }
                }
                close = hits.Count > 0;
            }
            hits.Sort((a, b) => a.Score != b.Score ? b.Score - a.Score : a.At - b.At);
            return hits.ConvertAll(h => h.F);
        }

        void Gather(List<Item> hits, string[] words, string whole, bool typo)
        {
            foreach (var it in items)
            {
                int sum = 0;
                bool all = true, named = true;
                foreach (var w in words)
                {
                    int v = Value(it, w, typo);
                    if (v == 0) { all = false; break; }
                    sum += v;
                    named &= Value(it.Judul, w, 100, 80) > 0;
                }
                if (!all) continue;
                // Everyday phrase first, then name matches
                bool said = whole.IndexOf(' ') > 0 && it.Frasa.IndexOf(" " + whole + " ", StringComparison.Ordinal) >= 0;
                it.Score = sum / words.Length + (it.Nama == whole ? 40 : 0) + (said ? 2000 : named ? 1000 : 0);
                hits.Add(it);
            }
        }

        static int Value(Item it, string w, bool typo)
        {
            int best = Math.Max(Value(it.Judul, w, 100, 80), Value(it.Kata, w, 70, 55));
            if (w.Length <= 2) return best;
            best = Math.Max(best, Value(it.Teks, w, 30, 20));
            if (w.Length >= 4 && best < 25 && Array.Exists(it.Judul, t => t.IndexOf(w, StringComparison.Ordinal) > 0)) best = 25;
            if (best == 0 && typo && w.Length >= 5 && (Array.Exists(it.Judul, t => Near(t, w)) || Array.Exists(it.Kata, t => Near(t, w)))) best = 20;
            return best;
        }

        static int Value(string[] tokens, string w, int whole, int start)
        {
            int best = 0;
            foreach (var t in tokens)
            {
                if (t == w) return whole;
                if (w.Length >= 3 && t.StartsWith(w, StringComparison.Ordinal)) best = start;
            }
            return best;
        }

        // One insert, delete, replace or swap
        internal static bool Near(string a, string b)
        {
            if (Math.Abs(a.Length - b.Length) > 1) return false;
            int i = 0;
            while (i < a.Length && i < b.Length && a[i] == b[i]) i++;
            if (a.Length == b.Length)
            {
                if (i == a.Length) return true;
                if (Same(a, i + 1, b, i + 1)) return true;
                return i + 1 < a.Length && a[i] == b[i + 1] && a[i + 1] == b[i] && Same(a, i + 2, b, i + 2);
            }
            return a.Length > b.Length ? Same(a, i + 1, b, i) : Same(a, i, b, i + 1);
        }

        static bool Same(string a, int i, string b, int j)
        {
            return a.Length - i == b.Length - j && string.CompareOrdinal(a, i, b, j, a.Length - i) == 0;
        }
    }
}
