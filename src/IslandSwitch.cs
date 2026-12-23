using System;
using System.Collections.Generic;
using System.Drawing;

namespace Tepi
{
    // Island switch: Dock-only mode
    partial class Island
    {
        // Off only if Dock can stand in
        bool islandOff;
        Graphics measureG;
        Bitmap measureBmp;

        // Dry Dock replaces island only in tests
        void ReadIslandOn() { islandOff = !settings.GetBool("island.on", true) && DockBarOn && (!DockWindow.Dry || Settings.TestMode); }

        void SetIslandOn(bool on)
        {
            settings.Set("island.on", on);
            // Dock only needs the Dock
            if (!on && !DockBarOn) settings.Set("dockbar.on", true);
            settings.Save();
            ApplyDock();
        }

        // From ApplyDock: Dock state decides too
        void ApplyIslandOn()
        {
            bool was = islandOff;
            // Dock gone: island returns permanently
            if (!DockBarOn && !settings.GetBool("island.on", true)) { settings.Set("island.on", true); settings.Save(); }
            ReadIslandOn();
            if (was == islandOff) return;
            if (islandOff)
            {
                expanded = false;
                // Off replaces hidden, or the Dock hides too
                if (hiddenByUser)
                {
                    hiddenByUser = false;
                    if (dockWin != null) dockWin.FollowHidden();
                }
                // Shown and held toasts move over
                var moving = new List<Toast>();
                if (toast != null && !OffShows(toast.View) && (stage == null || toast != stage.Toast)) moving.Add(toast);
                moving.AddRange(heldToasts);
                toast = null;
                heldToasts.Clear();
                foreach (var t in moving) if (!Fleeting(t.View) || t.View == View.Privacy) SendToDock(t, false);
                toastTimer.Stop();
                hoverTimer.Stop();
                leaveTimer.Stop();
                pointerOver = false;
                hoverKey = null;
                if (keyboardMode) ExitKeyboard();
                DropPane();
            }
            else
            {
                if (g == null) CreateCanvas();
                SyncLyrics();
            }
            SyncLocks();
            // Rak tile and widget clicks follow
            if (dockWin != null) dockWin.Changed();
            ApplyGlass();
        }

        // Views that still need the pill
        bool OffShows(View v)
        {
            switch (v)
            {
                case View.Approve:
                case View.Dictate:
                case View.Prompter:
                case View.Mirror:
                case View.Terima:
                case View.Kirim:
                case View.Convert:
                // Recording stays visible and stoppable
                case View.Record:
                    return true;
                case View.Activity:
                    return ActAsking;
            }
            return false;
        }

        // Island off: hidden unless tool needs it
        bool RestOff()
        {
            View want = DesiredView();
            if (OffShows(want))
            {
                if (g == null) CreateCanvas();
                return false;
            }
            if (want != current) { previous = current; current = want; viewSinceUtc = DateTime.UtcNow; }
            expanded = false;
            opacity.Target = 0;
            spectrum.SetActive(false);
            SyncBeat();
            MiniSync();
            if (onScreen && g != null && !animating)
            {
                lastT = clock.Elapsed.TotalSeconds;
                ambientTimer.Stop();
                animating = true;
            }
            return true;
        }

        // Off and hidden: drop the pixels
        void RestCanvas()
        {
            if (g == null) return;
            g.Dispose();
            canvas.Dispose();
            surface.Dispose();
            g = null;
            canvas = null;
            surface = null;
            dibBits = IntPtr.Zero;
            liveReady = false;
            slotCount = 0;
            canvasTall = false;
            // Widths still measurable
            if (measureG == null)
            {
                measureBmp = new Bitmap(1, 1);
                measureG = Graphics.FromImage(measureBmp);
            }
            p.G = measureG;
            FreeSnapshot();
            foreach (var b in shadows.Values) b.Dispose();
            shadows.Clear();
            shadowCache = null;
            if (wholeShadow != null) { wholeShadow.Dispose(); wholeShadow = null; wholeKey = null; }
            TrimSoon();
        }

        // Island off: toast becomes a Dock card
        Toast ToDock(View v, double seconds, int priority, bool interactive)
        {
            if (Fleeting(v) && v != View.Privacy) return null;
            var t = new Toast { View = v, Priority = priority, Interactive = interactive, Seconds = seconds, ShownUtc = DateTime.UtcNow };
            // Callers fill the toast after this
            Post(delegate { SendToDock(t, true); });
            return t;
        }

        void SendToDock(Toast t, bool speak)
        {
            var d = dockWin;
            if (d == null || !islandOff) return;
            DockNote n;
            try { n = NoteFor(t); }
            catch (Exception ex) { Log.Write("dock note: " + ex.Message); return; }
            if (n == null || n.Title.Length == 0) return;
            if (speak) Announce(n.Detail.Length > 0 ? n.Title + ". " + n.Detail : n.Title);
            d.Notice(n);
        }

        const char IcoChatNote = '\uE8BD', IcoBattery = '\uE850', IcoShotNote = '\uE722', IcoCross = '\uE711';

        // Text helpers read the island's toast
        DockNote NoteFor(Toast t)
        {
            var was = toast;
            toast = t;
            try
            {
                double span = Math.Max(2, t.Seconds);
                var n = new DockNote { Priority = t.Priority, Span = span, Hold = t.Hold, Due = DateTime.UtcNow.AddSeconds(span) };
                switch (t.View)
                {
                    case View.Info:
                        n.Glyph = t.Glyph != '\0' ? t.Glyph : t.Kind == 1 ? IcoCheck : t.Kind >= 2 ? IcoAlert : Ink.IcoBell;
                        n.Kind = t.Kind;
                        n.Title = t.Title;
                        n.Detail = t.Detail;
                        n.Click = t.Data as Action;
                        break;
                    case View.Notif:
                        var item = t.Data as NotifItem;
                        if (item == null) return null;
                        n.Glyph = IcoChatNote;
                        n.Title = NotifTitle(item);
                        n.Detail = (IsCall(item) ? Lang.T("Panggilan") + " · " : "") + item.AppName + " · " + NotifBody(item);
                        n.Click = delegate { OpenSender(item); };
                        break;
                    case View.Done:
                        var s = t.Data as AgentSession;
                        if (s == null) return null;
                        n.Glyph = s.Failed ? IcoCross : IcoCheck;
                        n.Kind = s.Failed ? 3 : 1;
                        n.Title = (s.Failed ? Lang.T("Berhenti, ada galat · ") : Lang.T("Selesai · ")) + s.Project;
                        string recap = TurnRecap(s);
                        string body = s.LastMessage.Length > 0 ? s.LastMessage : Lang.T("Menunggu balasanmu");
                        n.Detail = recap.Length > 0 ? recap + " · " + body : body;
                        break;
                    case View.Deadline:
                        var task = t.Data as KuliaTask;
                        if (task == null) return null;
                        n.Glyph = Ink.IcoCalendar;
                        n.Kind = 2;
                        n.Title = Math.Max(1, (int)Math.Ceiling((task.DeadlineUtc - DateTime.UtcNow).TotalMinutes)) + Lang.T(" menit lagi · ") + (task.Kind == "ujian" ? Lang.T("ujian") : Lang.T("tenggat"));
                        n.Detail = task.Title + (task.Course.Length > 0 ? " · " + task.Course : "");
                        n.Click = delegate { OpenUrl(task.Url); };
                        break;
                    case View.Remind:
                        if (!(t.Data is RemindKind)) return null;
                        var k = (RemindKind)t.Data;
                        n.Glyph = RemindGlyph(k);
                        n.Title = RemindTitle(k);
                        n.Detail = RemindDetail(k);
                        n.Gone = StopRemind;
                        if (k != RemindKind.Eyes)
                        {
                            n.Labels = new[] { Lang.T("Nanti"), Lang.T("Sudah") };
                            n.Acts = new Action[] { delegate { Snooze(15, k); }, delegate { if (k == RemindKind.Drink) Drank(); } };
                        }
                        break;
                    case View.Pray:
                        if (!(t.Data is int || t.Data is IbadahItem || t.Data is SleepCard)) return null;
                        n.Glyph = PrayGlyph();

                        n.Title = PrayTitle();
                        n.Detail = PrayTail();
                        n.Gone = StopRemind;
                        n.Labels = new[] { Lang.T("Selesai") };
                        n.Acts = new Action[] { delegate { } };
                        if (t.Data is SleepCard)
                        {
                            n.Labels = new[] { Lang.T("Batal") };
                            n.Acts = new Action[] { SleepCancel };
                        }
                        break;
                    case View.Power:

                        string kind = t.Data as string ?? "";
                        n.Glyph = kind == "low" ? IcoAlert : kind == "unplug" ? IcoBattery : Ink.IcoPlug;
                        n.Kind = kind == "low" ? 2 : 0;
                        n.Title = PowerTitle();
                        n.Detail = Ink.Percent(battery);
                        break;
                    case View.Privacy:
                        n.Glyph = t.Flag ? Ink.IcoCam : Ink.IcoMic;
                        n.Title = t.Title;
                        n.Detail = (t.Flag ? Lang.T(" memakai kamera") : Lang.T(" memakai mikrofon")).Trim();
                        break;
                    case View.Drive:
                        var dc = t.Data as DriveCard;
                        if (dc == null) return null;
                        n.Glyph = IcoDrive;
                        n.Title = DriveTitle(dc);
                        n.Detail = DriveDetail(dc);
                        if (!dc.Ejected) n.Click = delegate { OpenDrive(dc); };
                        break;
                    case View.Otp:
                        if (!OtpFresh) return null;
                        n.Glyph = IcoKey;
                        n.Title = Masked(otpCode);
                        n.Detail = Lang.F("Kode dari {0}", otpApp);
                        n.Labels = new[] { Lang.T("Salin") };
                        n.Acts = new Action[] { CopyOtp };
                        break;
                    case View.Shot:
                        var sh = t.Data as Shot;
                        if (sh == null) return null;
                        n.Glyph = IcoShotNote;
                        n.Title = sh.Found != null ? Lang.T("Screenshot") : Lang.T("Gambar disalin");
                        n.Detail = sh.W + " × " + sh.H;
                        break;
                    default:
                        n.Glyph = Ink.IcoBell;
                        n.Title = Describe(t.View);
                        break;
                }
                if (n.Title == null) n.Title = "";
                if (n.Detail == null) n.Detail = "";
                return n;
            }
            finally { toast = was; }
        }
    }

    // One toast shown as a Dock card
    sealed class DockNote
    {
        public char Glyph;
        // Kind 0-3: plain, done, alert, failed
        public int Kind, Priority;
        public string Title = "", Detail = "";
        public DateTime Due;
        public double Span;
        public Action Click, Gone;
        public string[] Labels;
        public Action[] Acts;
        // Hold: others wait, like island toasts
        public bool Handled, Hold, Held;

        public bool Expired { get { return DateTime.UtcNow >= Due.AddMilliseconds(-300); } }
        public bool Asks { get { return Labels != null && Labels.Length > 0; } }
        public bool Keeps { get { return Asks || Hold; } }
    }
}
