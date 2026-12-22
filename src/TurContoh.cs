using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Windows.UI.Notifications.Management;

namespace Tepi
{
    // Made-up content for tour steps
    partial class Island
    {
        // Swapped in only while drawing
        readonly List<Action> turSwaps = new List<Action>();
        readonly List<IDisposable> turOwned = new List<IDisposable>();
        Dictionary<string, string> turShown;
        Action turFresh;
        bool sampleIn, turPhone, turReading, turSend;
        // Something shown is made up
        bool turFake;
        List<VoiceEntry> turVoice;

        // Real field and sample trade places
        void Sample<T>(T value, Func<T> get, Action<T> set)
        {
            turSwaps.Add(delegate { T real = get(); set(value); value = real; });
        }

        // Made-up data, told on the card
        void Fake<T>(T value, Func<T> get, Action<T> set)
        {
            turFake = true;
            Sample(value, get, set);
        }

        // Sample worked out each time
        void SampleNow<T>(Func<T> make, Func<T> get, Action<T> set)
        {
            bool inside = false;
            T real = default(T);
            turSwaps.Add(delegate
            {
                if (inside) set(real);
                else { real = get(); set(make()); }
                inside = !inside;
            });
        }

        void SampleSet(string key, string value)
        {
            if (turShown == null) turShown = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            turShown[key] = value;
        }

        // Shown on, whatever the setting says
        void SampleOn(string key, bool usual)
        {
            if (!settings.GetBool(key, usual)) turFake = true;
            SampleSet(key, "1");
        }

        void SamplePick(string key, string value, string usual)
        {
            if (settings.Get(key, usual) != value) turFake = true;
            SampleSet(key, value);
        }

        // Card says so while this is true
        bool StageFake { get { return turFake || turScript || turSong != null || (stage != null && stage.Toast != null); } }

        bool SampleReady { get { return turSwaps.Count > 0 || turShown != null; } }

        // True when this call put them in
        bool SampleIn()
        {
            if (sampleIn || stage == null || !SampleReady) return false;
            if (turFresh != null) turFresh();
            sampleIn = true;
            for (int i = 0; i < turSwaps.Count; i++) turSwaps[i]();
            SampleSeen();
            settings.Lend(turShown);
            return true;
        }

        void SampleOut()
        {
            if (!sampleIn) return;
            settings.Lend(null);
            // Last in, first out
            for (int i = turSwaps.Count - 1; i >= 0; i--) turSwaps[i]();
            SampleSeen();
            sampleIn = false;
        }

        // Lists built from swapped fields
        void SampleSeen()
        {
            clipShownVersion = -1;
            quotaBuilt = -1;
        }

        void SampleDrop()
        {
            SampleOut();
            turSwaps.Clear();
            turFake = false;
            turShown = null;
            turFresh = null;
            foreach (var o in turOwned) o.Dispose();
            turOwned.Clear();
        }

        // Size and side bubble, samples included
        SizeF ShownSize(out bool side)
        {
            bool lent = SampleIn();
            try
            {
                side = BubbleKind() != View.Idle;
                return ViewSize(current);
            }
            finally { if (lent) SampleOut(); }
        }

        // What one named step shows
        void SampleFor(TurStep step, Stage st)
        {
            switch (step.Id)
            {
                case "island-ringkasan":
                case "jendela-panel": SampleHome(); return;
                case "island-lingkaran": SampleTimer(); st.Bubble = View.Timer; return;
                case "diam-mata":
                    SampleOn("island.eyes", true);
                    SamplePick("idle.face", "eyes", "eyes");
                    Sample(true, () => packEyes, v => packEyes = v);
                    return;
                case "diam-jam":
                    SamplePick("idle.face", "clock", "eyes");
                    SamplePick("idle.clock.weight", "bold", "normal");
                    SamplePick("idle.left", "date", "");
                    SamplePick("idle.right", "battery", "");
                    SampleBattery();
                    return;
                case "diam-ujian": SamplePick("idle.right", "countdown", ""); SampleExam(); return;
                case "diam-tanggal": SamplePick("idle.right", "countdown", ""); SampleDate(); return;
                case "diam-cahaya": SampleOn("edge.light", true); SampleTimer(); return;
                case "kuliah-ingat": SampleClassSoon(st); return;
                case "kontrol-fokus": st.Toast = SampleInfo('\0', Lang.T("Fokus selesai"), Lang.T("3 pesan selama fokus")); return;
                case "kontrol-tidur": SampleSleep(st); return;
                case "ingat-buatan":
                    st.Toast = SampleToast(View.Pray, new IbadahItem { Name = Lang.T("Minum obat"), Minute = 480, General = true });
                    st.Toast.Flag = true;
                    return;
                case "ingat-hujan": st.Toast = SampleInfo('\uE753', Lang.F("Hujan sekitar {0} menit lagi", 30), Lang.T("Contoh")); return;
                case "ingat-sholat": SampleCity(); return;
                case "musik-lirik": SampleSet("music.view", "lyrics"); return;
                case "agen-rencana": SampleAgents(true); return;
                case "agen-kuota": SampleQuota(); return;
                case "berkas-ubah":
                case "berkas-teks": SampleConvert(step.Id == "berkas-teks" ? "jpg" : "png", 1); return;
                case "berkas-kompres": SampleConvert("jpg", 3); return;
                case "berkas-batas": SampleConvert("png", 1); SampleLimit(); return;
                case "berkas-kirim-qr": SampleSend(); return;
            }
            if (step.Kind == TurKind.Card) SampleCard(st);
            else if (step.Kind == TurKind.Panel) SamplePage(st.Page, step.Seg);
        }

        void SampleCard(Stage st)
        {
            switch (st.View)
            {
                case View.Volume: SampleVolume(); break;
                case View.AudioDevice:
                    string head = Lang.T("Headset contoh");
                    st.Toast = SampleToast(View.AudioDevice, new AudioDevice { Name = head, Form = 3 });
                    Sample(new Dictionary<string, int> { { head, 80 } }, () => btBattery, v => btBattery = v);
                    break;
                case View.Info: st.Toast = SampleInfo(Ink.IcoWifi, Lang.T("Wi-Fi butuh login"), Lang.T("Wi-Fi contoh")); break;
                case View.Privacy: st.Toast = SampleToast(View.Privacy, null); st.Toast.Title = Lang.T("Aplikasi contoh"); break;
                case View.Locks:
                    st.Toast = SampleToast(View.Locks, null);
                    st.Toast.Title = "Caps Lock";
                    st.Toast.Detail = "A";
                    st.Toast.Flag = true;
                    break;
                case View.Drive:
                    st.Toast = SampleToast(View.Drive, new DriveCard { Letter = 'E', Label = Lang.T("Flashdisk contoh"), Free = 21L << 30, Total = 32L << 30 });
                    break;
                case View.Download: SampleDownload(); break;
                case View.Meet:
                    Fake(Lang.T("Rapat contoh"), () => meetApp, v => meetApp = v);
                    Sample(false, () => micMuted, v => micMuted = v);
                    SampleNow(() => DateTime.UtcNow.AddSeconds(-724.3), () => micSinceUtc, v => micSinceUtc = v);
                    break;
                case View.Deadline:
                    var due = new KuliaTask { Id = "contoh", Title = Lang.T("Tugas contoh"), Course = Lang.T("Kelas contoh") };
                    st.Toast = SampleToast(View.Deadline, due);
                    turFresh = delegate { due.DeadlineUtc = DateTime.UtcNow.AddMinutes(14.9); };
                    break;
                case View.Class: SampleClassNow(); break;
                case View.Shot: SampleShot(st); break;
                case View.Record:
                    var rec = new ScreenRec(new Rectangle(0, 0, 64, 64), 15, false, false, "");
                    Fake(rec, () => screenRec, v => screenRec = v);
                    Sample(0, () => shotCountdown, v => shotCountdown = v);
                    turFresh = delegate { rec.StartUtc = DateTime.UtcNow.AddSeconds(-12.3); };
                    break;
                case View.Timer: SampleTimer(); break;
                case View.Otp:
                    Fake("••••••", () => otpCode, v => otpCode = v);
                    Sample(Lang.T("Aplikasi contoh"), () => otpApp, v => otpApp = v);
                    Sample(false, () => otpCopied, v => otpCopied = v);
                    break;
                case View.Dictate:
                    st.Toast = SampleToast(View.Dictate, null);
                    st.Toast.Title = Lang.T("Besok kita mulai jam 9, ya");
                    st.Toast.Detail = Lang.T("Contoh kalimat");
                    Sample(DictState.Off, () => dictState, v => dictState = v);
                    break;
                case View.Approve: SampleApproval(); break;
                case View.Done: SampleDone(st); break;
                case View.Notif: st.Toast = SampleMessage(); break;
            }
        }

        // Only what the page lacks for real
        void SamplePage(int pg, int seg)
        {
            switch (pg)
            {
                case PageHome: SampleHome(); break;
                case PageMessages: SampleNotifs(); break;
                case PageClass: if (seg == 1) SampleClasses(); else SampleTasks(); break;
                case PageShelf: if (seg == 1) SampleClips(); else SampleShelf(); break;
                case PagePhone: SamplePhone(); break;
                case PageVoice: SampleVoice(); break;
                case PageAgents: SampleAgents(false); break;
            }
        }

        static Toast SampleToast(View v, object data)
        {
            return new Toast { View = v, Priority = 1, Hold = true, Data = data, ShownUtc = DateTime.UtcNow };
        }

        static Toast SampleInfo(char glyph, string title, string detail)
        {
            var t = SampleToast(View.Info, null);
            t.Glyph = glyph;
            t.Title = title;
            t.Detail = detail;
            return t;
        }

        static Roller Still(string text)
        {
            var r = new Roller();
            r.Snap(text);
            return r;
        }

        void SampleVolume()
        {
            var bar = new Spring(0.6f, 1, 1, 0.01f);
            Fake(0.6f, () => vol, v => vol = v);
            Sample(false, () => muted, v => muted = v);
            Sample(bar, () => volBar, v => volBar = v);
            Sample(Still("60"), () => volRoller, v => volRoller = v);
        }

        void SampleBattery()
        {
            if (hasBattery) return;
            Fake(true, () => hasBattery, v => hasBattery = v);
            Sample(80, () => battery, v => battery = v);
        }

        // 24:10 of 40:10, standing still
        void SampleTimer()
        {
            if (TimerOn) return;
            Fake(TimerKind.Countdown, () => timerKind, v => timerKind = v);
            Sample(false, () => timerPaused, v => timerPaused = v);
            Sample<string>(null, () => timerNote, v => timerNote = v);
            SampleNow(() => DateTime.UtcNow.AddSeconds(1449.6), () => timerEndUtc, v => timerEndUtc = v);
            SampleNow(() => DateTime.UtcNow.AddSeconds(1449.6 - 2410), () => timerStartUtc, v => timerStartUtc = v);
            Sample(Still("24:10"), () => timerRoller, v => timerRoller = v);
        }

        void SampleDownload()
        {
            if (ActiveDownload() != null) return;
            var d = new Download { Name = Lang.T("contoh.zip"), Percent = 60, Size = 48L << 20, Speed = 2.4 * 1024 * 1024 };
            Fake(new Dictionary<string, Download> { { "contoh", d } }, () => downloads, v => downloads = v);
        }

        void SampleClassNow()
        {
            if (ClassNow() != null) return;
            var now = DateTime.Now;
            var end = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute / 5 * 5, 0).AddMinutes(45);
            var c = new ClassSlot { Title = Lang.T("Kelas contoh"), Start = end.AddMinutes(-100), End = end };
            SampleOn("class.island", true);
            Fake(new List<ClassSlot> { c }, () => classes, v => classes = v);
            Sample(Still(Lang.F("sampai {0}", Fmt.Hm(end))), () => classRoller, v => classRoller = v);
        }

        // Same card the app shows before class
        void SampleClassSoon(Stage st)
        {
            var at = DateTime.Now.AddMinutes(15);
            st.View = View.Info;
            st.Toast = SampleInfo(Ink.IcoCalendar, Lang.T("Kelas contoh") + " · " + Fmt.Hm(at), "15" + Lang.T(" menit lagi"));
        }

        void SampleExam()
        {
            if (NextExam() != null) return;
            var day = DateTime.Today.AddDays(5).AddHours(9);
            Fake(new List<ClassSlot> { new ClassSlot { Title = Lang.T("UTS"), Exam = true, Start = day, End = day.AddHours(2) } }, () => classes, v => classes = v);
        }

        // Own date alone, no exam before it
        void SampleDate()
        {
            Sample<List<KuliaTask>>(null, () => tasks, v => tasks = v);
            Sample<List<ClassSlot>>(null, () => classes, v => classes = v);
            if (HasOwnDate()) return;
            Fake(new List<Tanggal> { new Tanggal { Name = Lang.T("Wisuda"), Date = HomeClock.Now.Date.AddDays(12) } }, () => tanggal, v => tanggal = v);
        }

        // Last minute, standing still
        void SampleSleep(Stage st)
        {
            st.Toast = SampleToast(View.Pray, new SleepCard());
            st.Toast.Flag = true;
            Sample("pause", () => sleepDo, v => sleepDo = v);
            SampleNow(() => DateTime.UtcNow.AddSeconds(59.9), () => timerEndUtc, v => timerEndUtc = v);
        }

        // Two files, no server behind the code
        void SampleSend()
        {
            var card = new KirimCard { Dark = Qr.Encode(Lang.T("Kode contoh dari tur Tepi")), States = new OutState[2], Bytes = 3827302 };
            card.Files.Add(new OutFile { Name = Lang.T("Foto contoh.png"), Size = 2516582 });
            card.Files.Add(new OutFile { Name = Lang.T("Laporan contoh.pdf"), Size = 1310720 });
            turOwned.Add(card);
            Fake(card, () => kirim, v => kirim = v);
        }

        void SampleCity()
        {
            if (PrayCity() == null) SamplePick("pray.city", "Jakarta", "");
        }

        void SampleHome()
        {
            Sample(new[] { HomeCard.Media, HomeCard.Timer, HomeCard.Messages }, () => homeCards, v => homeCards = v);
            if (!HomeHasMedia)
                Fake(new MediaInfo { Present = true, Title = Lang.T("Contoh lagu"), Artist = "Tepi", Key = "tepi-tur-contoh", DurationMs = 214000, PositionMs = 62000, PositionAtUtc = DateTime.UtcNow },
                       () => mediaInfo, v => mediaInfo = v);
            SampleTimer();
            SampleNotifs();
        }

        void SampleNotifs()
        {
            SampleOn("notif", true);
            Sample(UserNotificationListenerAccessStatus.Allowed, () => toastAccess, v => toastAccess = v);
            if (notifs.Count > 0) return;
            var now = DateTime.UtcNow;
            string app = Lang.T("Contoh");
            Fake(new List<NotifItem>
            {
                new NotifItem { Id = uint.MaxValue, AppName = app, Title = "Rani", Body = Lang.T("Besok kita mulai jam 9, ya"), Chat = true, Time = now.AddMinutes(-4) },
                new NotifItem { Id = uint.MaxValue - 1, AppName = app, Title = "Bayu", Body = Lang.T("Catatannya sudah kukirim"), Chat = true, Time = now.AddMinutes(-26) },
            }, () => notifs, v => notifs = v);
        }

        void SampleTasks()
        {
            if (tasks != null && tasks.Count > 0) return;
            var night = DateTime.Today.AddDays(1).AddHours(23).AddMinutes(59);
            Fake(new List<KuliaTask>
            {
                new KuliaTask { Id = "contoh1", Title = Lang.T("Tugas contoh"), Course = Lang.T("Kelas contoh"), DeadlineUtc = night.ToUniversalTime() },
                new KuliaTask { Id = "contoh2", Title = Lang.T("Laporan contoh"), Course = Lang.T("Kelas contoh"), DeadlineUtc = night.AddDays(4).ToUniversalTime() },
            }, () => tasks, v => tasks = v);
            Sample<string>(null, () => taskNote, v => taskNote = v);
        }

        void SampleClasses()
        {
            if (classes != null && classes.Count > 0) return;
            var day = DateTime.Today.AddDays(1);
            Fake(new List<ClassSlot>
            {
                new ClassSlot { Title = Lang.T("Kelas contoh"), Url = "https://contoh.invalid", Online = true, Start = day.AddHours(9), End = day.AddHours(10).AddMinutes(40) },
                new ClassSlot { Title = Lang.T("Praktikum contoh"), Room = Lang.T("Ruang 2"), Start = day.AddHours(13), End = day.AddHours(14).AddMinutes(40) },
            }, () => classes, v => classes = v);
            Sample<string>(null, () => eventNote, v => eventNote = v);
        }

        // Such a folder exists nowhere
        static string SamplePath(string name)
        {
            return @"C:\" + Lang.T("Contoh") + @"\" + name;
        }

        ShelfItem SampleFile(long id, string name, bool picture)
        {
            var item = new ShelfItem { Id = id, Name = name, Path = SamplePath(name), AddedUtc = DateTime.UtcNow, ThumbUtc = DateTime.UtcNow.AddMinutes(-1) };
            if (picture) turOwned.Add(item.Thumb = SamplePicture(160, 120));
            return item;
        }

        void SampleShelf()
        {
            SampleOn("shelf", true);
            if (shelf.Count > 0) return;
            Fake(new List<ShelfItem> { SampleFile(-1, Lang.T("Foto contoh.png"), true), SampleFile(-2, Lang.T("Laporan contoh.pdf"), false) }, () => shelf, v => shelf = v);
        }

        void SampleClips()
        {
            SampleOn("clipboard", false);
            Sample("", () => clipQuery, v => clipQuery = v);
            if (clips.Count > 0) return;
            var now = DateTime.UtcNow;
            Fake(new List<ClipItem>
            {
                new ClipItem { Id = -1, Kind = ClipKind.Text, Text = Lang.T("Alamat contoh, Jalan Mawar 10"), Pinned = true, Utc = now.AddMinutes(-50) },
                new ClipItem { Id = -2, Kind = ClipKind.Text, Text = Lang.T("Besok kita mulai jam 9, ya"), Utc = now.AddMinutes(-3) },
                new ClipItem { Id = -3, Kind = ClipKind.Files, Files = new[] { SamplePath(Lang.T("Laporan contoh.pdf")) }, Utc = now.AddMinutes(-12) },
            }, () => clips, v => clips = v);
        }

        void SamplePhone()
        {
            if (PhonePaired) return;
            Fake(true, () => turPhone, v => turPhone = v);
            Sample(80, () => phoneBattery, v => phoneBattery = v);
            Sample(false, () => phoneCharging, v => phoneCharging = v);
            Sample("", () => otpCode, v => otpCode = v);
            Sample(new List<Transfer>
            {
                new Transfer { Name = Lang.T("Foto contoh.png"), Incoming = true, Done = true },
                new Transfer { Name = Lang.T("Laporan contoh.pdf"), Got = 3L << 20, Size = 5L << 20 },
            }, () => transfers, v => transfers = v);
        }

        void SampleVoice()
        {
            if (VoiceItems().Count > 0) return;
            var now = DateTime.UtcNow;
            Fake(new List<VoiceEntry>
            {
                new VoiceEntry { Kind = "dikte", Text = Lang.T("Besok kita mulai jam 9, ya"), Detail = Lang.T("Aplikasi contoh"), Utc = now.AddMinutes(-2) },
                new VoiceEntry { Kind = "suruh", Text = Lang.T("timer 10 menit"), Detail = Lang.F("Timer {0}", Lang.F("{0} menit", 10)), Utc = now.AddMinutes(-9) },
                new VoiceEntry { Kind = "rapat", Text = Lang.T("Rapat contoh"), Detail = Lang.T("Transkrip rapat"), Utc = now.AddMinutes(-64) },
            }, () => turVoice, v => turVoice = v);
        }

        AgentSession SampleSession(string id, string project, AgentState state)
        {
            var s = new AgentSession { Id = id, Project = project, Profile = Lang.T("contoh"), State = state };
            return s;
        }

        // Two sessions, or one with its plan
        void SampleAgents(bool plan)
        {
            Sample<AgentHub>(null, () => hub, v => hub = v);
            if (plan) Sample(true, () => turSend, v => turSend = v);
            AgentSession real = null;
            foreach (var s in sessions.Values) if (!plan || (s.Plan != null && s.Plan.Count > 0)) real = s;
            if (real != null) return;
            var busy = SampleSession("contoh1", Lang.T("Proyek contoh"), AgentState.Working);
            busy.Tool = "Edit";
            busy.Activity = "index.html";
            for (int i = 0; i < 3; i++) busy.Files.Add("contoh" + i);
            busy.Commands = 5;
            var map = new Dictionary<string, AgentSession> { { busy.Id, busy } };
            if (plan)
            {
                string[] steps = { Lang.T("Baca berkas"), Lang.T("Susun halaman"), Lang.T("Tulis isi"), Lang.T("Atur warna"), Lang.T("Uji di HP"), Lang.T("Perbaiki galat"), Lang.T("Tulis ringkasan") };
                busy.Plan = new List<PlanStep>();
                for (int i = 0; i < steps.Length; i++) busy.Plan.Add(new PlanStep { Text = steps[i], Status = i < 3 ? 2 : i == 3 ? 1 : 0 });
                Sample(busy.Id, () => planOpen, v => planOpen = v);
                var open = new Spring(1, 1, 1, 0.01f);
                Sample(open, () => planOpenK, v => planOpenK = v);
            }
            else
            {
                var done = SampleSession("contoh2", Lang.T("Laporan contoh"), AgentState.Done);
                done.LastMessage = Lang.T("Semua tes lulus");
                done.Files.Add("contoh");
                done.Commands = 2;
                map[done.Id] = done;
                turFresh = delegate { done.LastUtc = DateTime.UtcNow.AddMinutes(-3.2); done.StartedUtc = DateTime.UtcNow.AddMinutes(-22.5); };
            }
            turFresh += delegate { busy.LastUtc = DateTime.UtcNow; busy.StartedUtc = DateTime.UtcNow.AddMinutes(-14.5); busy.TurnStartedUtc = DateTime.UtcNow.AddSeconds(-134.5); };
            Fake(map, () => sessions, v => sessions = v);
            Sample(new List<QuotaInfo>(), () => quotas, v => quotas = v);
        }

        void SampleQuota()
        {
            if (quotas.Exists(QuotaShown)) return;
            SampleAgents(false);
            var q = new QuotaInfo { Profile = Lang.T("contoh"), AtUtc = DateTime.UtcNow };
            var today = DateTime.UtcNow;
            q.W[0] = new QuotaWindow { Has = true, Pct = 42, ResetUtc = today.AddHours(2) };
            q.W[1] = new QuotaWindow { Has = true, Pct = 18, ResetUtc = today.AddDays(3) };
            Fake(new List<QuotaInfo> { q }, () => quotas, v => quotas = v);
        }

        void SampleApproval()
        {
            var a = new Approval { Agent = Lang.T("Agen contoh"), Project = Lang.T("Proyek contoh"), Tool = "Edit", Detail = Lang.T("catatan.txt"), Note = Lang.T("catatan.txt"), ShownUtc = DateTime.UtcNow.AddMinutes(-1) };
            a.Diff = new List<DiffLine>
            {
                new DiffLine { Kind = 0, Text = Lang.T("Jadwal minggu ini") },
                new DiffLine { Kind = 2, Text = Lang.T("Rapat contoh jam 8") },
                new DiffLine { Kind = 1, Text = Lang.T("Rapat contoh jam 9") },
            };
            turOwned.Add(a.Answered);
            Fake(new List<Approval> { a }, () => approvals, v => approvals = v);
        }

        void SampleDone(Stage st)
        {
            var s = SampleSession("contoh1", Lang.T("Proyek contoh"), AgentState.Done);
            s.LastMessage = Lang.T("Halaman depan selesai");
            for (int i = 0; i < 3; i++) s.TurnFiles.Add("contoh" + i);
            s.TurnCommands = 5;
            s.TurnFailed = 1;
            s.LastUtc = DateTime.UtcNow;
            s.TurnStartedUtc = s.LastUtc.AddMinutes(-4);
            st.Toast = SampleToast(View.Done, s);
        }

        void SampleShot(Stage st)
        {
            var s = new Shot { Thumb = SamplePicture(256, 160), W = 1920, H = 1080, Utc = DateTime.UtcNow, Found = SamplePath(Lang.T("Foto contoh.png")) };
            turOwned.Add(s.Thumb);
            Sample(s, () => shot, v => shot = v);
            st.Toast = SampleToast(View.Shot, s);
        }

        void SampleConvert(string ext, int count)
        {
            var items = new List<ShelfItem>();
            var paths = new List<string>();
            string name = Lang.T("Foto contoh.png");
            for (int i = 0; i < count; i++)
            {
                items.Add(SampleFile(-10 - i, System.IO.Path.GetFileNameWithoutExtension(name) + (i > 0 ? " " + (i + 1) : "") + "." + ext, i < 2));
                paths.Add(items[i].Path);
            }
            var targets = Converter.Targets(paths);
            string kind = Converter.KindName(paths);
            foreach (var t in targets) t.Ok = true;
            Fake(items, () => convItems, v => convItems = v);
            Sample(targets, () => convTargets, v => convTargets = v);
            Sample<ConvJob>(null, () => convJob, v => convJob = v);
            Sample(kind, () => convKind, v => convKind = v);
            Sample("", () => convMissing, v => convMissing = v);
            Sample(count * 2516582L, () => convBytes, v => convBytes = v);
            Sample(false, () => convAsk, v => convAsk = v);
        }

        // Upload limits, 1 MB picked
        void SampleLimit()
        {
            SampleSet("convert.limit", "1000000");
            Sample(true, () => convAsk, v => convAsk = v);
        }

        // Small landscape in place of a photo
        static Bitmap SamplePicture(int w, int h)
        {
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (var c = Graphics.FromImage(bmp)) PaintPhoto(c, new RectangleF(0, 0, w, h));
            return bmp;
        }

        static void PaintPhoto(Graphics c, RectangleF r)
        {
            var keep = c.Save();
            c.SmoothingMode = SmoothingMode.AntiAlias;
            c.SetClip(r, CombineMode.Intersect);
            using (var sky = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), Color.FromArgb(112, 158, 204), Color.FromArgb(242, 206, 164), 90f)) c.FillRectangle(sky, r);
            float d = r.Height * 0.24f;
            using (var sun = new SolidBrush(Color.FromArgb(255, 245, 220))) c.FillEllipse(sun, r.X + r.Width * 0.64f, r.Y + r.Height * 0.2f, d, d);
            PaintHill(c, r, Color.FromArgb(104, 132, 152), 0.62f, 0.3f, 0.34f);
            PaintHill(c, r, Color.FromArgb(70, 102, 112), 0.72f, 0.78f, 0.4f);
            PaintHill(c, r, Color.FromArgb(44, 74, 78), 0.88f, 0.36f, 0.72f);
            c.Restore(keep);
        }

        static void PaintHill(Graphics c, RectangleF r, Color ink, float foot, float peakX, float spread)
        {
            float y = r.Y + r.Height * foot, top = y - r.Height * 0.34f, x = r.X + r.Width * peakX, half = r.Width * spread;
            using (var path = new GraphicsPath())
            {
                path.AddBezier(x - half * 1.6f, r.Bottom + 1, x - half * 0.6f, y, x - half * 0.35f, top, x, top);
                path.AddBezier(x, top, x + half * 0.35f, top, x + half * 0.6f, y, x + half * 1.6f, r.Bottom + 1);
                path.CloseFigure();
                using (var b = new SolidBrush(ink)) c.FillPath(b, path);
            }
        }
    }
}
