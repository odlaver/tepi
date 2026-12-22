using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace Tepi
{
    // One full tour step, shown language
    sealed class NaskahLangkah
    {
        public string Id, Bab, Judul, Teks;
        // Panggung: "Kind" or "Kind;fallback"
        public string Panggung, Catatan, Cincin, Coba;
        public string[] Fitur;
    }

    // One Settings tour step
    sealed class NaskahGrup
    {
        public string Page, Grup, Judul, Untuk, Kapan, Dibiarkan, Coba;
        // Row titles lit; "*" means all
        public string[] Rows;
    }

    // Guide and tour texts, packed resource
    static class Naskah
    {
        static Dictionary<string, string[]> fitur;
        static List<string[]> langkah, grup;
        static int users;

        // Lines of the wanted kinds
        internal static List<string[]> Baca(string kinds)
        {
            var list = new List<string[]>();
            using (var s = typeof(Naskah).Assembly.GetManifestResourceStream("panduan.gz"))
            using (var z = new GZipStream(s, CompressionMode.Decompress))
            using (var r = new StreamReader(z, Encoding.UTF8))
            {
                string line;
                while ((line = r.ReadLine()) != null)
                    if (line.Length > 1 && kinds.IndexOf(line[0]) >= 0) list.Add(line.Split('\t'));
            }
            return list;
        }

        // Each Buka needs one Lepas
        public static void Buka()
        {
            users++;
            if (fitur != null) return;
            Lang.LoadPanduan();
            fitur = new Dictionary<string, string[]>(StringComparer.Ordinal);
            foreach (var p in Baca("f")) fitur[p[1]] = p;
        }

        public static void Lepas()
        {
            if (users > 0 && --users > 0) return;
            fitur = null;
            langkah = null;
            grup = null;
        }

        static string Kolom(string id, int at)
        {
            string[] p;
            return fitur != null && fitur.TryGetValue(id, out p) ? Lang.Dua(p[at], p[at + 1]) : "";
        }

        // Feature texts, markers not yet filled
        public static string Nama(string id) { return Kolom(id, 2); }
        public static string Jelas(string id) { return Kolom(id, 4); }
        public static string Cara(string id) { return Kolom(id, 6); }

        // Everyday search words per feature
        public static Dictionary<string, string> Kata()
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var p in Baca("w")) map[p[1]] = p[2];
            return map;
        }

        // Steps of one chapter, or all
        public static List<NaskahLangkah> Tur(string bab)
        {
            var list = new List<NaskahLangkah>();
            if (users == 0) return list;
            if (langkah == null) langkah = Baca("t");
            foreach (var p in langkah)
                if (bab == null || p[1] == bab)
                    list.Add(new NaskahLangkah
                    {
                        Bab = p[1], Id = p[2], Judul = Lang.Dua(p[3], p[4]), Teks = Lang.Dua(p[5], p[6]),
                        Panggung = p[7], Catatan = p[8], Cincin = p[9], Coba = p[10], Fitur = p[11].Split(',')
                    });
            return list;
        }

        // Settings steps of one page
        public static List<NaskahGrup> Halaman(string page)
        {
            var list = new List<NaskahGrup>();
            if (users == 0) return list;
            if (grup == null) grup = Baca("g");
            foreach (var p in grup)
                if (p[1] == page)
                    list.Add(new NaskahGrup
                    {
                        Page = p[1], Grup = p[3], Judul = Lang.Dua(p[4], p[5]), Untuk = Lang.Dua(p[6], p[7]),
                        Kapan = Lang.Dua(p[8], p[9]), Dibiarkan = Lang.Dua(p[10], p[11]), Rows = p[12].Split(';'), Coba = p[13]
                    });
            return list;
        }
    }

    partial class Island
    {
        // Fills {hal:}, {key.} and {kalimat:}
        string IsiNaskah(string text)
        {
            int open = text.IndexOf('{');
            if (open < 0) return text;
            Lang.LoadPanduan();
            var b = new StringBuilder();
            int done = 0;
            while (open >= 0)
            {
                int close = text.IndexOf('}', open);
                if (close < 0) break;
                string value = Penanda(text.Substring(open + 1, close - open - 1));
                if (value != null)
                {
                    b.Append(text, done, open - done).Append(value);
                    done = close + 1;
                }
                open = text.IndexOf('{', close);
            }
            b.Append(text, done, text.Length - done);
            return b.ToString();
        }

        // Null keeps unknown markers
        string Penanda(string mark)
        {
            if (mark.StartsWith("hal:", StringComparison.Ordinal)) return Lang.T("Pengaturan") + " \u203A " + JalanHalaman(mark.Substring(4));
            if (mark.StartsWith("key.", StringComparison.Ordinal))
            {
                var d = PintasanDari(mark);
                if (d == null) return null;
                string combo = HotkeyText(d.Id);
                return combo.Length > 0 ? combo : Lang.F("pintasan {0} (belum dipasang)", Lang.T(d.Name));
            }
            if (mark == "kalimat:buka")
                return settings.Get("panel.open", "hover") == "click" ? Lang.T("Klik island.") : Lang.T("Arahkan kursor ke island.");
            if (mark == "kalimat:sembunyi")
            {
                string combo = HotkeyText(HideHotkey);
                return combo.Length > 0 ? Lang.F("Tekan {0}. Tekan lagi untuk memunculkannya.", combo) : Lang.T("Sembunyikan island dari menu klik kanan.");
            }
            if (mark == "kalimat:lagu")
                return settings.GetBool("lyrics", true) ? Lang.T("Saat musik diputar, judul dan liriknya tampil di sini.") : Lang.T("Saat musik diputar, judulnya tampil di sini.");
            return null;
        }

        // Page names; guide pages may follow later
        static string JalanHalaman(string id)
        {
            string name = PrefsWindow.PlaceName(id);
            if (name.Length > 0) return name;
            return PrefsWindow.PlaceName("bantuan") + " \u203A " + Lang.T(id == "tur" ? "Tur" : "Panduan");
        }

        static HotkeyDef PintasanDari(string key)
        {
            foreach (var d in Hotkeys) if (d.Key == key) return d;
            return null;
        }
    }
}
