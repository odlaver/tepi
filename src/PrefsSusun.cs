using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Tepi
{
    // Settings pages, old ids, opener rows
    partial class Island
    {
        partial class PrefsWindow
        {
            // Sidebar: id, title, glyph, group, note
            static readonly string[][] Sections =
            {
                new[] { "mulai", "Mulai cepat", "\uE80F", "0", "Pilihan yang paling sering diubah" },
                new[] { "look", "Tema dan warna", "\uE790", "1", "Gelap atau terang, gaya kaca, dan warna aksen" },
                new[] { "island", "Island", "\uE737", "1", "Letak, bentuk, dan cara membuka panel" },
                new[] { "dock", "Dock", "\uE90E", "1", "Aplikasi dan widget di tepi layar" },
                new[] { "bar", "Bar atas dan sudut", "\uE78B", "1", "Bar di tepi atas dan aksi di pojok layar" },
                new[] { "music", "Musik dan lirik", "\uE8D6", "2", "Lirik di island dan jendela lirik" },
                new[] { "messages", "Notifikasi", "\uE8BD", "2", "Pesan yang tampil dan kapan ditahan" },
                new[] { "remind", "Lokasi dan pengingat", "\uE823", "2", "Cuaca, sholat, pengingatmu, minum, dan istirahat" },

                new[] { "files", "Berkas dan layar", "\uE7B8", "2", "Rak, clipboard, screenshot, dan rekaman" },
                new[] { "dikte", "Suara dan AI", "\uE720", "2", "Dikte, perintah suara, dan rekam rapat" },
                new[] { "akun", "HP dan akun", "\uE8EA", "2", "HP, tugas, dan kalender yang tersambung" },
                new[] { "agents", "Agen coding", "\uE756", "2", "Claude Code, Codex, dan lainnya" },
                new[] { "general", "Umum", "\uE713", "3", "Bahasa, jam, pembaruan, dan baterai" },
                new[] { "keys", "Pintasan", "\uE765", "3", KeysHint },
                new[] { "access", "Aksesibilitas", "\uE776", "3", "Gerak dan pembaca layar" },
                new[] { "bantuan", "Bantuan", "\uE897", "3", "Tur, pemeriksaan masalah, dan saran" },
            };

            // Headings by group number
            static readonly string[] SideHeads = { "", "Tampilan", "Fitur", "Tepi" };

            // Sub pages: id, title, glyph, parent, note
            static readonly string[][] SubPages =
            {
                new[] { "profil", "Profil", "\uE77B", "mulai", "Banyak pengaturan sekaligus, bisa diurungkan" },
                new[] { "packs", "Paket tema", "\uE771", "look", "Gambar, sapaan, dan suara dari paket tema" },
                new[] { "idle", "Saat diam", "\uE890", "island", "Isi island saat tidak ada aktivitas" },
                new[] { "home", "Ringkasan", "\uE80F", "island", "Kartu yang tampil di Ringkasan dan urutannya" },
                new[] { "tabs", "Tab panel", "\uE8A9", "island", "Tab di panel island dan urutannya" },
                new[] { "system", "Yang ditampilkan island", "\uE9D9", "island", "Tombol keyboard, flashdisk, kelas, dan unduhan" },
                new[] { "island-app", "Aplikasi tertentu", "\uE71D", "island", "Island menyingkir atau diam saat aplikasi ini di depan" },
                new[] { "dock-items", "Aplikasi dan folder", "\uE718", "dock", "Aplikasi tersemat, folder, Rak, unduhan, dan Recycle Bin" },
                new[] { "dock-widgets", "Widget", "\uE9D9", "dock", "Jam, musik, cuaca, sistem, dan lainnya di Dock" },
                new[] { "dock-look", "Tampilan", "\uE790", "dock", "Bentuk, posisi, pembesaran, dan ikon Start" },
                new[] { "dock-behave", "Perilaku", "\uE8A7", "dock", "Ruang, angka notifikasi, pratinjau jendela, dan minimize" },
                new[] { "dock-taskbar", "Pengganti taskbar", "\uE75B", "dock", "Tombol cari, Task View, tombol Windows, dan tray" },
                new[] { "notif-app", "Aplikasi dan pengirim", "\uE77B", "messages", "Aplikasi chat tambahan dan pengirim prioritas" },
                new[] { "remind-sehat", "Istirahat dan minum", "\uEB42", "remind", "Minum air, istirahat mata, dan peregangan" },
                new[] { "files-rec", "Rekam layar", "\uE714", "files", "Area pilihan ke MP4 atau GIF lewat ffmpeg" },
                new[] { "files-terima", "Terima berkas lewat QR", "\uE8EA", "files", "HP satu Wi-Fi mengunggah lewat browser" },
                new[] { "files-tidy", "Rapikan Downloads", "\uE8B7", "files", "Berkas lepas dipindah ke folder per jenis" },
                new[] { "dikte-hasil", "Hasil dikte", "\uE70B", "dikte", "Kamus, snippet, kata pengisi, dan gaya per aplikasi" },
                new[] { "dikte-perintah", "Perintah suara", "\uE720", "dikte", "Dengarkan terus, kata Tepi, dan lagu favorit" },
                new[] { "siap", "Siapkan suara dan AI", "\uE9D5", "dikte", "Cek dan lengkapi yang dibutuhkan dikte, perintah suara, dan Suruh Tepi" },
                new[] { "ai", "AI", "\uE8F2", "dikte", "Layanan AI untuk dikte, ringkasan, dan Suruh Tepi" },
                new[] { "phone", "HP", "\uE8EA", "akun", "Notifikasi, kode OTP, dan berkas dari HP" },
                new[] { "akun-kulia", "Kulia", "\uE7BE", "akun", "Tugas dan jadwal kuliah dari Kulia" },
                new[] { "akun-notion", "Notion", "\uE8F1", "akun", "Tugas dari database Notion" },
                new[] { "akun-todoist", "Todoist", "\uE73E", "akun", "Tugas dari Todoist" },
                new[] { "akun-ical", "Kalender", "\uE787", "akun", "Jadwal dan tugas dari tautan iCal" },
                new[] { "akun-spotify", "Spotify", "\uE8D6", "akun", "Memutar lagu pilihan lewat Spotify" },
                new[] { "agents-skrip", "Skrip dan MCP", "\uE943", "agents", "Aktivitas, butir, dan server MCP untuk skrip dan agent" },
                new[] { "agents-hook", "Sambungan agen", "\uE774", "agents", "Port dan batas menahan izin" },
                new[] { "agents-remote", "WSL dan SSH", "\uE756", "agents", "Agent di dalam WSL atau di server lewat SSH" },
                new[] { "general-data", "Cadangan dan setel ulang", "\uE74E", "general", "Cadangan, terjemahan, setel ulang" },
                new[] { "keys-win", "Tata jendela", "\uE7C4", "keys", "Separuh, sepertiga, seperempat, dan jendela berikutnya" },
                new[] { "keys-prompter", "Teleprompter", "\uE8A7", "keys", "Hanya aktif selama teleprompter berjalan" },
                new[] { "panduan", "Panduan", "\uE736", "bantuan", "Semua fitur Tepi dan cara memakainya" },
                new[] { "tur", "Tur", "\uE7C1", "bantuan", "Tur singkat, tur lengkap, dan bab per bagian" },
                new[] { "beban", "Pemakaian CPU dan memori", "\uE9D9", "bantuan", "CPU, memori, dan bagian Tepi yang memakainya" },
                new[] { "sehat", "Cek kesehatan", "\uE95E", "bantuan", "Hook, bar, server, izin, dan crash terakhir" },
                new[] { "about", "Tentang", "\uE946", "bantuan", "Versi dan pembuat Tepi" },
            };

            // Old id, new page, row to light
            static readonly string[][] Aliases =
            {
                new[] { "behave", "island", "Buka panel" }, new[] { "integrasi", "akun" }, new[] { "kulia", "akun-kulia" },
                new[] { "dock-bar", "bar" }, new[] { "dock-corners", "bar" },
                new[] { "cat:0", "general" }, new[] { "cat:1", "look" }, new[] { "cat:2", "island" },
                new[] { "cat:3", "dock" }, new[] { "cat:4", "music" }, new[] { "cat:5", "bantuan" },
            };

            // Unknown ids open the first page
            internal static string Resolve(string id, out string spot)
            {
                spot = null;
                foreach (var a in Aliases)
                    if (a[0] == id)
                    {
                        if (a.Length > 2) spot = a[2];
                        return a[1];
                    }
                foreach (var s in Sections) if (s[0] == id) return id;
                return SubPage(id) != null ? id : "mulai";
            }

            internal static string Resolve(string id) { string spot; return Resolve(id, out spot); }

            static string[] SubPage(string id)
            {
                foreach (var s in SubPages) if (s[0] == id) return s;
                return GuideSubPage(id);
            }

            static string ParentOf(string id)
            {
                var s = SubPage(id);
                return s != null ? s[3] : null;
            }

            // Sidebar row lit for a page
            static string SideId(string id)
            {
                while (ParentOf(id) != null) id = ParentOf(id);
                return id;
            }

            static string PageName(string id)
            {
                var sub = SubPage(id);
                if (sub != null) return Lang.T(sub[1]);
                foreach (var s in Sections) if (s[0] == id) return Lang.T(s[1]);
                return "";
            }

            // Page title, with its parent
            internal static string PlaceName(string id)
            {
                var s = SubPage(id);
                return s == null ? PageName(id) : PageName(s[3]) + " \u203A " + Lang.T(s[1]);
            }

            // Live pages: never built for search
            static bool Live(string id) { return id == "beban" || id == "sehat" || id == "panduan"; }

            // Quick setup repeats rows: not listed
            static List<string> SearchPages()
            {
                var list = new List<string>();
                foreach (var s in Sections)
                {
                    if (s[0] != "mulai") list.Add(s[0]);
                    foreach (var sub in SubPages) if (sub[3] == s[0] && !Live(sub[0])) list.Add(sub[0]);
                }
                return list;
            }

            // Row that opens another place
            NavRow Link(string title, string detail, char glyph, Action go)
            {
                var row = new NavRow { Title = title, Detail = detail ?? "", Glyph = glyph, Height = (int)(62 * Ui) };
                row.AccessibleName = row.Title;
                row.AccessibleDescription = row.Detail;
                row.AccessibleRole = AccessibleRole.Link;
                row.Open += go;
                return row;
            }

            // Sub page row, state before note
            KitRow SubRow(string id)
            {
                var s = SubPage(id);
                string state = PageState(id), note = Lang.T(s[4]);
                // Files rows keep their note too
                bool both = id == "files-rec" || id == "files-terima" || id == "files-tidy";
                return Link(Lang.T(s[1]), state == null ? note : both ? state + " · " + note : state, s[2][0], delegate { Open(id); });
            }

            static string OnOff(bool on) { return on ? Lang.T("Nyala") : Lang.T("Mati"); }

            static string Linked(bool on) { return on ? Lang.T("Tersambung") : Lang.T("Belum tersambung"); }

            int CountOn(string[] keys, bool[] fallback)
            {
                int n = 0;
                for (int i = 0; i < keys.Length; i++) if (settings.GetBool(keys[i], fallback[i])) n++;
                return n;
            }

            // Current choice shown on opener rows
            string PageState(string id)
            {
                var hub = island.sources;
                switch (id)
                {
                    case "packs":
                        string pack = settings.Get("theme.pack", "");
                        return pack.Length > 0 ? pack : Lang.T("Tanpa paket");
                    case "idle": return settings.GetBool("island.eyes", true) && settings.Get("idle.face", "eyes") != "clock" ? Lang.T("Mata") : Lang.T("Jam");
                    case "home": return Lang.F("{0} kartu", island.homeCards.Length);
                    case "tabs": return Lang.F("{0} tab", island.tabs.Length);
                    case "system":
                        return Lang.F("{0} dari {1} nyala", CountOn(new[] { "keys.caps", "keys.num", "keys.lang", "drives", "class.island", "downloads" }, new[] { true, false, true, true, true, true }), 6);
                    case "island-app":
                        int apps = island.ExceptRules().Count;
                        return apps > 0 ? Lang.F("{0} aplikasi", apps) : Lang.T("Belum ada");
                    case "dock-items": return Lang.F("{0} aplikasi", island.DockPins().Count);
                    case "dock-widgets":
                        bool replacing = settings.GetBool("dockbar.replace", false);
                        int widgets = 0;
                        foreach (var w in DockWidgetIds)
                            if (!(replacing && (w == "clock" || w == "battery")) && island.DockWidget(w)) widgets++;
                        return Lang.F("{0} widget", widgets);
                    case "dock-look":
                        string pos = settings.Get("dockbar.pos", "bottom");
                        return (settings.Get("dockbar.style", "float") == "full" ? Lang.T("Selebar layar") : Lang.T("Mengambang")) + ", "
                            + (pos == "left" ? Lang.T("Kiri") : pos == "right" ? Lang.T("Kanan") : Lang.T("Bawah")).ToLower();
                    case "dock-behave":
                        string hide = settings.Get("dockbar.hide", "never");
                        return hide == "auto" ? Lang.T("Otomatis") : hide == "smart" ? Lang.T("Saat tertutup") : Lang.T("Selalu tampil");
                    case "dock-taskbar": return settings.GetBool("dockbar.replace", false) ? Lang.T("Mengganti taskbar") : Lang.T("Tidak dipakai");
                    case "notif-app": return Lang.F("{0} aplikasi, {1} pengirim", CommaList(settings.Get("notif.apps", "")).Length, CommaList(settings.Get("notif.vip", "")).Length);
                    case "remind-sehat":
                        int on = CountOn(new[] { "drink", "eyes", "stretch" }, new[] { false, false, false });
                        return on > 0 ? Lang.F("{0} dari {1} nyala", on, 3) : Lang.T("Mati");
                    case "files-rec": return OnOff(settings.GetBool("screenrec", false));
                    case "files-terima": return OnOff(settings.GetBool("terima", false));
                    case "files-tidy": return OnOff(settings.GetBool("tidy", false));
                    case "dikte-perintah": return OnOff(settings.GetBool("listen", false));
                    case "siap":
                        int missing = (island.DictMissing() != null ? 1 : 0) + (Ai.Ready(Ai.Text) ? 0 : 1);
                        return missing == 0 ? Lang.T("Sudah lengkap") : Lang.F("{0} perlu dilengkapi", missing);
                    case "ai": return Ai.Label(Ai.Text);
                    case "phone": return island.phone == null ? Lang.T("Mati") : island.phone.IsPaired ? Lang.T("Tersambung") : Lang.T("Nyala");
                    case "akun-kulia": return Linked(island.KuliaOn);
                    case "akun-notion": return Linked(hub != null && hub.Notion != null);
                    case "akun-todoist": return Linked(hub != null && hub.Todoist != null);
                    case "akun-ical": return Linked(hub != null && hub.Feeds.Count > 0);
                    case "akun-spotify": return Linked(SpotifyLink.Connected);
                    case "about": return "Tepi " + AppVersion;
                }
                return null;
            }

            // One place for the row's default
            KitSwitch CaptureSwitch() { return Switch("capture.show", true, null); }

            // Row renamed after its builder made it
            void Retitle(KitRow r, string title, string detail)
            {
                r.Title = Lang.T(title);
                if (detail != null) r.Detail = Lang.T(detail);
                r.Glyph = GlyphFor(r.Title);
                if (r.Field == null) return;
                r.Field.AccessibleName = r.Title;
                r.Field.AccessibleDescription = r.Detail;
            }
        }
    }
}
