using System;
using System.Collections.Generic;

namespace Tepi
{
    // One guide chapter
    sealed class FiturBab
    {
        public string Id, Nama, Kelompok;
    }

    // Default and owning row of a switch
    sealed class FiturKunci
    {
        // "1", "0", "bar" or "-"
        public string Bawaan, Page, Row;
    }

    // One feature: guide row, tour target
    sealed class Fitur
    {
        public string Id, Bab;
        // Atur target; empty when none
        public string Page, Row;
        // Rows owned, "page|title", "page|*" for dynamic
        public string[] Rows;
        public string[] Keys, Hot;
        public View[] Views;
        public string Tab;
        public string[] Widget;
        // Outer to inner, joined by "+"
        public string State;
        public bool Flip;

        // Setting the guide switch writes
        public string FlipKey
        {
            get
            {
                if (!Flip) return null;
                string last = State.Substring(State.LastIndexOf('+') + 1);
                if (last.StartsWith("k:", StringComparison.Ordinal)) return last.Substring(2);
                return last.IndexOf(':') < 0 ? last : null;
            }
        }

        static List<Fitur> semua;
        static List<FiturBab> bab;
        static Dictionary<string, FiturKunci> kunci;
        static int users;

        // Copy order; each Muat needs one Lepas
        public static List<Fitur> Muat()
        {
            users++;
            if (semua != null) return semua;
            Lang.LoadPanduan();
            semua = new List<Fitur>();
            bab = new List<FiturBab>();
            kunci = new Dictionary<string, FiturKunci>(StringComparer.Ordinal);
            foreach (var p in Naskah.Baca("bmk"))
                if (p[0] == "b") bab.Add(new FiturBab { Id = p[1], Nama = Lang.Dua(p[2], p[3]), Kelompok = p[4] });
                else if (p[0] == "k") kunci[p[1]] = new FiturKunci { Bawaan = p[2], Page = p[3], Row = p[4] };
                else
                {
                    var views = Pecah(p[8], ',');
                    var f = new Fitur
                    {
                        Id = p[1], Bab = p[2], Page = p[3], Row = p[4], Rows = Pecah(p[5], ';'), Keys = Pecah(p[6], ','),
                        Hot = Pecah(p[7], ','), Views = new View[views.Length], Tab = p[9], Widget = Pecah(p[10], ','),
                        State = p[11], Flip = p[12] == "1"
                    };
                    for (int i = 0; i < views.Length; i++) f.Views[i] = (View)Enum.Parse(typeof(View), views[i]);
                    semua.Add(f);
                }
            return semua;
        }

        public static void Lepas()
        {
            if (users > 0 && --users > 0) return;
            semua = null;
            bab = null;
            kunci = null;
        }

        // Valid only between Muat and Lepas
        public static List<FiturBab> Babak { get { return bab; } }

        public static Fitur Cari(string id)
        {
            return semua == null ? null : semua.Find(f => f.Id == id);
        }

        public static FiturKunci Kunci(string key)
        {
            FiturKunci k;
            return kunci != null && kunci.TryGetValue(key, out k) ? k : null;
        }

        static string[] Pecah(string s, char by)
        {
            return s.Length == 0 ? new string[0] : s.Split(by);
        }
    }

    // Whether a feature shows now, else why
    sealed class FiturKeadaan
    {
        public bool Nyala;
        // Sentence and Atur target when off
        public string Kalimat, Page, Row;
        // Failing switch, when one is
        public string Key;
    }

    partial class Island
    {
        // Computed on demand, never watched
        FiturKeadaan CekFitur(Fitur f)
        {
            foreach (var part in f.State.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int colon = part.IndexOf(':');
                string kind = colon >= 0 ? part.Substring(0, colon) : part == "agen" ? part : "k";
                string arg = colon >= 0 ? part.Substring(colon + 1) : part;
                var off = CekSyarat(f, kind, arg);
                if (off != null) return off;
            }
            return new FiturKeadaan { Nyala = true, Kalimat = "", Page = f.Page, Row = f.Row };
        }

        static FiturKeadaan Mati(string sentence, string page, string row)
        {
            return new FiturKeadaan { Kalimat = Lang.T(sentence), Page = page, Row = row };
        }

        // Null when the condition holds
        FiturKeadaan CekSyarat(Fitur f, string kind, string arg)
        {
            switch (kind)
            {
                case "k":
                    if (KunciNyala(arg)) return null;
                    var k = Fitur.Kunci(arg);
                    var off = Mati(KalimatMati(arg), k == null ? f.Page : k.Page, k == null ? f.Row : k.Row);
                    off.Key = arg;
                    return off;
                case "n":
                    if (arg == "pray.city") return PrayCity() != null ? null : Mati("Kota belum dipilih.", "remind", "Kota");
                    return settings.GetInt(arg, 0) > 0 ? null : Mati("Batas cabut charger belum dipilih.", f.Page, f.Row);
                case "akun":
                    if (AkunAda(arg)) return null;
                    bool own = f.Page.StartsWith("akun-", StringComparison.Ordinal);
                    return Mati("Belum ada akun yang tersambung.", own ? f.Page : "akun", own ? f.Row : "");
                case "agen":
                    return AgenAda() ? null : Mati("Belum ada agen yang tersambung.", "agents", "");
                case "ai":
                    if (arg == "teks" ? Ai.Ready(Ai.Text) : DictMissing() == null) return null;
                    return Mati("Layanan AI belum siap.", "siap", "");
                case "key":
                    return CekPintasan(f, "key." + arg);
            }
            return null;
        }

        // Current value, same default as its row
        bool KunciNyala(string key)
        {
            switch (key)
            {
                case "island.on": return !islandOff;
                case "dockbar.on": return dockWin != null;
                case "dockbar.replace": return dockWin != null && settings.GetBool(key, false);
                case "desk.bar": return TopBarOn;
                case "phone": return settings.GetBool(key, false) && phone != null && phone.IsPaired;
            }
            if (key.StartsWith("dockbar.w.", StringComparison.Ordinal)) return DockWidget(key.Substring(10));
            var k = Fitur.Kunci(key);
            string d = k == null ? "0" : k.Bawaan;
            return settings.GetBool(key, d == "bar" ? TopBarOn : d == "1");
        }

        static string KalimatMati(string key)
        {
            switch (key)
            {
                case "island.on": return "Island sedang mati, jadi fitur ini belum terlihat.";
                case "dockbar.on": return "Dock sedang mati, jadi fitur ini belum terlihat.";
                case "dockbar.replace": return "Fitur ini bekerja saat Dock mengganti taskbar Windows.";
                case "desk.bar": return "Bar atas sedang mati, jadi fitur ini belum terlihat.";
                case "phone": return "Belum ada HP yang tersambung.";
            }
            return "Fitur ini mati.";
        }

        bool AkunAda(string kind)
        {
            switch (kind)
            {
                case "tugas": return KuliaOn || (sources != null && sources.HasTasks);
                case "jadwal": return KuliaOn || (sources != null && sources.HasEvents);
                case "kulia": return KuliaOn;
                case "notion": return sources != null && sources.Notion != null;
                case "todoist": return sources != null && sources.Todoist != null;
                case "ical": return sources != null && sources.Feeds.Count > 0;
                case "spotify": return SpotifyLink.Connected;
            }
            return false;
        }

        // Reads agent config files once
        bool AgenAda()
        {
            try
            {
                if (hub != null && HookSetup.Installed(hub.Port)) return true;
                foreach (var a in AgentKinds.All)
                    if (a.Offered && AgentSetup.Installed(a.Id)) return true;
            }
            catch (Exception ex) { Log.Write("guide agents: " + ex.Message); }
            return false;
        }

        // Tile shortcuts count as one group
        FiturKeadaan CekPintasan(Fitur f, string key)
        {
            bool set = false, taken = false;
            foreach (var d in Hotkeys)
            {
                if (d.Key != key && !d.Key.StartsWith(key + ".", StringComparison.Ordinal)) continue;
                if (HotkeyText(d.Id).Length == 0) continue;
                if (HotkeyTaken(d.Id)) taken = true;
                else set = true;
            }
            if (set) return null;
            string page = f.Page.Length > 0 ? f.Page : "keys";
            return Mati(taken ? "Shortcut-nya dipakai aplikasi lain. Pasang yang baru." : "Shortcut-nya belum dipasang.", page, f.Row);
        }
    }
}
