using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Tepi
{
    // Own process from the system list
    sealed class LoadMeter : IDisposable
    {
        [DllImport("ntdll.dll")] static extern int NtQuerySystemInformation(int cls, IntPtr buf, int len, out int ret);

        public sealed class Sample
        {
            public long At, Cpu, Glass, DockThread, Switches, PrivateWs;
            public int Threads;
            public readonly long[] Parts = new long[Prof.PartCount];
        }

        // Shares of one core over the window
        public sealed class View
        {
            public double Seconds, Cpu, Island, Dock, Bar, Glass, Lyric, Other, Wakes;
            public long PrivateWs;
            public int Threads;
        }

        const int MaxBuf = 16 * 1024 * 1024, Keep = 11;
        IntPtr buf;
        int len = 512 * 1024;
        readonly long pid;
        readonly List<Sample> ring = new List<Sample>();

        public LoadMeter() { using (var me = Process.GetCurrentProcess()) pid = me.Id; }

        public void Take()
        {
            var s = Read();
            if (s == null) return;
            ring.Add(s);
            if (ring.Count > Keep) ring.RemoveAt(0);
        }

        // Oldest to newest; null until two samples
        public View Now()
        {
            if (ring.Count < 2) return null;
            Sample a = ring[0], b = ring[ring.Count - 1];
            double span = b.At - a.At;
            if (span <= 0) return null;
            Func<double, double> pct = x => Math.Max(0, x) * 100 / span;
            // Parts are microseconds, times 100 ns
            var v = new View
            {
                Seconds = span / 1e7,
                Cpu = pct(b.Cpu - a.Cpu),
                Island = pct((b.Parts[Prof.PartIsland] - a.Parts[Prof.PartIsland]) * 10.0),
                Dock = pct((b.Parts[Prof.PartDock] - a.Parts[Prof.PartDock]) * 10.0 + (b.DockThread - a.DockThread)),
                Bar = pct((b.Parts[Prof.PartBar] - a.Parts[Prof.PartBar]) * 10.0),
                Lyric = pct((b.Parts[Prof.PartLyric] - a.Parts[Prof.PartLyric]) * 10.0),
                Glass = pct(b.Glass - a.Glass),
                Wakes = Math.Max(0, b.Switches - a.Switches) / (span / 1e7),
                PrivateWs = b.PrivateWs,
                Threads = b.Threads,
            };
            v.Other = Math.Max(0, v.Cpu - v.Island - v.Dock - v.Bar - v.Lyric - v.Glass);
            return v;
        }

        Sample Read()
        {
            if (!Fill()) return null;
            var s = new Sample { At = (long)(Stopwatch.GetTimestamp() * (1e7 / Stopwatch.Frequency)) };
            for (int i = 0; i < Prof.PartCount; i++) s.Parts[i] = Prof.PartUs(i);
            int off = 0;
            while (true)
            {
                IntPtr p = buf + off;
                // x64 SYSTEM_PROCESS_INFORMATION
                if (Marshal.ReadIntPtr(p, 0x50).ToInt64() == pid)
                {
                    int n = Marshal.ReadInt32(p, 4);
                    s.Threads = n;
                    s.PrivateWs = Marshal.ReadInt64(p, 8);
                    s.Cpu = Marshal.ReadInt64(p, 40) + Marshal.ReadInt64(p, 48);
                    for (int i = 0; i < n; i++)
                    {
                        IntPtr t = p + 0x100 + i * 0x50;
                        long cpu = Marshal.ReadInt64(t, 0) + Marshal.ReadInt64(t, 8);
                        s.Switches += (uint)Marshal.ReadInt32(t, 0x40);
                        string name;
                        if (!Prof.Threads.TryGetValue((int)Marshal.ReadIntPtr(t, 0x30).ToInt64(), out name)) continue;
                        if (name == "frost" || name == "dock frost") s.Glass += cpu;
                        else if (name == "dock frames") s.DockThread += cpu;
                    }
                    return s;
                }
                int next = Marshal.ReadInt32(p, 0);
                if (next == 0) return null;
                off += next;
            }
        }

        bool Fill()
        {
            for (int i = 0; i < 4; i++)
            {
                if (buf == IntPtr.Zero) buf = Marshal.AllocHGlobal(len);
                int need;
                int st = NtQuerySystemInformation(5, buf, len, out need);
                if (st == 0) return true;
                // Too small: grow, bounded
                if (st != unchecked((int)0xC0000004) || len >= MaxBuf) return false;
                Marshal.FreeHGlobal(buf);
                buf = IntPtr.Zero;
                len = Math.Min(MaxBuf, Math.Max(len * 2, need + 64 * 1024));
            }
            return false;
        }

        public void Dispose()
        {
            if (buf != IntPtr.Zero) Marshal.FreeHGlobal(buf);
            buf = IntPtr.Zero;
            ring.Clear();
        }
    }

    // One line on the health page
    sealed class HealthCheck
    {
        public string Title, Detail, Report, FixText;
        public char Glyph;
        public Action Fix;
    }

    partial class Island
    {
        sealed partial class DockWindow
        {
            public StartKey WinKeys { get { return startKey; } }

            public void RestartKeys()
            {
                if (startKey == null) return;
                StopKeys();
                StartKeys();
            }
        }

        sealed partial class TopBar
        {
            public bool Registered { get { return registered; } }
            public bool Hides { get { return AutoHide; } }

            public void Reregister()
            {
                if (closing) return;
                Reserve(false);
                Place();
            }
        }

        partial class PrefsWindow
        {
            // Sub pages: id, title, glyph, parent, note
            static readonly string[][] SubPages =
            {
                new[] { "profil", "Profil", "\uE77B", "general", "Banyak pengaturan sekaligus, bisa diurungkan" },
                new[] { "dock-look", "Tampilan", "\uE790", "dock", "Bentuk, posisi, ukuran ikon, dan ikon Start" },
                new[] { "dock-behave", "Perilaku", "\uE8A7", "dock", "Sembunyi, pratinjau jendela, minimize, dan kapsul cari" },
                new[] { "dock-items", "Aplikasi dan folder", "\uE718", "dock", "Aplikasi tersemat, folder, Rak, unduhan, dan Recycle Bin" },
                new[] { "dock-widgets", "Widget", "\uE9D9", "dock", "Jam, musik, cuaca, sistem, dan lainnya di Dock" },
                new[] { "dock-taskbar", "Pengganti taskbar", "\uE75B", "dock", "Tombol cari, Task View, tombol Windows, dan tray" },
                new[] { "dock-bar", "Bar atas", "\uE737", "dock", "Sembunyi otomatis, status, lirik, dan desktop virtual" },
                new[] { "dock-corners", "Sudut layar", "\uE7F4", "dock", "Sudut membulat dan Sudut aktif" },
                new[] { "files-rec", "Rekam layar", "\uE714", "files", "Area pilihan ke MP4 atau GIF lewat ffmpeg" },
                new[] { "files-terima", "Terima berkas lewat QR", "\uE8EA", "files", "HP satu Wi-Fi mengunggah lewat browser" },
                new[] { "files-tidy", "Rapikan Downloads", "\uE8B7", "files", "Berkas lepas dipindah ke folder per jenis" },
                new[] { "dikte-hasil", "Hasil dikte", "\uE70B", "dikte", "Kamus, snippet, kata pengisi, dan gaya per aplikasi" },
                new[] { "agents-skrip", "Skrip dan MCP", "\uE943", "agents", "Aktivitas, butir, dan server MCP untuk skrip dan agent" },
                new[] { "agents-hook", "Server hook", "\uE774", "agents", "Port dan batas menahan izin" },
                new[] { "agents-remote", "WSL dan SSH", "\uE756", "agents", "Agent di dalam WSL atau di server lewat SSH" },
                new[] { "keys-win", "Tata jendela", "\uE7C4", "keys", "Separuh, sepertiga, seperempat, dan jendela berikutnya" },
                new[] { "keys-prompter", "Teleprompter", "\uE8A7", "keys", "Hanya aktif selama teleprompter berjalan" },
                new[] { "beban", "Beban", "\uE9D9", "about", "CPU, memori, dan bagian Tepi yang memakainya" },
                new[] { "sehat", "Cek kesehatan", "\uE95E", "about", "Hook, bar, server, izin, dan crash terakhir" },
            };

            // Live pages: never built for search
            static bool Live(string id) { return id == "beban" || id == "sehat"; }

            // Pages, then sub pages, in reading order
            static List<string> SearchPages()
            {
                var list = new List<string>();
                foreach (var s in Sections)
                {
                    list.Add(s[0]);
                    foreach (var sub in SubPages) if (sub[3] == s[0] && !Live(sub[0])) list.Add(sub[0]);
                }
                return list;
            }

            // Page title, with its parent
            static string PlaceName(string id)
            {
                var s = SubPage(id);
                return s == null ? PageName(id) : PageName(s[3]) + " \u203A " + Lang.T(s[1]);
            }

            static string[] SubPage(string id)
            {
                foreach (var s in SubPages) if (s[0] == id) return s;
                return null;
            }

            static string ParentOf(string id)
            {
                var s = SubPage(id);
                return s != null ? s[3] : null;
            }

            KitRow SubRow(string id) { return SubRow(id, null); }

            // State, when given, leads the note
            KitRow SubRow(string id, string state)
            {
                var s = SubPage(id);
                string note = Lang.T(s[4]);
                var row = new NavRow { Title = Lang.T(s[1]), Detail = state == null ? note : state + " · " + note, Glyph = s[2][0], Height = (int)(62 * Ui) };
                row.AccessibleName = row.Title;
                row.AccessibleDescription = row.Detail;
                row.AccessibleRole = AccessibleRole.Link;
                row.Open += delegate { Open(id); };
                return row;
            }

            // Pintasan page groups, in order
            static readonly int[] KeysMain = { SpotHotkey, KeysHotkey, SuruhHotkey, NoteHotkey, MicHotkey, HideHotkey };
            static readonly int[] KeysText = { PlainHotkey, DictPasteHotkey, FixHotkey, TranslateHotkey, ScreenTextHotkey, AskHotkey };
            const string KeysHint = "Klik, lalu tekan kombinasi baru. Backspace mengosongkan.";

            // "3 dari 13 terpasang"
            string BoundCount(bool prompter)
            {
                int all = 0, set = 0;
                foreach (var d in Hotkeys)
                {
                    if (prompter ? !d.Prompter : !IsWindowHotkey(d.Id)) continue;
                    all++;
                    if (island.HotkeyText(d.Id).Length > 0) set++;
                }
                return Lang.F("{0} dari {1} terpasang", set, all);
            }

            static string Pct(double v) { return v.ToString("0.0", Fmt.Id) + "%"; }

            // Settings › Tentang › Beban

            List<KitRow> loadRows;
            LoadMeter.View loadView;

            void LoadRows(Action<KitRow> add, Action<string> cap)
            {
                var meter = new LoadMeter();
                var timer = new System.Windows.Forms.Timer { Interval = 1000 };
                Prof.Watch(true);
                string wait = Lang.T("Mengukur…");
                Func<string, char, KitRow> row = (title, glyph) =>
                {
                    var r = Row(title, wait, null);
                    r.Glyph = glyph;
                    return r;
                };
                KitRow cpu = row(Lang.T("CPU"), '\uE950'), mem = row(Lang.T("Memori"), '\uE964'), threads = row(Lang.T("Thread"), '\uE9F5'), wakes = row(Lang.T("Bangun CPU"), '\uE916');
                KitRow isl = row(Lang.T("Island"), KitRow.MarkGlyph), dock = row(Lang.T("Dock"), '\uE90E'), bar = row(Lang.T("Bar atas"), '\uE737'),
                    glass = row(Lang.T("Kaca"), '\uE81E'), lyric = row(Lang.T("Jendela lirik"), '\uE8D6'), other = row(Lang.T("Bagian lain"), '\uE712');
                KitRow up = row(Lang.T("PC menyala"), '\uE823');
                loadRows = new List<KitRow> { cpu, mem, threads, wakes, isl, dock, bar, glass, lyric, other, up };
                loadView = null;
                cap(Lang.T("Rata-rata 10 detik terakhir, hanya diukur selama halaman ini terbuka"));
                add(cpu);
                add(mem);
                add(threads);
                add(wakes);
                cap(Lang.T("Per bagian, CPU dari satu core"));
                add(isl);
                add(dock);
                add(bar);
                add(glass);
                add(lyric);
                add(other);
                cap(Lang.T("Sistem"));
                add(up);
                Say(up, Uptime.Detail());
                cap(Lang.T("Bandingkan dengan Task Manager"));
                var tm = Row(Lang.T("CPU di Task Manager"), Lang.F("Tab Detail membagi dengan {0} prosesor logis", Environment.ProcessorCount), null);
                tm.Glyph = '\uE9D2';
                add(tm);
                var tmMem = Row(Lang.T("Memori di Task Manager"), Lang.T("Tab Detail, kolom Memori (set kerja privat aktif)"), null);
                tmMem.Glyph = '\uE964';
                add(tmMem);
                var copy = Row(Lang.T("Angka sekarang"), Lang.T("Teks biasa, untuk ditempel di issue"), Button(Lang.T("Salin angka"), false, delegate
                {
                    try { Clipboard.SetText(LoadText()); }
                    catch (Exception ex) { Log.Write("salin beban: " + ex.Message); }
                }));
                copy.Glyph = '\uE8C8';
                add(copy);

                Action show = delegate
                {
                    Say(up, Uptime.Detail());
                    var v = meter.Now();
                    if (v == null) return;
                    loadView = v;
                    Say(cpu, Lang.F("{0} dari satu core", Pct(v.Cpu)));
                    Say(tm, Lang.F("Tab Detail membagi dengan {0} prosesor logis: {1} di sini, {2} di sana", Environment.ProcessorCount, Pct(v.Cpu), Pct(v.Cpu / Environment.ProcessorCount)));
                    Say(mem, Lang.F("{0} private working set", Fmt.Bytes(v.PrivateWs)));
                    Say(threads, v.Threads.ToString(CultureInfo.InvariantCulture));
                    Say(wakes, Lang.F("{0} kali per detik", v.Wakes.ToString("0", Fmt.Id)));
                    Say(isl, Pct(v.Island));
                    Say(dock, island.dockWin != null ? Pct(v.Dock) : Lang.T("Mati"));
                    Say(bar, island.topBar != null ? Pct(v.Bar) : Lang.T("Mati"));
                    Say(glass, island.GlassOn ? Lang.F("{0}, menangkap layar di belakang kaca", Pct(v.Glass)) : Lang.T("Mati"));
                    Say(lyric, island.lyricWin != null ? Pct(v.Lyric) : Lang.T("Tertutup"));
                    Say(other, Lang.F("{0}, termasuk halaman ini (sekitar {1})", Pct(v.Other), Pct(0.3)));
                };
                timer.Tick += delegate
                {
                    if (!Visible || WindowState == FormWindowState.Minimized) return;
                    // Top level: nothing is being timed
                    Prof.Settle();
                    meter.Take();
                    show();
                };
                cpu.Disposed += delegate
                {
                    timer.Stop();
                    timer.Dispose();
                    meter.Dispose();
                    Prof.Watch(false);
                    loadRows = null;
                };
                meter.Take();
                timer.Start();
            }

            string LoadText()
            {
                var sb = new StringBuilder();
                sb.Append("Tepi ").Append(AppVersion).Append(" · ").Append(Feedback.Windows()).Append('\n');
                var v = loadView;
                if (v != null) sb.Append(Lang.F("Rata-rata {0} detik, {1} prosesor logis", v.Seconds.ToString("0", Fmt.Id), Environment.ProcessorCount)).Append('\n');
                if (loadRows != null) foreach (var r in loadRows) sb.Append(r.Title).Append(": ").Append(r.Detail).Append('\n');
                return sb.ToString().Replace("\n", Environment.NewLine);
            }

            // Settings › Tentang › Kesehatan

            List<HealthCheck> checks;
            DateTime checkedAt;

            void HealthRows(Action<KitRow> add, Action<string> cap)
            {
                checks = HealthChecks();
                checkedAt = DateTime.Now;
                var head = Row(Lang.F("Diperiksa {0}", Fmt.Hm(checkedAt)), Lang.T("Hanya saat halaman ini dibuka. Tepi tidak mengirim apa pun sendiri."), Button(Lang.T("Periksa lagi"), false, Rebuild));
                head.Glyph = '\uE72C';
                add(head);
                string[] groups = { "Tombol", "Dock dan bar atas", "Layanan dan izin", "Crash" };
                int[] starts = { 0, 3, 6, 10 };
                for (int i = 0; i < checks.Count; i++)
                {
                    int gi = Array.IndexOf(starts, i);
                    if (gi >= 0) cap(Lang.T(groups[gi]));
                    var c = checks[i];
                    Control fix = null;
                    if (c.Fix != null)
                    {
                        var act = c.Fix;
                        fix = Button(c.FixText, false, delegate { act(); Rebuild(); });
                    }
                    var r = Row(c.Title, c.Detail, fix);
                    r.Glyph = c.Glyph;
                    add(r);
                }
                var copy = Row(Lang.T("Laporan untuk issue"), Lang.T("Versi, Windows, status di atas, dan crash terakhir. Tanpa path atau token."), Button(Lang.T("Salin laporan"), false, delegate
                {
                    try { Clipboard.SetText(HealthReport()); }
                    catch (Exception ex) { Log.Write("salin laporan: " + ex.Message); }
                }));
                copy.Glyph = '\uE8C8';
                add(copy);
            }

            static HealthCheck Check(char glyph, string title, string detail)
            {
                return new HealthCheck { Glyph = glyph, Title = title, Detail = detail, Report = detail };
            }

            static string KeySeen(DateTime utc)
            {
                return utc == DateTime.MinValue ? Lang.T("Terpasang, belum ada tombol sejak Tepi mulai") : Lang.F("Terpasang, tombol terakhir {0}", Fmt.Ago(utc));
            }

            List<HealthCheck> HealthChecks()
            {
                var list = new List<HealthCheck>();
                var d = island.dockWin;
                var keys = d != null ? d.WinKeys : null;
                HealthCheck c;

                // Keys
                if (keys == null) c = Check('\uE765', Lang.T("Hook tombol Windows"), Lang.T("Mati, hanya dipakai saat Dock menggantikan taskbar"));
                else
                {
                    c = Check('\uE765', Lang.T("Hook tombol Windows"), keys.Hooked ? KeySeen(keys.LastKeyUtc) : Lang.T("Tidak terpasang, Windows menolak hook-nya"));
                    c.FixText = Lang.T("Pasang ulang");
                    c.Fix = keys.Rehook;
                }
                list.Add(c);
                var dk = island.dictKeys;
                if (dk == null) c = Check('\uE720', Lang.T("Hook tombol dikte"), Lang.T("Mati, ikut saklar Dikte"));
                else
                {
                    c = Check('\uE720', Lang.T("Hook tombol dikte"), dk.Hooked ? KeySeen(dk.LastKeyUtc) : Lang.T("Tidak terpasang, Windows menolak hook-nya"));
                    c.FixText = Lang.T("Pasang ulang");
                    c.Fix = dk.Rehook;
                }
                list.Add(c);
                var park = island.dictPark;
                string parkText = park == null || !park.Running ? Lang.T("Mati, ikut saklar Dikte")
                    : d != null && d.WinKeyOn ? Lang.T("Diserahkan ke hook tombol Windows") : Lang.T("Berjalan, menahan fokus saat desktop kosong di depan");
                list.Add(Check('\uE7F4', Lang.T("Penahan fokus desktop"), parkText));

                // Dock and top bar
                var bar = island.topBar;
                if (bar == null) c = Check('\uE737', Lang.T("AppBar bar atas"), Lang.T("Bar atas mati"));
                else if (DockWindow.Dry) c = Check('\uE737', Lang.T("AppBar bar atas"), Lang.T("Mode uji, ruang layar tidak disisihkan"));
                else if (bar.Hides) c = Check('\uE737', Lang.T("AppBar bar atas"), Lang.T("Sembunyi otomatis, tidak memakai ruang layar"));
                else if (bar.Registered) c = Check('\uE737', Lang.T("AppBar bar atas"), Lang.T("Terdaftar, jendela yang dimaksimalkan berhenti di bawahnya"));
                else
                {
                    c = Check('\uE737', Lang.T("AppBar bar atas"), Lang.T("Tidak terdaftar, jendela bisa menutupi bar"));
                    c.FixText = Lang.T("Daftarkan lagi");
                    c.Fix = bar.Reregister;
                }
                list.Add(c);
                bool replacing = d != null && settings.GetBool("dockbar.replace", false);
                if (!replacing) c = Check('\uE90E', Lang.T("Pengganti taskbar"), Lang.T("Mati, taskbar Windows dipakai seperti biasa"));
                else if (DockWindow.Dry) c = Check('\uE90E', Lang.T("Pengganti taskbar"), Lang.T("Mode uji, taskbar tidak disentuh"));
                else if (Taskbar.Showing())
                {
                    c = Check('\uE90E', Lang.T("Pengganti taskbar"), Lang.T("Taskbar Windows tampil lagi"));
                    c.FixText = Lang.T("Sembunyikan lagi");
                    c.Fix = Taskbar.Rehide;
                }
                else c = Check('\uE90E', Lang.T("Pengganti taskbar"), Taskbar.Watching ? Lang.T("Taskbar Windows disembunyikan dan dijaga") : Lang.T("Taskbar Windows disembunyikan"));
                list.Add(c);
                if (keys == null) c = Check('\uE8A9', Lang.T("Penjaga Start"), Lang.T("Mati, ikut hook tombol Windows"));
                else if (keys.Guarding) c = Check('\uE8A9', Lang.T("Penjaga Start"), Lang.T("Aktif, Start Windows diganti Start Tepi"));
                else
                {
                    c = Check('\uE8A9', Lang.T("Penjaga Start"), Lang.T("Tidak aktif, Start Windows bisa muncul"));
                    c.FixText = Lang.T("Mulai ulang");
                    c.Fix = d.RestartKeys;
                }
                list.Add(c);

                // Services
                var hub = island.hub;
                if (hub == null) c = Check('\uE756', Lang.T("Server agent"), Lang.T("Belum berjalan"));
                else if (hub.Error != null)
                {
                    c = Check('\uE756', Lang.T("Server agent"), hub.Error);
                    c.Report = Lang.T("Port sudah dipakai aplikasi lain");
                    c.FixText = Lang.T("Buka Agen");
                    c.Fix = delegate { Go("agents-hook"); };
                }
                else
                {
                    c = Check('\uE756', Lang.T("Server agent"), Lang.F("Mendengar di 127.0.0.1:{0}", hub.Port));
                    c.Report = Lang.T("Mendengar di 127.0.0.1");
                }
                list.Add(c);
                if (!island.micPresent) c = Check('\uE720', Lang.T("Mikrofon"), Lang.T("Tidak ada mikrofon yang tersambung"));
                else if (Needs.MicDenied())
                {
                    c = Check('\uE720', Lang.T("Mikrofon"), Lang.T("Windows menolak akses mikrofon untuk aplikasi desktop"));
                    c.FixText = Lang.T("Buka izin");
                    c.Fix = island.OpenMicPrivacy;
                }
                else c = Check('\uE720', Lang.T("Mikrofon"), island.micMuted ? Lang.T("Diizinkan, sedang dimatikan") : Lang.T("Diizinkan"));
                list.Add(c);
                var phone = island.phone;
                string phoneText = phone == null ? Lang.T("Mati") : phone.Error != null ? phone.Error : !phone.IsPaired ? Lang.T("Menunggu dipasangkan")
                    : phone.Online ? Lang.T("Tersambung") : Lang.T("Dipasangkan, tidak terlihat dalam 45 detik terakhir");
                list.Add(Check('\uE8EA', Lang.T("HP"), phoneText));
                list.Add(Check('\uE72C', Lang.T("Pembaruan"), island.UpdateText()));

                // Crash
                list.Add(LastCrash());
                return list;
            }

            // Last fatal log line, and Windows dumps
            HealthCheck LastCrash()
            {
                DateTime when = DateTime.MinValue;
                string line = null;
                foreach (var path in new[] { Log.FilePath, Log.FilePath + ".1" })
                {
                    string hit = LastFatal(path);
                    if (hit == null) continue;
                    DateTime at;
                    if (hit.Length > 19 && DateTime.TryParseExact(hit.Substring(0, 19), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out at))
                    {
                        when = at;
                        line = hit.Substring(hit.IndexOf("fatal: ", StringComparison.Ordinal) + 7);
                    }
                    break;
                }
                DateTime dump = LastDump();
                string detail, report;
                if (line == null) detail = report = Lang.T("Tidak ada di log");
                else
                {
                    string first = Scrub(Fmt.OneLine(line, 160));
                    detail = Lang.F("{0}, {1}", Stamp(when), first);
                    report = when.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + ", " + first;
                }
                if (dump > when)
                {
                    detail += ". " + Lang.F("Dump Windows {0}", Stamp(dump));
                    report += ". " + Lang.F("Dump Windows {0}", dump.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
                }
                var c = Check('\uE7BA', Lang.T("Crash terakhir"), detail);
                c.Report = report;
                return c;
            }

            static string Stamp(DateTime local)
            {
                return local.Date == DateTime.Today ? Fmt.Hm(local) : local.ToString("d MMM", Fmt.Id) + " " + Fmt.Hm(local);
            }

            static string LastFatal(string path)
            {
                try
                {
                    if (!File.Exists(path)) return null;
                    using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var reader = new StreamReader(fs, Encoding.UTF8))
                    {
                        string hit = null;
                        for (var l = reader.ReadLine(); l != null; l = reader.ReadLine())
                            if (l.Length > 20 && string.CompareOrdinal(l, 20, "fatal: ", 0, 7) == 0) hit = l;
                        return hit;
                    }
                }
                catch (Exception) { return null; }
            }

            // Local WER dumps, when turned on
            static DateTime LastDump()
            {
                try
                {
                    string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CrashDumps");
                    if (!Directory.Exists(dir)) return DateTime.MinValue;
                    DateTime last = DateTime.MinValue;
                    foreach (var f in Directory.GetFiles(dir, Path.GetFileName(Application.ExecutablePath) + ".*.dmp"))
                    {
                        var t = File.GetLastWriteTime(f);
                        if (t > last) last = t;
                    }
                    return last;
                }
                catch (Exception) { return DateTime.MinValue; }
            }

            string HealthReport()
            {
                var sb = new StringBuilder();
                sb.Append("Tepi ").Append(AppVersion).Append(Lang.English ? " · en" : " · id").Append('\n');
                sb.Append(Feedback.Windows()).Append('\n');
                sb.Append(Lang.F("Diperiksa {0}", checkedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))).Append('\n').Append('\n');
                if (checks != null) foreach (var c in checks) sb.Append(c.Title).Append(": ").Append(c.Report).Append('\n');
                return Scrub(sb.ToString()).Replace("\n", Environment.NewLine);
            }

            // No paths, names, tokens, or quoted content
            static string Scrub(string s)
            {
                if (string.IsNullOrEmpty(s)) return "";
                s = Swap(s, Settings.Dir, "%APPDATA%\\Tepi");
                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (home.Length > 3) s = Regex.Replace(s, Regex.Escape(home) + @"[^\s'""<>|,;]*", "<path>", RegexOptions.IgnoreCase);
                s = Regex.Replace(s, @"(?<![%\w])[A-Za-z]:\\[^\s'""<>|,;]*", "<path>");
                s = Regex.Replace(s, @"\\\\[^\s'""<>|,;]+", "<path>");
                s = Regex.Replace(s, @"'[^'\n]*'", "'…'");
                s = Regex.Replace(s, "\"[^\"\\n]*\"", "\"…\"");
                s = Regex.Replace(s, @"[\w.+-]+@[\w-]+(\.[\w-]+)+", "<email>");
                s = Regex.Replace(s, @"\b(?=[A-Za-z_\-]*\d)[A-Za-z0-9_\-]{24,}\b", "<…>");
                s = Word(s, Environment.UserName, "<user>");
                s = Word(s, Environment.MachineName, "<pc>");
                return s;
            }

            static string Swap(string s, string what, string with)
            {
                if (string.IsNullOrEmpty(what)) return s;
                return Regex.Replace(s, Regex.Escape(what), with.Replace("$", "$$"), RegexOptions.IgnoreCase);
            }

            static string Word(string s, string what, string with)
            {
                if (string.IsNullOrEmpty(what) || what.Length < 3) return s;
                return Regex.Replace(s, @"(?<![\w])" + Regex.Escape(what) + @"(?![\w])", with, RegexOptions.IgnoreCase);
            }
        }
    }
}
