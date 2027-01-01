using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Tepi
{
    // Settings search: rows by everyday words
    sealed class CariBaris
    {
        // Everyday word to row wording
        static readonly string[] Sama =
        {
            "font|huruf", "tulisan|huruf|teks", "solat|sholat", "shalat|sholat", "salat|sholat", "azan|adzan|sholat|adhan", "adzan|sholat", "adhan|prayer",
            "wa|whatsapp", "hape|hp|phone", "ponsel|hp|phone", "handphone|hp|phone", "telepon|hp|phone", "bening|kaca", "tembus|transparan|kaca", "glass|kaca", "dark|gelap",
            "startup|mulai bersama|start with", "autostart|mulai bersama|start with", "boot|mulai bersama|start with", "update|pembaruan|versi baru|new version", "upgrade|pembaruan|versi baru|update",
            "perbarui|pembaruan|versi baru", "reset|setel ulang|kembalikan", "default|setel ulang|kembalikan|reset|restore", "bawaan|default|setel ulang|kembalikan", "backup|cadangan|ekspor|export",
            "pintasan|shortcut", "hotkey|shortcut|pintasan", "inggris|bahasa|english", "english|language", "indonesia|bahasa|language", "cas|charger", "ngecas|charger", "lokasi|kota|negara", "location|city|country",
            "gede|ukuran|lebar|perbesar", "besar|ukuran|lebar|perbesar", "kecil|ukuran|mini", "size|width", "pindah|letak|geser|posisi", "posisi|letak|geser", "position|placement",
            "umpet|sembunyi", "hilang|sembunyi", "animasi|gerak|motion", "animation|motion", "lemot|hemat|cpu|memori", "berat|hemat|cpu|memori", "ram|memori|memory", "ss|screenshot",
            "berkas|file", "tautan|link", "unduh|download", "unduhan|download", "unggah|upload", "pratinjau|preview", "sakelar|toggle", "sematkan|pin", "cadangan|backup", "templat|template", "gulir|scroll",
        };

        // "page|title" to the guide's search words
        readonly Dictionary<string, string> kata = new Dictionary<string, string>(StringComparer.Ordinal);
        // Each word with its other names
        readonly string[][] words;
        readonly int tier;

        CariBaris(string[][] words, int tier, Dictionary<string, string> kata) { this.words = words; this.tier = tier; this.kata = kata; }

        public CariBaris(List<Fitur> all)
        {
            var map = Naskah.Kata();
            foreach (var f in all)
            {
                string w;
                map.TryGetValue(f.Id, out w);
                w = CariFitur.Norm(Naskah.Nama(f.Id) + " " + w);
                foreach (var r in f.Rows)
                {
                    int at = r.IndexOf('|');
                    if (at < 0) continue;
                    string key = r.Substring(0, at + 1) + Lang.T(r.Substring(at + 1)), old;
                    kata[key] = kata.TryGetValue(key, out old) ? old + " " + w : w;
                }
            }
        }

        // Tiers: row, its words, typos
        public CariBaris For(string query, int level)
        {
            var all = CariFitur.Split(CariFitur.Norm(query));
            var kept = Array.FindAll(all, w => w != "mode" && Array.IndexOf(CariFitur.Umum, w) < 0);
            return new CariBaris(Array.ConvertAll(kept.Length > 0 ? kept : all, Lain), level, kata);
        }

        static string[] Lain(string w)
        {
            var hit = Array.Find(Sama, l => l.StartsWith(w + "|", StringComparison.Ordinal));
            return hit == null ? new[] { w } : hit.Split('|');
        }

        // Page name holds every word
        public bool Names(string place)
        {
            string name = CariFitur.Norm(place);
            return words.Length > 0 && Array.TrueForAll(words, w => w[0].Length > 2 && Has(name, w));
        }

        // Row text, read once per search
        public sealed class Teks
        {
            public string Title, Name, Seen, More, Home;
        }

        public Teks Read(KitRow r, string page, string place)
        {
            string more;
            if (!kata.TryGetValue(page + "|" + r.Title, out more)) more = Pola(page + "|" + r.Title);
            return new Teks { Title = r.Title, Name = CariFitur.Norm(r.Title), Seen = CariFitur.Norm(r.Detail + " " + Options(r.Field)), More = more, Home = CariFitur.Norm(place) };
        }

        // "{0}" in a name fits any text
        string Pola(string row)
        {
            foreach (var kv in kata)
            {
                int k = kv.Key.IndexOf("{0}", StringComparison.Ordinal);
                if (k > 0 && row.Length > kv.Key.Length - 3 && row.StartsWith(kv.Key.Substring(0, k), StringComparison.Ordinal) && row.EndsWith(kv.Key.Substring(k + 3), StringComparison.Ordinal)) return kv.Value;
            }
            return "";
        }

        // Zero when a word is missing
        public int Score(Teks t)
        {
            if (words.Length == 0) return 0;
            string title = t.Name, seen = t.Seen, more = t.More, home = t.Home;
            int sum = 0;
            bool own = false;
            foreach (var w in words)
            {
                // Short everyday words name one thing
                bool brief = w[0].Length < 3 && w.Length > 1;
                int v = brief && (Has(title + " " + seen + " " + more, w[1])) ? 5 : Has(title, w) ? 4 : Has(seen, w) ? 2 : tier > 0 && Has(more, w) ? 1 : 0;
                if (v == 0 && tier == 2 && w[0].Length >= 5) v = Close(title, w[0]) ? 3 : Close(more, w[0]) ? 1 : 0;
                own |= v > 0;
                if (v == 0 && !Has(home, w)) return 0;
                sum += v;
            }
            return own ? 1 + sum * 12 / words.Length : 0;
        }

        static bool Has(string text, string[] any) { return Array.Exists(any, w => Has(text, w)); }

        static bool Has(string text, string w)
        {
            if (w.Length > 2) return text.IndexOf(w, StringComparison.Ordinal) >= 0;
            return text.StartsWith(w, StringComparison.Ordinal) || text.IndexOf(" " + w, StringComparison.Ordinal) >= 0;
        }

        static bool Close(string text, string w) { return Array.Exists(CariFitur.Split(text), t => CariFitur.Near(t, w)); }

        static string Options(Control c)
        {
            var seg = c as KitSegmented;
            if (seg != null) return string.Join(" ", seg.Items);
            var pop = c as KitPopup;
            return pop != null && pop.Items.Length <= 12 ? string.Join(" ", pop.Items) : "";
        }
    }
}
