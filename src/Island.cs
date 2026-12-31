using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using WinTimer = System.Windows.Forms.Timer;

namespace Tepi
{
    enum View { Idle, Media, Lyric, Track, Agent, Approve, Done, Notif, Volume, Power, Network, Privacy, Info, Task, Deadline, Timer, Prompter, Class, Download, Brightness, AudioDevice, ShelfDrop, Pray, Remind, Locks, Shot, Mic, Drive, Run, Meet, Mirror, Convert, Otp, Dictate, Record, Mini, Panel, Activity, Terima, Kirim }

    class Toast
    {
        public View View;
        public int Priority;
        public bool Interactive;
        public DateTime ShownUtc;
        public string Title = "", Detail = "";
        public char Glyph;
        // Meaning: 0 plain, 1 done, 2 heads-up, 3 failed
        public int Kind;
        public bool Emblem;
        public object Data;
        public bool Flag;
        // Reminder holds the island until closed
        public bool Hold;
        public double Seconds;
        // Tab its history lives in; -1 picks by view
        public int Page = -1;
    }

    class Hit
    {
        public RectangleF Rect;
        public string Id;
        public Action Act;
        // Sliders: pointer x as 0..1
        public Action<float> Drag;
        // Right-click menu for this item
        public Action Menu;
        // Drag released
        public Action DragEnd;

        public Hit Fill(RectangleF rect, string id, Action act, Action<float> drag, Action menu, Action dragEnd)
        {
            Rect = rect;
            Id = id;
            Act = act;
            Drag = drag;
            Menu = menu;
            DragEnd = dragEnd;
            return this;
        }
    }

    partial class Island : Form, IAlwaysUsable
    {
        const float Gap = 9f, Pad = 34f, MaxH = 380f, BubbleR = 17f, BubbleGap = 10f, BaseHalf = 330f;
        // Wide teleprompter widens the canvas
        float prompterHalf = BaseHalf, canvasHalf = BaseHalf;
        float WantHalf { get { return PrompterOn ? Math.Max(BaseHalf, prompterHalf) : BaseHalf; } }
        // Shell's appbar callbacks arrive as this
        const int AppBarMsg = Native.WM_APP + 0x4A;
        // GUID_ACDC_POWER_SOURCE, GUID_BATTERY_PERCENTAGE_REMAINING
        static readonly Guid AcDcGuid = new Guid("5D3E9A59-E9D5-4B00-A6BD-FF34FF516548");
        static readonly Guid PercentGuid = new Guid("A7AD8041-B45A-4CAE-87A3-EECBB468A9E1");

        readonly Settings settings = new Settings();
        readonly Painter p = new Painter();
        readonly Stopwatch clock = Stopwatch.StartNew();

        // Springs: shell size, radius, extras
        readonly Spring sw = new Spring(120, 300, 26, 0.04f), sh = new Spring(34, 240, 23, 0.04f), sr = new Spring(17, 300, 26, 0.04f);
        readonly Spring bubble = new Spring(0, 170, 15, 0.002f), opacity = new Spring(0, 140, 24, 0.002f);
        readonly Spring topGap = new Spring(Gap, 380, 24, 0.02f);
        float flipLinear, flip;
        View current = View.Idle, previous = View.Idle;
        DateTime viewSinceUtc = DateTime.UtcNow;
        double lastT;
        bool animating;
        int quickFlushes;

        // Window and canvas
        float scale = 1f;
        Rectangle monitorPx;
        // Frame pixels, shared by GDI+ and UpdateLayeredWindow
        DibCanvas surface;
        Bitmap canvas;
        Graphics g;
        int canvasW, canvasH;
        // Compact canvas until a tall view
        bool canvasTall;
        const float CompactH = 100;
        bool onScreen = true, fullscreen;
        IntPtr winHook, powerSrc, powerPct;
        Native.WinEventProc winProc;
        RectangleF shell, bubbleRect;
        float originX, originY;
        bool hitsOn;

        // Interaction
        readonly List<Hit> hits = new List<Hit>();
        bool expanded, pointerOver;
        int page;
        PointF mouse = new PointF(-100, -100);
        string hoverKey, pressKey;
        // Lands just after each second turns, with the Dock's
        readonly SlackTimer clockTimer = new SlackTimer { Interval = 1000, Slack = 30 };
        readonly WinTimer toastTimer = new WinTimer();
        readonly WinTimer hoverTimer = new WinTimer { Interval = 330 }, leaveTimer = new WinTimer { Interval = 420 }, fsTimer = new WinTimer { Interval = 350 };
        Toast toast;
        NotifyIcon tray;
        ContextMenuStrip menu;
        Icon trayIcon;
        readonly Roller clockRoller = new Roller();

        public Island()
        {
            Text = "Tepi";
            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            // Parked off-screen; frames place it
            SetBounds(-32000, -32000, 1, 1);

            Ink.Init();
            TextLook.Read(settings);
            Anim.Read(settings);
            Retune();
            AppTint.Mode = settings.Get("notif.tint", "penuh");
            Fmt.H24 = settings.GetBool("clock.24", true);
            Ink.Apply(ThemeLight());
            Ink.SetAccent(settings.Get("accent", ""));
            clockTimer.Tick += delegate { ClockTick(); };
            toastTimer.Tick += delegate
            {
                toastTimer.Stop();
                // Buttons under the pointer stay; gone soon after it leaves
                if (toast != null && toast.Interactive && pointerOver) { ArmToast(1500); return; }
                DismissToast();
            };
            hoverTimer.Tick += delegate { hoverTimer.Stop(); HoverOpen(); };
            leaveTimer.Tick += delegate { leaveTimer.Stop(); LeaveClose(); };
            fsTimer.Tick += delegate { fsTimer.Stop(); CheckFullscreen(); CheckMiniAuto(); };
            ambientTimer.Tick += delegate { AmbientTick(); };
            spriteTimer.Tick += delegate { SpriteTick(); };
            trimTimer.Tick += delegate { trimTimer.Stop(); TrimAtRest(); };
            dockLeave.Tick += delegate { DockLeaveTick(); };
            Application.Idle += OnIdle;
        }

        // Rested pointer opens the panel
        void HoverOpen()
        {
            if (!pointerOver || expanded || !CanExpand()) return;
            // Stop buttons and clickable cards stay reachable
            if (StopHit(HitAt(mouse)) || ToastActs) { Rearm(hoverTimer); return; }
            Expand(ToastPage(true));
        }

        static bool StopHit(string id) { return id == "recStop" || id == "recDot" || id == "recSide" || id == "rapatStop" || id == "shotDelayStop" || id == "dictStop"; }

        bool ToastActs { get { return toast != null && (toast.Data is Action || toast.View == View.Deadline); } }

        void LeaveClose()
        {
            if (StageOn) return;
            if (pointerOver || !expanded) return;
            // Its own menu is still open
            if (MenuGuard.Showing) { Rearm(leaveTimer); return; }
            expanded = false;
            MiniLeft();
            Kick();
        }

        // Per-pixel alpha popup that never takes focus
        const int IslandExStyle = Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST;

        protected override CreateParams CreateParams
        {
            get
            {
                var create = base.CreateParams;
                create.ExStyle |= IslandExStyle;
                create.Style = Native.WS_POPUP;
                return create;
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e) { }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateMonitor();
            AppBar(true);
            winProc = (hook, evt, hwnd, idObject, idChild, thread, time) =>
            {
                // Cursor and caret moves: only whole windows count
                if (Prof.Counting) Prof.Count("island: WinEvent 0x" + evt.ToString("X"));
                if (evt == 0x0B && (idObject != 0 || idChild != 0 || hwnd == IntPtr.Zero)) return;
                if (evt == 3) FrontSeen(hwnd);
                fsTimer.Stop(); fsTimer.Start(); NudgeDock();
            };
            winHook = Native.SetWinEventHook(3, 3, IntPtr.Zero, winProc, 0, 0, 0);
            // Window changed: Dock and fullscreen recheck
            moveHook = Native.SetWinEventHook(0x0B, 0x0B, IntPtr.Zero, winProc, 0, 0, 0);
            minHook = Native.SetWinEventHook(0x16, 0x17, IntPtr.Zero, winProc, 0, 0, 0);
            powerSrc = PowerNotice(AcDcGuid);
            powerPct = PowerNotice(PercentGuid);
            powerDisplay = PowerNotice(DisplayGuid);
            FollowPower();
            SystemEvents.DisplaySettingsChanged += OnDisplaySettings;
            SystemEvents.SessionSwitch += OnSessionSwitch;
            CaptureGuard.Restarted += OnDwmBack;
            GlassHost.Failed += OnGlassFailed;
        }

        System.Windows.Forms.Timer astray;

        // An opening popup shows within 60 ms
        void FrontSeen(IntPtr hwnd)
        {
            FocusHome.Note(hwnd);
            if (!FocusHome.Astray(hwnd)) return;
            if (astray == null)
            {
                astray = new System.Windows.Forms.Timer { Interval = 60 };
                astray.Tick += delegate { astray.Stop(); if (FocusHome.Reclaim()) Log.Write("focus: taken back from the hidden tray popup"); };
            }
            astray.Start();
        }

        // ABM_NEW / ABM_REMOVE: fullscreen news from the shell
        void AppBar(bool join)
        {
            var bar = new Native.APPBARDATA { cbSize = Marshal.SizeOf(typeof(Native.APPBARDATA)), hWnd = Handle };
            if (join) bar.uCallbackMessage = AppBarMsg;
            Native.SHAppBarMessage(join ? 0 : 1, ref bar);
        }

        IntPtr PowerNotice(Guid setting) { return Native.RegisterPowerSettingNotification(Handle, ref setting, 0); }

        IntPtr moveHook, minHook, powerDisplay;
        static readonly Guid DisplayGuid = new Guid("6FE69556-704A-47A0-8F24-C28D936FDA47");
        bool locked, screenOff;

        // Locked or screen off: everything rests
        void SetDormant(bool isLocked, bool isOff)
        {
            locked = isLocked;
            screenOff = isOff;
            bool now = locked || screenOff;
            if (now == dormant) return;
            dormant = now;
            EcoDormant();
            Kick();
        }

        void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionLock) Post(delegate { SetDormant(true, screenOff); });
            else if (e.Reason == SessionSwitchReason.SessionUnlock) Post(delegate { CaptureGuard.Relatch(); SetDormant(false, screenOff); });
            // Remote Desktop came or went
            else if (e.Reason != SessionSwitchReason.SessionLogon && e.Reason != SessionSwitchReason.SessionLogoff) Post(RecheckGlass);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Lang.Use(settings.Get("lang", "id"));
            ReadIslandOn();
            LoadPack();
            LoadLayout();
            BuildTray();
            ApplyClips();
            CleanRapat();
            ApplyDownloads();
            StartHotkeys();
            MiniInit();
            StartGlass();
            StartSurfaces();
            ApplyNotifLists();
            StartFeeds();
            StartLocks();
            StartMic();
            StartControls();
            StartDictate();
            StartHear();
            LoadOneShots();
            ApplyReserve();
            ApplyDock();
            using (var me = System.Diagnostics.Process.GetCurrentProcess()) Log.Write("start: dock ready after " + (int)(DateTime.Now - me.StartTime).TotalMilliseconds + " ms");
            ApplyCorners();
            ApplyHotCorners();
            // Left hidden by a crash: the taskbar comes back
            if (dockWin == null) Taskbar.Restore(settings);
            // New installs: tour, not notes
            if (settings.Fresh) { settings.Set("whatsnew.seen", AppVersion); settings.Save(); }
            TourOnFirstRun();
            // Test copies: TEPI_OPEN opens a page
            string openAt = Settings.TestMode ? Environment.GetEnvironmentVariable("TEPI_OPEN") : null;
            if (!string.IsNullOrEmpty(openAt)) BeginInvoke(new Action(delegate { OpenPrefs(openAt); }));
            InitShelfDrop();
            LoadShelf();
            EnsureDisc(64);
            var warm = new WinTimer { Interval = 2500 };
            warm.Tick += delegate { warm.Stop(); warm.Dispose(); LateStart(); WarmUp(); WarmTabs(); TrimSoon(); };
            warm.Start();
            ReadPower();
            CheckFullscreen();
            clockRoller.Set(Fmt.Clock(DateTime.Now));
            int hour = DateTime.Now.Hour;
            if (!islandOff) ShowInfo('\0', Greeting(hour < 11 ? Lang.T("Pagi") : hour < 15 ? Lang.T("Siang") : hour < 18 ? Lang.T("Sore") : Lang.T("Malam")), Fmt.Hm(DateTime.Now), true);
            if (toast != null) toast.Emblem = emblem != null;
            if (toast != null && toast.Emblem) { PlayEmblem(animSeconds); Ripple(); }
            PlayGreetingVoice();
            opacity.Target = 1;
            clockTimer.Start();
            Kick();
            PilotStart();
        }

        // Housekeeping after the Dock shows
        void LateStart()
        {
            CleanUpdate();
            CleanShots(false);
            ShellApp.EnsureStartEntry();
            try { AutoStart.Follow(); } catch (Exception ex) { Log.Write("autostart: " + ex.Message); }
        }

        // Test builds attach a pilot here
        partial void PilotStart();
        partial void PilotFrame();

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (prefs != null && !prefs.IsDisposed) prefs.JelasQuit();
            // Quitting is not undoing
            CommitPending();
            TourQuit();
            Application.Idle -= OnIdle;
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettings;
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            CaptureGuard.Restarted -= OnDwmBack;
            GlassHost.Failed -= OnGlassFailed;
            DropPane();
            AppBar(false);
            foreach (var hook in new[] { winHook, moveHook, minHook })
                if (hook != IntPtr.Zero) Native.UnhookWinEvent(hook);
            foreach (var reg in new[] { powerSrc, powerPct, powerDisplay, powerSaverRg })
                if (reg != IntPtr.Zero) Native.UnregisterPowerSettingNotification(reg);
            ReleaseApprovals();
            // Bar first: its strip of screen goes back before the dock's
            if (topBar != null) { topBar.Shutdown(); topBar = null; }
            if (dockWin != null) { dockWin.Shutdown(); dockWin = null; }
            CleanShots(true);
            EndCapture();
            CloseMirror();
            CloseTerima();
            CloseKirim();
            foreach (var s in hotSensors) s.Close();
            CloseConvert();
            StopDictate();
            hearTick.Stop();
            StopHear();
            if (RapatOn) AbortRapat();
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
            if (astray != null) astray.Dispose();
            base.OnFormClosed(e);
            DiskQueue.Flush();
        }

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case 0x16:
                    // Session ending: nothing may wait
                    bool ending = m.WParam != IntPtr.Zero;
                    base.WndProc(ref m);
                    if (ending) DiskQueue.Close(); else DiskQueue.Reopen();
                    return;
                case Native.WM_MOUSEACTIVATE:
                    m.Result = (IntPtr)Native.MA_NOACTIVATE;
                    return;
                case Native.WM_POWERBROADCAST:
                    // Display: 0 off, 1 on, 2 dimmed
                    if (m.WParam.ToInt64() == 0x8013 && m.LParam != IntPtr.Zero)
                    {
                        var setting = (Guid)Marshal.PtrToStructure(m.LParam, typeof(Guid));
                        if (setting == DisplayGuid) { SetDormant(locked, Marshal.ReadInt32(m.LParam, 20) == 0); m.Result = (IntPtr)1; return; }
                        SaverSeen(setting, m.LParam);
                        if (SaverNotice(setting, m.LParam)) { m.Result = (IntPtr)1; return; }
                    }
                    // PBT_APMRESUMEAUTOMATIC: look at the schedule again
                    if (m.WParam.ToInt64() == 0x12) AutoDarkSoon();
                    ReadPower();
                    m.Result = (IntPtr)1;
                    return;
                case AppBarMsg:
                    if (m.WParam.ToInt64() == 2) { fsTimer.Stop(); fsTimer.Start(); }
                    // ABN_POSCHANGED: claim the strip again
                    else if (m.WParam.ToInt64() == 1 && reservedPx > 0) { reservedPx = -1; ApplyReserve(); }
                    return;
                case 0x001E: // WM_TIMECHANGE
                    TimeZoneInfo.ClearCachedData();
                    Kick();
                    AutoDarkSoon();
                    break;
                case 0x0219: // WM_DEVICECHANGE
                    OnDeviceChange(m.WParam, m.LParam);
                    break;
                case 0x031D: // WM_CLIPBOARDUPDATE
                    OnClipboardUpdate();
                    break;
                case 0x0312: // WM_HOTKEY
                    if (GiveBackAltGr(m.LParam)) return;
                    if (m.WParam.ToInt32() == HideHotkey) ToggleHidden();
                    else if (m.WParam.ToInt32() == PrompterHotkey) TogglePrompter();
                    else if (m.WParam.ToInt32() == PrompterFaster) NudgeSpeed(1);
                    else if (m.WParam.ToInt32() == PrompterSlower) NudgeSpeed(-1);
                    else if (m.WParam.ToInt32() == PrompterSetupKey) BeginInvoke(new Action(OpenPrompter));
                    else if (m.WParam.ToInt32() == PrompterRestart) RestartPrompter();
                    else if (m.WParam.ToInt32() == PrompterStop) StopPrompter();
                    else if (m.WParam.ToInt32() == PrompterBack) SeekPrompter(-5);
                    else if (m.WParam.ToInt32() == PrompterAhead) SeekPrompter(5);
                    else if (m.WParam.ToInt32() == KeysHotkey) EnterKeyboard();
                    else if (m.WParam.ToInt32() == MiniHotkey) ToggleMini();
                    else if (m.WParam.ToInt32() == MicHotkey) ToggleMic();
                    else if (m.WParam.ToInt32() == NoteHotkey) BeginInvoke(new Action(OpenNote));
                    else if (m.WParam.ToInt32() == MirrorHotkey) ToggleMirror();
                    else if (m.WParam.ToInt32() == PickerHotkey) BeginInvoke(new Action(OpenPicker));
                    else if (m.WParam.ToInt32() == ScreenTextHotkey) BeginInvoke(new Action(ReadScreenText));
                    else if (m.WParam.ToInt32() == DictPasteHotkey) BeginInvoke(new Action(PasteLastDictation));
                    else if (m.WParam.ToInt32() == RapatHotkey) ToggleRapat();
                    else if (m.WParam.ToInt32() == SuruhHotkey) BeginInvoke(new Action(OpenSuruh));
                    else if (m.WParam.ToInt32() == FixHotkey) BeginInvoke(new Action(delegate { RewriteSelection(false); }));
                    else if (m.WParam.ToInt32() == TranslateHotkey) BeginInvoke(new Action(delegate { RewriteSelection(true); }));
                    else if (m.WParam.ToInt32() == SpotHotkey) BeginInvoke(new Action(OpenSpot));
                    else if (m.WParam.ToInt32() == AskHotkey) BeginInvoke(new Action(AskScreen));
                    else if (IsWindowHotkey(m.WParam.ToInt32())) { int wk = m.WParam.ToInt32(); BeginInvoke(new Action(delegate { WindowHotkey(wk); })); }
                    else if (m.WParam.ToInt32() == ScreenRecHotkey) BeginInvoke(new Action(ToggleScreenRec));
                    else if (m.WParam.ToInt32() == PlainHotkey) BeginInvoke(new Action(PastePlain));
                    return;
                case 0x020E: // WM_MOUSEHWHEEL: sideways swipe changes tab
                    if (expanded) WheelTab((short)((m.WParam.ToInt64() >> 16) & 0xFFFF));
                    else SwipeWheel((short)((m.WParam.ToInt64() >> 16) & 0xFFFF));
                    m.Result = IntPtr.Zero;
                    return;
                case 0x001A: // WM_SETTINGCHANGE: animation effects, light or dark
                    if (m.WParam.ToInt64() == 0x1043) { Anim.Read(settings); Retune(); Kick(); }
                    else if (m.LParam != IntPtr.Zero && Marshal.PtrToStringUni(m.LParam) == "ImmersiveColorSet") { OnColorSetChanged(); FollowWindows(); }
                    // High contrast switched
                    else if (m.WParam.ToInt64() == 0x0043) { FollowWindows(); RecheckGlass(); }
                    break;
                case Native.WM_DPICHANGED:
                    // We scale ourselves: no default resize
                    Post(OnDisplayChanged);
                    return;
                case Native.WM_DISPLAYCHANGE:
                    Post(OnDisplayChanged);
                    break;
            }
            base.WndProc(ref m);
            // Raised or lowered: the glass goes along
            if (pane != null && (GlassBed.Moved(ref m) & 0x4) == 0) pane.Restack();
        }

        // Later on UI thread, unless closed
        void Post(Action action)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(action); }
            catch (InvalidOperationException) { }
        }

        void OnDisplaySettings(object sender, EventArgs e) { Post(OnDisplayChanged); }

        IntPtr monitorHandle;

        // Monitor picked in the tray, else the primary
        IntPtr ChosenMonitor()
        {
            string want = settings.Get("monitor", "");
            if (want.Length > 0)
                foreach (var s in Screen.AllScreens)
                    if (s.DeviceName == want)
                        return Native.MonitorFromPoint(new Native.POINT(s.Bounds.Left + s.Bounds.Width / 2, s.Bounds.Top + s.Bounds.Height / 2), 2);
            return Native.MonitorFromPoint(new Native.POINT(0, 0), 1);
        }

        void UseMonitor(string device)
        {
            settings.Set("monitor", device);
            settings.Save();
            UpdateMonitor();
            if (dockWin != null) dockWin.Changed();
            CheckFullscreen();
            Kick();
        }

        void OnDisplayChanged()
        {
            UpdateMonitor();
            if (reservedPx > 0) { reservedPx = -1; ApplyReserve(); }
            if (dockWin != null) dockWin.Changed();
            ApplyCorners();
            ApplyHotCorners();
            Kick();
        }

        void UpdateMonitor()
        {
            monitorHandle = ChosenMonitor();
            monitorPx = MonitorBounds(monitorHandle);
            float s = DpiScale(monitorHandle);
            // TEPI_SCALE overrides, for test captures
            float forced;
            if (float.TryParse(Environment.GetEnvironmentVariable("TEPI_SCALE"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out forced) && forced > 0.5f) s = forced;
            if (canvas != null && Math.Abs(s - scale) <= 0.001f) return;
            scale = s;
            DropPane();
            // Island resting: canvas comes back when needed
            if (islandOff && g == null) return;
            CreateCanvas();
        }

        static Rectangle MonitorBounds(IntPtr mon)
        {
            var info = new Native.MONITORINFO { cbSize = Marshal.SizeOf(typeof(Native.MONITORINFO)) };
            Native.GetMonitorInfo(mon, ref info);
            var r = info.rcMonitor;
            return new Rectangle(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
        }

        // Effective DPI over 96; 1 when unknown
        static float DpiScale(IntPtr mon)
        {
            try
            {
                uint x, y;
                return Native.GetDpiForMonitor(mon, 0, out x, out y) == 0 ? x / 96f : 1f;
            }
            catch (Exception ex)
            {
                Log.Write("dpi: " + ex.Message);
                return 1f;
            }
        }

        // Teleprompter may stand taller than panels
        int TallPx() { return (int)Math.Ceiling((Gap + (PrompterOn ? Math.Max(MaxH, PrompterMaxH) : MaxH) + Pad + 20) * scale) + 4; }

        bool NeedTall()
        {
            float dip = Docked ? Math.Max(0, topGap.Value - Gap) : 0;
            return current == View.Panel || expanded || DateTime.UtcNow < openSoonUtc || Math.Max(sh.Target, sh.Value) + dip > CompactH;
        }

        // Grow before drawing; old view kept
        bool GrowCanvas()
        {
            if (g == null || !NeedTall() || (canvasTall && canvasH >= TallPx())) return false;
            if (snapWanted) TakeSnapshot();
            canvasTall = true;
            CreateCanvas();
            frameDirty = true;
            return true;
        }

        void CreateCanvas()
        {
            if (g != null)
            {
                g.Dispose();
                canvas.Dispose();
                surface.Dispose();
            }
            canvasHalf = WantHalf;
            canvasW = (int)Math.Ceiling(2 * (canvasHalf + Pad) * scale) + 4;
            canvasH = canvasTall ? TallPx() : (int)Math.Ceiling((Gap + CompactH + Pad + 20) * scale) + 4;
            surface = new DibCanvas(canvasW, canvasH);
            dibBits = surface.Bits;
            slotCount = 0;
            liveReady = false;
            canvas = surface.Wrap();
            g = Graphics.FromImage(canvas);
            HighQuality(g);
            p.G = g;
        }

        // Linear compositing keeps translucent greys
        static void HighQuality(Graphics gr)
        {
            gr.CompositingQuality = CompositingQuality.AssumeLinear;
            gr.PixelOffsetMode = PixelOffsetMode.HighQuality;
            gr.InterpolationMode = InterpolationMode.HighQualityBicubic;
            gr.TextRenderingHint = TextRenderingHint.AntiAlias;
            gr.SmoothingMode = SmoothingMode.AntiAlias;
        }

        // Canvas to screen at the current opacity
        bool Present(int left, int top, int w, int h)
        {
            Prof.Count("island: UpdateLayeredWindow");
            var at = new Native.POINT(left, top);
            var from = new Native.POINT(0, 0);
            var extent = new Native.SIZE(w, h);
            // AC_SRC_ALPHA: premultiplied pixels
            var mix = new Native.BLENDFUNCTION { AlphaFormat = 1, SourceConstantAlpha = (byte)(255 * Ease.Clamp01(opacity.Value)) };
            return Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref at, ref extent, surface.Dc, ref from, 0, ref mix, Native.ULW_ALPHA);
        }

        // Hidden once faded out; on top when back
        void SetOnScreen(bool show)
        {
            if (show == onScreen) return;
            onScreen = show;
            if (!show)
            {
                // Focus first, then out of sight
                if (keyboardMode) ExitKeyboard();
                else FocusHome.Leave(Handle, FocusHome.Last);
                Native.ShowWindow(Handle, Native.SW_HIDE);
                if (pane != null) pane.Show(false);
                return;
            }
            Native.ShowWindow(Handle, Native.SW_SHOWNOACTIVATE);
            KeepOnTop();
            if (pane != null) pane.Show(true);
        }

        void KeepOnTop()
        {
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
            if (pane != null) pane.Restack();
        }

        // State

        View DesiredView()
        {
            if (StageOn) return StageView();
            if (approvals.Count > 0) return View.Approve;
            // Speaking: nothing else matters
            if (dictState != DictState.Off) return View.Dictate;
            // Files hovering: the island becomes a target
            if (dropActive) return View.ShelfDrop;
            if (PrompterOn) return View.Prompter;
            if (MirrorOn) return View.Mirror;
            if (TerimaShown()) return View.Terima;
            if (KirimShown()) return View.Kirim;
            if (ConvertOn) return View.Convert;
            if (expanded) return View.Panel;
            // A script waits for an answer: only urgent toasts cover it
            if (ActAsking && (toast == null || toast.Priority < 3)) return View.Activity;
            // Retracted: only urgent toasts pop out
            if (MiniOn() && (toast == null || !MiniLets(toast.View, toast.Priority))) return View.Mini;
            if (toast != null) return toast.View;
            return ActivityView();
        }

        // What runs underneath toasts and panel
        View ActivityView()
        {
            if (CaptureShown || RapatOn || rapatWriting) return View.Record;
            if (MeetingOn) return View.Meet;
            if (TimerOn && !MediaVisible()) return View.Timer;
            if (MediaVisible()) return LyricOnIsland() ? View.Lyric : View.Media;
            if (actView.Length > 0) return View.Activity;
            if (ActiveDownload() != null) return View.Download;
            if (BusySession() != null) return View.Agent;
            if (runs.Count > 0) return View.Run;
            if (SoonTask() != null) return View.Task;
            if (ClassNow() != null) return View.Class;
            return View.Idle;
        }

        // Side bubble: agent or deadline
        View BubbleKind()
        {
            // Upright capsule has no room beside it
            if ((current != View.Media && current != View.Lyric) || OnSide) return View.Idle;
            if (StageOn && stage.Bubble != View.Idle) return stage.Bubble;
            // Locks first: easy to miss while typing
            if (LockShown) return View.Locks;
            if (BusySession() != null) return View.Agent;
            if (actView.Length > 0) return View.Activity;
            if (ActiveDownload() != null) return View.Download;
            if (TimerOn) return View.Timer;
            if (SoonTask() != null) return View.Task;
            return View.Idle;
        }

        bool frameDirty;

        void Kick()
        {
            if (sampleIn) { frameDirty = true; return; }
            if (stage != null) HoldStage();
            if (islandOff && RestOff()) return;
            if (g == null) return;
            frameDirty = true;
            if (fpsLog) CountKick();
            Prof.Cause(animating ? "island: Kick saat animasi" : "island: Kick", "Kick");
            View want = DesiredView();
            if (want != current)
            {
                previous = current;
                current = want;
                if (want == View.Agent) ResetAgentPill();
                if (!StageOn) AnnounceView(want);
                viewSinceUtc = DateTime.UtcNow;
                // Old view leaves as a picture
                snapWanted = true;
                if (want == View.Panel)
                {
                    panelOpenedUtc = viewSinceUtc;
                    if (pane != null) pane.Condense(320);
                }
                else if (previous == View.Panel || previous == View.Prompter) TrimSoon();
                if (want == View.Mini) EyesShown();
            }
            MiniSync();
            // Music tab chosen early: bake its backdrop
            if (current == View.Panel && page == PageMusic && mediaInfo.Present) BackdropFor();
            bool beside;
            SizeF size = Lifted(ShownSize(out beside));
            // Jelly: leading axis moves first
            bool growing = size.Width > sw.Value + 1;
            // Into the sliver without a bounce
            float zeta = current == View.Mini ? 0.95f : 0.75f;
            Tune(sw, growing ? 300 : 190, zeta);
            Tune(sh, growing ? 190 : 300, zeta);
            sw.Target = size.Width;
            sh.Target = size.Height;
            GrowCanvas();
            if (current != View.Panel) { DropBackdrop(); DropCorner(); }
            sr.Target = ViewRadius(current, size);
            topGap.Target = current == View.Mini && !Docked ? 0 : Gap;
            bubble.Target = beside ? 1 : 0;
            opacity.Target = (fullscreen || hiddenByUser) && current != View.Approve && current != View.Dictate ? 0 : 1;
            if (StageOn && !hiddenByUser) opacity.Target = 1;
            spectrum.SetActive((VisualizerVisible() || EyesBeatLive()) && !spectrum.Failed);
            SyncBeat();
            if (!animating)
            {
                if (!ambientTimer.Enabled) lastT = clock.Elapsed.TotalSeconds;
                ambientTimer.Stop();
                animating = true;
            }
        }

        // Held on the pill itself
        bool shellDown;

        // Whole pill answers the pointer
        bool Swells()
        {
            if (Anim.Reduced || expanded || !pointerOver || dragId != null) return false;
            switch (current)
            {
                case View.Panel:
                case View.Approve:
                case View.Prompter:
                case View.Mirror:
                case View.Terima:
                case View.Kirim:
                case View.Convert:
                case View.Mini:
                case View.Dictate:
                case View.ShelfDrop:
                case View.Drive:
                case View.Otp:
                case View.Remind:
                case View.Pray:
                case View.Shot: return false;
            }
            return true;
        }

        // Pointer over swells; held tucks in
        SizeF Lifted(SizeF s)
        {
            if (!Swells()) return s;
            float along = shellDown ? -4 : 8, across = shellDown ? -2 : 3;
            return UprightNow(current) ? new SizeF(s.Width + across, s.Height + along) : new SizeF(s.Width + along, s.Height + across);
        }

        // TEPI_FPS=1 logs rendered frames per second
        static readonly bool fpsLog = Environment.GetEnvironmentVariable("TEPI_FPS") == "1";
        int fpsFrames, gcSeen;
        double fpsStart, renderMs, worstMs;

        void CountFrame(double t, double ms)
        {
            if (!fpsLog) return;
            fpsFrames++;
            renderMs += ms;
            worstMs = Math.Max(worstMs, ms);
            string slow = Prof.EndFrame(ms);
            int gcNow = GC.CollectionCount(0);
            if (slow != null) Log.Write("slow " + ms.ToString("0.0") + "ms " + current + (current == View.Panel ? "/" + PageNames[page] : "") + (gcNow != gcSeen ? " [GC]" : "") + ": " + slow);
            gcSeen = gcNow;
            StatsLine(t);
        }

        // One stats line every two seconds
        void StatsLine(double t)
        {
            if (t - fpsStart < 2) return;
            if (fpsStart > 0)
                Log.Write("fps " + (fpsFrames / (t - fpsStart)).ToString("0.0") + " render " + (renderMs / Math.Max(1, fpsFrames)).ToString("0.00") + "ms worst " +
                          worstMs.ToString("0.0") + "ms " + current + (Moving(DateTime.UtcNow) ? " moving " : " ") + Prof.Dump(fpsFrames) + LiveStats(t - fpsStart));
            fpsFrames = 0;
            renderMs = 0;
            worstMs = 0;
            fpsStart = t;
        }

        // Raw springs follow motion.feel too
        void Retune()
        {
            Tune(sr, 300, 0.75f);
            Tune(bubble, 170, 0.58f);
            Tune(topGap, 380, 0.62f);
            Tune(batteryFill, 90, 0.63f);
            Tune(vinylOut, 110, 0.62f);
            Tune(classSegX, 420, 0.83f);
            Tune(shelfSegX, 420, 0.83f);
            foreach (var s in switches.Values) Tune(s, 520, 0.66f);
            if (dockWin != null) dockWin.Changed();
        }

        // Stiffness scales with response squared
        static void Tune(Spring s, float k, float zeta)
        {
            k /= Anim.Pace * Anim.Pace;
            s.K = k;
            s.D = 2 * Anim.Damping(zeta) * (float)Math.Sqrt(k);
        }

        // One frame per vsync while moving

        const int Stopped = 0, Ambient = 1, Motion = 2, Paced = 3;
        readonly SlackTimer ambientTimer = new SlackTimer { Interval = 40, Slack = 0 };

        readonly Cadence cadence = new Cadence();

        void OnIdle(object sender, EventArgs e)
        {
            while (animating && !IsDisposed && !Native.HasPendingMessage())
            {
                double frameAt = clock.Elapsed.TotalMilliseconds, naps = Cadence.Naps;
                int pf = Prof.Enter(Prof.PartIsland);
                int mode = Frame();
                Prof.Leave(pf);
                if (mode == Motion) { lastMotionUtc = DateTime.UtcNow; DrawGate.Busy(); }
                if (mode != Motion && mode != Paced)
                {
                    animating = false;
                    RestTimer();
                    if (mode == Ambient) { ambientTimer.Interval = AmbientWait(wholeLive); ambientTimer.Start(); }
                    break;
                }
                double before = clock.Elapsed.TotalMilliseconds;
                if (mode == Motion) cadence.Spent(before - frameAt, naps);
                bool failed = !cadence.Wait();
                // Fast screens: rest whole refreshes
                int divisor = mode == Motion && !failed ? cadence.Divisor(before) : 1;
                for (int n = 1; n < divisor && clock.Elapsed.TotalMilliseconds - frameAt < Cadence.Gap(cadence.Period, divisor); n++)
                    if (!cadence.Wait()) break;
                // Paced areas: skip vsyncs until due
                if (mode == Paced && !failed) PaceToDue();
                // Compositor stopped blocking: avoid spinning
                quickFlushes = clock.Elapsed.TotalMilliseconds - before < 0.3 ? quickFlushes + 1 : 0;
                if (failed || quickFlushes > 3) Thread.Sleep(8);
            }
        }

        // Timer for live areas and ambient views
        void AmbientTick()
        {
            if (animating) { ambientTimer.Stop(); return; }
            int pf = Prof.Enter(Prof.PartIsland);
            int mode = Frame();
            Prof.Leave(pf);
            if (mode == Motion || mode == Paced) { ambientTimer.Stop(); animating = true; }
            else if (mode == Stopped) ambientTimer.Stop();
            else
            {
                int ms = AmbientWait(wholeLive);
                if (ambientTimer.Interval != ms) ambientTimer.Interval = ms;
            }
        }

        // Live content paces; battery saver slows
        int AmbientMs()
        {
            int ms = 50;
            if (VisualizerVisible() || current == View.Lyric || PrompterRunning() || (current == View.Panel && page == PageMusic && mediaInfo.Playing)) ms = 40;
            else if (current == View.Media && mediaInfo.Playing && !settings.GetBool("visualizer", true)) ms = 250;
            Native.SYSTEM_POWER_STATUS ps;
            if (Native.GetSystemPowerStatus(out ps) && ps.SystemStatusFlag == 1) ms = ms * 3 / 2;
            return ms;
        }

        DateTime lastMotionUtc = DateTime.UtcNow;


        int Frame()
        {
            double t = clock.Elapsed.TotalSeconds;
            float dt = animating ? cadence.Advance(t, ref lastT) : (float)Math.Min(0.05, Math.Max(0.001, t - lastT));
            if (!animating) lastT = t;
            // Fades move by whole refreshes too
            var now = FineClock.Utc.AddSeconds(lastT - t + cadence.Period / 1000);
            sw.Step(dt); sh.Step(dt); sr.Step(dt); bubble.Step(dt); opacity.Step(dt); topGap.Step(dt);
            StepPlace(dt);
            StepPanel(dt);
            StepPrompter(dt);
            StepViews(dt, now);
            StepSwitches(dt);
            collapse.Step(dt);
            tabNudge.Step(dt);
            float flipTarget = current == View.Approve ? 1 : 0;
            if (flipLinear != flipTarget) flipLinear = flipTarget > flipLinear ? Math.Min(1, flipLinear + dt / 0.55f) : Math.Max(0, flipLinear - dt / 0.45f);
            flip = Ease.InOutCubic(flipLinear);

            if (opacity.Target == 0 && opacity.Value < 0.01f)
            {
                SetOnScreen(false);
                if (islandOff) RestCanvas();
                return Stopped;
            }
            // Locked or screen off: draw nothing
            if (dormant) { frameDirty = true; return Stopped; }
            SetOnScreen(true);

            GrowCanvas();
            // Shrink wide canvas once shell fits
            if (!PrompterOn && canvasHalf > BaseHalf && sw.Settled && sw.Value / 2 + (bubble.Value > 0.01f ? BubbleGap + BubbleR * 2 : 0) <= BaseHalf) CreateCanvas();
            else if (canvasTall && !PrompterOn && sw.Settled && sh.Settled && snapshot == null && !FlyersMoving(now) && !NeedTall()) { canvasTall = false; CreateCanvas(); }
            bool moving = Moving(now);
            wholeLive = !moving && Live(now);
            // Prompter redraws only when its picture changes
            if (current == View.Prompter && !frameDirty && !moving && PrompterKey() == prompterDrawn) return wholeLive ? Ambient : Stopped;
            // Otherwise only due live areas redraw
            if (!frameDirty && !moving && liveReady && wholePeriod <= 0 && !wholeLive)
            {
                frameT = t;
                SampleIn();
                try { LiveFrame(now, t); }
                finally { SampleOut(); }
                DumpFrame();
                return LiveMode();
            }
            CountWhy(frameDirty ? 0 : moving ? 1 : !liveReady ? 2 : wholePeriod > 0 ? 3 : 4);
            frameDirty = false;
            liveRecord = !moving && LiveAllowed();
            frameT = t;
            if (current == View.Prompter) prompterDrawn = PrompterKey();
            SampleIn();
            try { Render(now); }
            catch (Exception ex) { liveRecord = false; slotCount = 0; Log.Write("render: " + ex); }
            finally { SampleOut(); }
            inRender = false;
            liveReady = liveRecord;
            if (liveRecord)
            {
                // Panel settled: bake cover backdrop now
                if (current == View.Panel && mediaInfo.Present) BackdropFor();
                CollectAtRest();
            }
            CountFrame(t, (clock.Elapsed.TotalSeconds - t) * 1000);
            PilotFrame();
            DumpFrame();
            if (Moving(now)) return Motion;
            // Just settled: record live areas next
            if (!liveRecord && liveInline > 0 && LiveAllowed()) return Motion;
            wholeLive = Live(now);
            return wholeLive || wholePeriod > 0 ? Ambient : LiveMode();
        }

        bool wholeLive;

        bool Moving(DateTime now)
        {
            return !sw.Settled || !sh.Settled || !sr.Settled || !bubble.Settled || !opacity.Settled || !topGap.Settled || PlaceMoving() ||
                   (flipLinear != 0 && flipLinear != 1) || (now - viewSinceUtc).TotalSeconds < 0.5 || snapshot != null ||
                   (toast != null && (now - toast.ShownUtc).TotalSeconds < 1.2) || PanelMoving() || ViewsMoving(now) || (current == View.Idle && clockRoller.Moving(now)) || ApproveArming(now) ||
                   ThemeMoving(now) ||
                   FlyersMoving(now) || SwitchesMoving() || prompterSizeMoved || !collapse.Settled || !tabNudge.Settled || brightRoller.Moving(now) || !brightBar.Settled || EdgeMoving(now);
        }

        // Rendering

        void Render(DateTime now)
        {
            Prof.Count("island: render penuh");
            float jelly = Anim.Reduced ? 0 : 1;
            float W = Math.Max(10, sw.Value - jelly * Clamp(sh.Velocity * 0.012f, -6, 6));
            float H = Math.Max(6, sh.Value - jelly * Clamp(sw.Velocity * 0.005f, -3, 3));
            float R = Clamp(sr.Value, 0, Math.Min(W, H) / 2);
            float pb = Math.Max(0, bubble.Value);
            bool side = OnSide;
            // On a side the arrival dip pushes outward instead
            if (side) W += Math.Max(0, topGap.Value - Gap);
            float half = W / 2 + (pb > 0.001f ? BubbleGap + BubbleR * 2 : 0);
            // Room for corner mascot
            float extra = corner != null && current == View.Panel ? 20 : 0;
            int pxW = Math.Min(canvasW - (canvasW & 1), 2 * (int)Math.Ceiling((Math.Min(half, canvasHalf) + Pad + extra) * scale));
            // Docked: no gap; the arrival dip stretches the island instead
            float gap = side ? Gap : Docked ? 0 : Math.Max(0, topGap.Value);
            if (Docked && !side) H += Math.Max(0, topGap.Value - Gap);
            int pxH = Math.Min(canvasH, (int)Math.Ceiling((gap + Math.Max(H, BubbleR * 2) + Pad + extra) * scale));
            float cx = pxW / scale / 2f;
            var origin = CanvasAt(pxW, W, H);
            frameLeft = origin.X;
            frameTop = origin.Y;
            BeginLive(now, pxW, pxH);
            inRender = true;

            g.ResetTransform();
            if (snapWanted) TakeSnapshot();
            snapPxW = pxW;
            g.SetClip(new Rectangle(0, 0, pxW, pxH));
            g.Clear(Color.Transparent);
            g.ResetClip();
            g.ScaleTransform(scale, scale);
            p.HalfPx = 0.5f / scale;
            p.Alpha = 1f;
            p.T = Ink.Base;
            paneFrame = EnsurePane();
            dropOn = false;

            shell = new RectangleF(cx - W / 2, gap, W, H);
            float rowCy = gap + Math.Min(H, 38f) / 2f;
            float br = BubbleRadius(pb);
            float bx = BubbleX(pb);
            bubbleRect = pb > 0.02f ? new RectangleF(bx - br, rowCy - br, br * 2, br * 2) : RectangleF.Empty;

            double t0 = Prof.T();
            float shade = paneFrame ? PaneLook.Shade : 1f;
            if (current != View.Prompter && shade > 0)
            {
                // Target radius while morphing: one bake
                DrawShadow(shell, sr.Settled ? R : Math.Min(sr.Target, Math.Min(W, H) / 2), shade);
                if (!bubbleRect.IsEmpty) DrawShadow(bubbleRect, br, 0.7f * shade);
            }
            DrawHalo(now, shell, R);
            Prof.Add("shadow", t0);

            ClearHits();
            using (var path = ShellPath(shell, R))
            {
                if (liveRecord) KeepShell(path, R);
                if (!bubbleRect.IsEmpty)
                {
                    var sb = g.Save();
                    g.SetClip(path, CombineMode.Exclude);
                    DrawBubbleShape(rowCy, bx, br, pxW);
                    g.Restore(sb);
                }
                if (paneFrame)
                {
                    try { SetPane(path, R); }
                    catch (Exception ex) { DropPane(); GlassHost.Fail(ex); }
                }
                if (flip < 0.999f)
                {
                    t0 = Prof.T();
                    if (current == View.Prompter) FillPrompterBg(path);
                    else FillSurface(path, shell, Ink.Base);
                    Prof.Add("surface", t0);
                    t0 = Prof.T();
                    var st = g.Save();
                    g.SetClip(path, CombineMode.Intersect);
                    liveInShell = true;
                    DrawContent(now, IsleTone(), flip < 0.5f);
                    if (flip <= 0.001f) SoftFoot(R);
                    DrawEdgeLight(now, shell, R);
                    liveInShell = false;
                    DrawWater(now);
                    g.Restore(st);
                    Prof.Add("content", t0);
                }
                if (flip > 0.001f)
                {
                    // Inversion spreads from where the island hangs
                    int at = PlaceNow;
                    float ox = at == PlaceLeft ? shell.X : at == PlaceRight ? shell.Right : shell.X + W / 2, oy = side ? shell.Y + H / 2 : shell.Y;
                    float rad = flip * (float)(side ? Math.Sqrt(W * W + H * H / 4) : Math.Sqrt(W * W / 4 + H * H)) + 1;
                    var st = g.Save();
                    g.SetClip(path, CombineMode.Intersect);
                    using (var circle = new GraphicsPath())
                    {
                        circle.AddEllipse(ox - rad, oy - rad, rad * 2, rad * 2);
                        g.SetClip(circle, CombineMode.Intersect);
                    }
                    FillSurface(path, shell, Ink.Flip);
                    DrawContent(now, Ink.Flip, flip >= 0.5f);
                    g.Restore(st);
                }
            }
            p.T = Ink.Base;
            p.Alpha = 1f;
            if (!bubbleRect.IsEmpty) DrawBubbleContent(now, rowCy, bx, br, Ease.Clamp01((pb - 0.5f) / 0.5f));
            if (stage != null) DrawBubbleRing();
            DrawCorner(now);
            DrawFlyers(now, pxW);
            t0 = Prof.T();
            FinishLive(now);
            Prof.Add("live", t0);
            ClearOffMonitor(frameLeft, frameTop, pxW, pxH);

            t0 = Prof.T();
            g.Flush(FlushIntention.Sync);
            Cadence.Land();
            Present(frameLeft, frameTop, pxW, pxH);
            Prof.Add("present", t0);
            dumpAt = new Rectangle(frameLeft, frameTop, pxW, pxH);
            lastShellPx = Rectangle.Round(new RectangleF(shell.X * scale, shell.Y * scale, shell.Width * scale, shell.Height * scale));
            lastRadius = R;
            lastLeft = frameLeft;
            lastTop = frameTop;
            if (stage != null) StageDrawn();
            if (paneFrame) GlassHost.Push();
        }

        // Snapshot morph: last shell, half size
        Bitmap snapshot;
        Rectangle snapScreen, lastShellPx;
        // Old shell radius; inset hides its rim
        float lastRadius, snapRadius;
        const float SnapInset = 3f;
        int lastLeft, snapPxW;
        DateTime snapUtc;
        bool snapWanted;
        const double SnapSeconds = 0.14;
        // Snapshot DIB: BitBlt in, AlphaBlend out
        DibCanvas snapSurface;
        int snapW, snapH;
        [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx, int sy, uint rop);
        [DllImport("gdi32.dll")] static extern int SelectClipRgn(IntPtr hdc, IntPtr rgn);
        [DllImport("msimg32.dll")] static extern bool AlphaBlend(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx, int sy, int sw, int sh, int blend);

        void FreeSnapshot()
        {
            if (snapshot != null) { snapshot.Dispose(); snapshot = null; }
            if (snapSurface != null) { snapSurface.Dispose(); snapSurface = null; }
        }

        void TakeSnapshot()
        {
            snapWanted = false;
            var r = Rectangle.Intersect(lastShellPx, new Rectangle(0, 0, canvasW, canvasH));
            if (!onScreen || opacity.Value < 0.5f || r.Width < 8 || r.Height < 8) return;
            int w = r.Width, h = r.Height;
            if (snapSurface == null || snapW != w || snapH != h)
            {
                FreeSnapshot();
                snapSurface = new DibCanvas(w, h);
                snapshot = snapSurface.Wrap();
                snapW = w;
                snapH = h;
            }
            // Plain memory copy, no resampling
            g.Flush(FlushIntention.Sync);
            BitBlt(snapSurface.Dc, 0, 0, w, h, surface.Dc, r.X, r.Y, 0x00CC0020);
            snapScreen = new Rectangle(lastLeft + r.X, lastTop + r.Y, r.Width, r.Height);
            snapRadius = lastRadius;
            snapUtc = DateTime.UtcNow;
        }

        // Old view shrinks toward 0.92, fading
        void DrawSnapshot(DateTime now)
        {
            if (snapshot == null) return;
            bool kin = Kin(previous, current);
            double secs = (now - snapUtc).TotalSeconds;
            if (secs < 0 || secs >= (kin ? KinSeconds : SnapSeconds)) { FreeSnapshot(); return; }
            float k = Ease.OutCubic((float)(secs / SnapSeconds)), sc = Anim.Reduced || kin ? 1 : 1 - 0.08f * Springs.Progress((float)secs, 0.24f, 1f);
            float w = snapScreen.Width * sc, h = snapScreen.Height * sc;
            float cx = snapScreen.X - frameLeft + snapScreen.Width / 2f;
            var dst = new RectangleF(cx - w / 2, snapScreen.Y - frameTop, w, h);
            // GDI AlphaBlend: premultiplied, constant fade
            int sca = (int)(255 * (1 - k) * 0.95f);
            if (kin) { SnapKin((int)Math.Round(dst.Y), sca); return; }
            if (sca <= 0) return;
            var st = g.Save();
            // Old rim and edge light stay behind
            var body = new RectangleF(dst.X / scale + SnapInset, dst.Y / scale + SnapInset, dst.Width / scale - 2 * SnapInset, dst.Height / scale - 2 * SnapInset);
            if (body.Width > 8 && body.Height > 8)
                using (var keep = Ink.Round(body, Math.Max(0, snapRadius * sc - SnapInset))) g.SetClip(keep, CombineMode.Intersect);
            SnapBlit((int)Math.Round(dst.X), (int)Math.Round(dst.Y), Math.Max(1, (int)Math.Round(dst.Width)), Math.Max(1, (int)Math.Round(dst.Height)), 0, snapW, sca);
            g.Restore(st);
        }

        // New view is fully in by then
        const double KinSeconds = 0.27;

        // Cover and bars hold; old words fade
        void SnapKin(int y, int sca)
        {
            int cap = Math.Min(snapW / 2, (int)Math.Round(38 * scale)), mid = snapW - 2 * cap;
            int l = (int)Math.Round(shell.X * scale), r = (int)Math.Round(shell.Right * scale);
            var st = g.Save();
            var body = RectangleF.Inflate(shell, -SnapInset, -SnapInset);
            using (var keep = Ink.Round(body, body.Height / 2)) g.SetClip(keep, CombineMode.Intersect);
            SnapBlit(l, y, cap, snapH, 0, cap, 255);
            SnapBlit(r - cap, y, cap, snapH, snapW - cap, cap, 255);
            if (sca > 0 && mid > 0 && r - l > 2 * cap)
            {
                g.SetClip(new RectangleF((l + cap) / scale, shell.Y, (r - l - 2 * cap) / scale, shell.Height), CombineMode.Intersect);
                SnapBlit((l + r - mid) / 2, y, mid, snapH, cap, mid, sca);
            }
            g.Restore(st);
        }

        // Snapshot columns through the GDI+ clip
        void SnapBlit(int dx, int dy, int dw, int dh, int sx, int sw2, int sca)
        {
            using (var clip = g.Clip)
            {
                IntPtr rgn = clip.IsInfinite(g) ? IntPtr.Zero : clip.GetHrgn(g);
                g.Flush(FlushIntention.Sync);
                SelectClipRgn(surface.Dc, rgn);
                AlphaBlend(surface.Dc, dx, dy, dw, dh, snapSurface.Dc, sx, 0, sw2, snapH, sca << 16 | 1 << 24);
                SelectClipRgn(surface.Dc, IntPtr.Zero);
                if (rgn != IntPtr.Zero) Native.DeleteObject(rgn);
            }
        }

        static float Clamp(float v, float lo, float hi) { return v < lo ? lo : v > hi ? hi : v; }

        static readonly int[] ShadowAlpha = { 10, 9, 7, 5, 3, 16, 10, 6 };
        const float ShadowMargin = 18f;
        readonly Dictionary<string, Bitmap> shadows = new Dictionary<string, Bitmap>();
        Bitmap shadowCache;

        const float ShadowCore = 16f;

        // 9-slice elevation shadow
        void DrawShadow(RectangleF r, float radius, float strength)
        {
            float R = (float)Math.Round(radius * 2) / 2, M = ShadowMargin;
            // Continuous corners extend past R
            float E = Ink.CornerExtent(R);
            if (r.Width < 2 * E + ShadowCore || r.Height < 2 * E + ShadowCore) { ShadowLayers(p, r, radius, strength); return; }
            // Small cards: whole bitmap, stretched mid-morph
            if (r.Height <= 90 && (paneFrame || strength >= 1f))
            {
                if (sw.Settled && sh.Settled && sr.Settled) WholeShadow(r, R, strength);
                else if (wholeShadow != null) StretchShadow(r);
                return;
            }
            shadowCache = SliceShadow(R, strength);
            // Corners whole, edges as thin ring
            int n = shadowCache.Width, k = (int)Math.Ceiling((M + E + 7) * scale), m = (int)Math.Ceiling(M * scale) + 1, mid = n / 2 - 1;
            int x0 = (int)Math.Round((r.X - M) * scale), y0 = (int)Math.Round((r.Y - M) * scale);
            int x3 = (int)Math.Round((r.Right + M) * scale), y3 = (int)Math.Round((r.Bottom + M) * scale);
            int ew = x3 - x0 - 2 * k, eh = y3 - y0 - 2 * k;
            var st = g.Save();
            g.ResetTransform();
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            Slice(0, 0, k, k, x0, y0, k, k);
            Slice(n - k, 0, k, k, x3 - k, y0, k, k);
            Slice(0, n - k, k, k, x0, y3 - k, k, k);
            Slice(n - k, n - k, k, k, x3 - k, y3 - k, k, k);
            if (ew > 0)
            {
                Slice(mid, 0, 2, m, x0 + k, y0, ew, m);
                Slice(mid, n - m, 2, m, x0 + k, y3 - m, ew, m);
            }
            if (eh > 0)
            {
                Slice(0, mid, m, 2, x0, y0 + k, m, eh);
                Slice(n - m, mid, m, 2, x3 - m, y0 + k, m, eh);
            }
            g.Restore(st);
        }

        Bitmap SliceShadow(float R, float strength)
        {
            float M = ShadowMargin;
            string key = R + "|" + strength + "|" + scale;
            Bitmap img;
            if (shadows.TryGetValue(key, out img)) return img;
            // Room for every view's radius; small bitmaps (~80 KB each)
            if (shadows.Count > 16) { foreach (var b in shadows.Values) b.Dispose(); shadows.Clear(); }
            // Square wide enough for full corner smoothing
            float E = Ink.CornerExtent(R), inner = 2 * (E + 7) + ShadowCore;
            int side = (int)Math.Ceiling((2 * M + inner) * scale);
            img = new Bitmap(side, side, PixelFormat.Format32bppPArgb);
            using (var sg = Graphics.FromImage(img))
            {
                sg.SmoothingMode = SmoothingMode.AntiAlias;
                sg.ScaleTransform(scale, scale);
                using (var sp = new Painter { G = sg }) ShadowLayers(sp, new RectangleF(M, M, inner, inner), R, strength);
            }
            shadows[key] = img;
            return img;
        }

        Bitmap wholeShadow;
        string wholeKey;

        void WholeShadow(RectangleF r, float R, float strength)
        {
            float M = ShadowMargin;
            string key = r.Width.ToString("0") + "x" + r.Height.ToString("0") + "|" + R + "|" + strength + "|" + scale;
            if (key != wholeKey)
            {
                if (wholeShadow != null) wholeShadow.Dispose();
                wholeShadow = new Bitmap((int)Math.Ceiling((r.Width + 2 * M) * scale), (int)Math.Ceiling((r.Height + 2 * M) * scale), PixelFormat.Format32bppPArgb);
                using (var sg = Graphics.FromImage(wholeShadow))
                {
                    sg.SmoothingMode = SmoothingMode.AntiAlias;
                    sg.ScaleTransform(scale, scale);
                    using (var sp = new Painter { G = sg }) ShadowLayers(sp, new RectangleF(M, M, (float)Math.Round(r.Width), (float)Math.Round(r.Height)), R, strength);
                }
                wholeKey = key;
            }
            var st = g.Save();
            g.ResetTransform();
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(wholeShadow, new Rectangle((int)Math.Round((r.X - M) * scale), (int)Math.Round((r.Y - M) * scale), wholeShadow.Width, wholeShadow.Height),
                0, 0, wholeShadow.Width, wholeShadow.Height, GraphicsUnit.Pixel);
            g.Restore(st);
        }

        void StretchShadow(RectangleF r)
        {
            float M = ShadowMargin;
            var st = g.Save();
            g.ResetTransform();
            g.InterpolationMode = InterpolationMode.Bilinear;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(wholeShadow, new Rectangle((int)Math.Round((r.X - M) * scale), (int)Math.Round((r.Y - M) * scale),
                (int)Math.Round((r.Width + 2 * M) * scale), (int)Math.Round((r.Height + 2 * M) * scale)), 0, 0, wholeShadow.Width, wholeShadow.Height, GraphicsUnit.Pixel);
            g.Restore(st);
        }

        void Slice(int sx, int sy, int sw2, int sh2, int dx, int dy, int dw, int dh)
        {
            g.DrawImage(shadowCache, new Rectangle(dx, dy, dw, dh), sx, sy, sw2, sh2, GraphicsUnit.Pixel);
        }

        // Ambient wide and soft; key tight, lower
        static readonly float[] ShadowGrow = { 3f, 6f, 9f, 11.5f, 13.5f, 0.5f, 1.5f, 2.5f }, ShadowDrop = { 2f, 3f, 4f, 5f, 4.5f, 1.5f, 2f, 2.5f };

        static void ShadowLayers(Painter sp, RectangleF r, float radius, float strength)
        {
            for (int i = 0; i < ShadowAlpha.Length; i++)
            {
                float grow = ShadowGrow[i];
                var rr = new RectangleF(r.X - grow, r.Y - grow + ShadowDrop[i], r.Width + grow * 2, r.Height + grow * 2);
                sp.FillRound(rr, radius + grow, Color.FromArgb((int)(ShadowAlpha[i] * strength), 0, 0, 0));
            }
        }

        const int GlowLayers = 16;

        // Halo while an approval waits
        void DrawHalo(DateTime now, RectangleF r, float radius)
        {
            if (flip < 0.05f) return;
            float breath = 0.55f + 0.45f * (float)Math.Sin(clock.Elapsed.TotalSeconds * Math.PI * 1.3);
            Color c = Ink.Flip.Bg;
            // Thin layers: falloff without bands
            for (int i = 0; i < GlowLayers; i++)
            {
                float grow = 1f + i * 0.9f, fall = 1 - i / (float)GlowLayers;
                p.FillRound(RectangleF.Inflate(r, grow, grow), radius + grow, Color.FromArgb((int)(flip * breath * 36 * fall * (float)Math.Sqrt(fall)), c.R, c.G, c.B));
            }
        }

        // This frame's bridge to the bubble
        readonly GraphicsPath bridge = new GraphicsPath(FillMode.Winding);
        bool bridgeOn;
        // Neck snaps once the gap passes this
        const float BridgeSnap = 7f;

        float CapR { get { return Math.Min(shell.Height / 2, 19f); } }

        // Born inside the end cap
        float BubbleRadius(float pb) { return Anim.Reduced ? BubbleR : BubbleR * (0.5f + 0.5f * Ease.Clamp01(pb)); }

        float BubbleX(float pb)
        {
            // Right edge near: the bubble rides on the left
            if (RightHanded)
            {
                float restL = shell.Left - BubbleGap - BubbleR;
                return Anim.Reduced ? restL : Ease.Lerp(shell.Left + CapR, restL, pb);
            }
            float rest = shell.Right + BubbleGap + BubbleR;
            return Anim.Reduced ? rest : Ease.Lerp(shell.Right - CapR, rest, pb);
        }

        // Bubble joined by a thinning neck
        void DrawBubbleShape(float cy, float bx, float br, int pxW)
        {
            bridge.Reset();
            bridgeOn = false;
            RectangleF morphed;
            dropOn = true;
            dropAlpha = 1;
            if (MorphBubble(cy, bx, br, out morphed)) { FillSurface(bridge, morphed, Ink.Base); return; }
            bool lefty = RightHanded;
            float capR = CapR, capX = lefty ? shell.Left + capR : shell.Right - capR;
            // Swallowed whole: no outline of its own
            if (lefty ? bx - br >= shell.Left : bx + br <= shell.Right) { dropOn = false; return; }
            float gapNow = lefty ? shell.Left - (bx + br) : bx - br - shell.Right;
            if (!Anim.Reduced && gapNow < BridgeSnap)
            {
                float v = 0.5f * (float)Math.Pow(Ease.Clamp01(1 - gapNow / BridgeSnap), 0.6);
                bridgeOn = v > 0.02f && Metaball(bridge, capX, cy, capR, bx, cy, br, v);
            }
            if (!bridgeOn) { bridge.Reset(); bridge.AddEllipse(bx - br, cy - br, br * 2, br * 2); }
            if (paneFrame)
            {
                float d = RingInset(br * 2, br * 2), q = br - d;
                dropIn.Reset();
                if (!bridgeOn || !Metaball(dropIn, capX, cy, Math.Max(1, capR - d), bx, cy, q, 0.5f * (float)Math.Pow(Ease.Clamp01(1 - gapNow / BridgeSnap), 0.6)))
                {
                    dropIn.Reset();
                    dropIn.AddEllipse(bx - q, cy - q, q * 2, q * 2);
                }
            }
            float near = bridgeOn ? capX : lefty ? bx + br : bx - br, outer = lefty ? bx - br : bx + br, half = bridgeOn ? Math.Max(br, capR) : br;
            var bounds = new RectangleF(Math.Min(near, outer), cy - half, Math.Abs(outer - near), half * 2);
            // Reduced motion: a plain fade in place
            if (Anim.Reduced && bubble.Value < 0.98f)
            {
                float a = Ease.Clamp01(bubble.Value);
                if (paneFrame) { dropAlpha = a; HoldGlass(bridge); return; }
                g.FillPath(p.B(Ink.A(Ink.Base.Bg, a)), bridge);
                p.Alpha = a;
                DrawRim(bridge, bounds, !Ink.Base.IsDark, true);
                p.Alpha = 1f;
                return;
            }
            FillSurface(bridge, bounds, Ink.Base);
        }

        static PointF On(double x, double y, double a, double r) { return new PointF((float)(x + r * Math.Cos(a)), (float)(y + r * Math.Sin(a))); }

        static double Unit(double v) { return v < -1 ? -1 : v > 1 ? 1 : v; }

        // Metaball: tangent beziers, far side arc
        static bool Metaball(GraphicsPath path, float x1, float y1, float r1, float x2, float y2, float r2, float v)
        {
            double dx = x2 - x1, dy = y2 - y1, d = Math.Sqrt(dx * dx + dy * dy);
            if (d <= Math.Abs(r1 - r2) + 0.5) return false;
            double u1 = 0, u2 = 0;
            if (d < r1 + r2)
            {
                u1 = Math.Acos(Unit((r1 * r1 + d * d - r2 * r2) / (2 * r1 * d)));
                u2 = Math.Acos(Unit((r2 * r2 + d * d - r1 * r1) / (2 * r2 * d)));
            }
            double towards = Math.Atan2(dy, dx), spread = Math.Acos(Unit((r1 - r2) / d));
            double a1 = towards + u1 + (spread - u1) * v, a2 = towards - u1 - (spread - u1) * v;
            double a3 = towards + Math.PI - u2 - (Math.PI - u2 - spread) * v, a4 = towards - Math.PI + u2 + (Math.PI - u2 - spread) * v;
            PointF p1 = On(x1, y1, a1, r1), p2 = On(x1, y1, a2, r1), p3 = On(x2, y2, a3, r2), p4 = On(x2, y2, a4, r2);
            double gx = p3.X - p1.X, gy = p3.Y - p1.Y, total = r1 + r2;
            double k = Math.Min(v * 2.4, Math.Sqrt(gx * gx + gy * gy) / total) * Math.Min(1, d * 2 / total);
            PointF h1 = On(p1.X, p1.Y, a1 - Math.PI / 2, r1 * k), h2 = On(p2.X, p2.Y, a2 + Math.PI / 2, r1 * k);
            PointF h3 = On(p3.X, p3.Y, a3 + Math.PI / 2, r2 * k), h4 = On(p4.X, p4.Y, a4 - Math.PI / 2, r2 * k);
            path.StartFigure();
            path.AddBezier(p1, h1, h3, p3);
            // p3 round the far side to p4
            float start = (float)(a3 * 180 / Math.PI), sweep = (float)((a4 - a3) * 180 / Math.PI);
            while (sweep > 0) sweep -= 360;
            while (sweep <= -360) sweep += 360;
            path.AddArc(x2 - r2, y2 - r2, r2 * 2, r2 * 2, start, sweep);
            path.AddBezier(p4, h4, h2, p2);
            path.CloseFigure();
            return true;
        }

        void DrawContent(DateTime now, Tone tone, bool registerHits)
        {
            p.T = tone;
            TrackPress();
            // Clock set back: fade in now
            if (viewSinceUtc > now) viewSinceUtc = now;
            float t = (float)(now - viewSinceUtc).TotalSeconds;
            // New view follows 50 ms later
            if (!ReferenceEquals(tone, Ink.Flip)) DrawSnapshot(now);
            float inA = Ease.OutCubic((t - 0.05f) / 0.22f);
            float grow = Anim.Reduced || Kin(previous, current) ? 0 : 1 - Springs.Progress(t - 0.05f, 0.34f, 0.86f);
            DrawViewAt(current, inA, 1 + 0.04f * grow, registerHits && inA > 0.8f && grow < 0.15f, now);
            if (registerHits) DrawFocusRing();
            if (!registerHits || stage == null) return;
            // Tour ring waits for the view
            p.Alpha = Ease.OutCubic((t - 0.18f) / 0.24f);
            if (p.Alpha > 0.01f) DrawStageRing();
            p.Alpha = 1f;
        }

        // Same frame, only the words differ
        static bool Kin(View a, View b) { return (a == View.Media && b == View.Lyric) || (a == View.Lyric && b == View.Media); }

        void DrawViewAt(View v, float alpha, float zoom, bool registerHits, DateTime now)
        {
            if (alpha <= 0.01f) return;
            var st = g.Save();
            float w = shell.Width, h = shell.Height;
            g.TranslateTransform(shell.X, shell.Y);
            // Swiped toast follows the finger
            if (v == current && swipe.Value != 0) g.TranslateTransform(swipe.Value, 0);
            alpha *= SwipeFade(v);
            // Settles from 1.04 about the centre
            if (Math.Abs(zoom - 1) > 0.0005f)
            {
                g.TranslateTransform(w / 2, h / 2);
                g.ScaleTransform(zoom, zoom);
                g.TranslateTransform(-w / 2, -h / 2);
            }
            p.Alpha = alpha;
            originX = shell.X;
            originY = shell.Y;
            hitsOn = registerHits;
            try { DrawView(v, w, h, now); DrawToastClock(v, w, h); }
            finally
            {
                g.Restore(st);
                p.Alpha = 1f;
                hitsOn = false;
            }
        }

        void AddHit(RectangleF local, string id, Action act) { AddHit(local, id, act, null, null); }

        void AddHit(RectangleF local, string id, Action act, Action<float> drag, Action menu) { AddHit(local, id, act, drag, menu, null); }

        void AddHit(RectangleF local, string id, Action act, Action<float> drag, Action menu, Action dragEnd)
        {
            if (inSlot && fpsLog) Log.Write("live: hit " + id + " inside a live area is lost");
            // No pointer, no hits to allocate
            if (!hitsOn || !(pointerOver || keyboardMode || dragId != null || StageOn)) return;
            if (StageOn)
            {
                if (StageBlocks(local, id)) return;
                // Tabs still turn the page
                if (stage.Mock != null && !id.StartsWith("tab", StringComparison.Ordinal)) { act = stage.Mock; drag = null; menu = dragEnd = null; }
            }
            local.Offset(originX, originY + hitDy);
            Hit h;
            if (hitPool.Count > 0) { h = hitPool[hitPool.Count - 1]; hitPool.RemoveAt(hitPool.Count - 1); }
            else h = new Hit();
            hits.Add(h.Fill(local, id, act, drag, menu, dragEnd));
        }

        // Hits are reused frame to frame
        readonly List<Hit> hitPool = new List<Hit>();

        void ClearHits()
        {
            hitPool.AddRange(hits);
            hits.Clear();
            if (stage != null) stage.RingAt = RectangleF.Empty;
        }

        Hit HitById(string id)
        {
            if (id == null) return null;
            for (int i = hits.Count - 1; i >= 0; i--) if (hits[i].Id == id) return hits[i];
            return null;
        }

        static float Fraction(Hit h, PointF pt) { return Ease.Clamp01((pt.X - h.Rect.X) / Math.Max(1, h.Rect.Width)); }

        // Dragged slider; survives hit rebuilds
        string dragId;

        bool Hover(string id) { return hoverKey == id; }

        // Held down under the pointer
        bool Pressed(string id) { return pressKey == id && hoverKey == id; }

        // Input

        // Pill with 2 px grace, or the bubble
        bool InShape(PointF pt)
        {
            if (RectangleF.Inflate(shell, 2, 2).Contains(pt)) return true;
            return !bubbleRect.IsEmpty && bubbleRect.Contains(pt);
        }

        bool CanExpand() { return !islandOff && !hiddenByUser && !PrompterOn && !ConvertOn && !KirimShown() && approvals.Count == 0 && (toast == null || !toast.Interactive) && (!StageOn || stage.CanOpen); }

        // A toast opens where its story continues
        int ToastPage(bool hover)
        {
            if (toast == null) return DefaultPage(hover);
            if (toast.Page >= 0) return toast.Page;
            switch (toast.View)
            {
                case View.Track: return PageMusic;
                case View.Done: return PageAgents;
                case View.Notif: return PageMessages;
                case View.Deadline: return PageClass;
                case View.Volume:
                case View.Brightness:
                case View.AudioDevice:
                case View.Power:
                case View.Network:
                case View.Mic: return PageControl;
                case View.Pray:
                case View.Remind: return PageRemind;
                case View.Shot:
                case View.ShelfDrop: return PageShelf;
                case View.Otp: return PagePhone;
            }
            return DefaultPage(hover);
        }

        void Expand(int pg)
        {
            if (!CanExpand()) return;
            toast = null;
            toastTimer.Stop();
            expanded = true;
            homeScroll.Snap(0);
            PickDecor();
            StartBubbles(12);
            SetPage(pg, true);
            Kick();
        }

        // Later hits sit on top
        string HitAt(PointF pt)
        {
            int top = hits.FindLastIndex(h => h.Rect.Contains(pt));
            return top < 0 ? null : hits[top].Id;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            mouse = new PointF(e.X / scale, e.Y / scale);
            if (prompterSizing != 0) { SizePrompterTo(Control.MousePosition); return; }
            if (SwipeMove()) return;
            if (dragId != null)
            {
                var dh = HitById(dragId);
                if (dh != null && dh.Drag != null) dh.Drag(Fraction(dh, mouse));
                Kick();
                return;
            }
            if (ShelfDragCheck()) return;
            bool inside = InShape(mouse);
            if (current == View.Prompter) PrompterHover(mouse, inside);
            bool entered = inside && !pointerOver, left = !inside && pointerOver;
            if (left)
            {
                PointerLeave();
                return;
            }
            if (entered)
            {
                pointerOver = true;
                PauseToast();
                Kick();
                leaveTimer.Stop();
                if (!expanded)
                {
                    hoverTimer.Stop();
                    // Click mode opens from OnMouseUp
                    if (settings.Get("panel.open", "hover") != "click")
                    {
                        hoverTimer.Interval = Math.Max(150, Math.Min(800, settings.GetInt("panel.delay", 330)));
                        hoverTimer.Start();
                    }
                    ReadyPanel();
                }
            }
            string id = inside ? HitAt(mouse) : null;
            // Redraw only when the hovered control changes
            if (id != hoverKey) { hoverKey = id; Kick(); if (expanded) TabHoverCheck(id); PointerShape(id); }
            if (inside) PaneLight();
        }

        // Hand over what acts; prompter edges set their own
        void PointerShape(string id)
        {
            if (current == View.Prompter) return;
            var h = id != null ? HitById(id) : null;
            var want = h != null && ((h.Act != null && h.Act != noAct) || h.Drag != null) ? Cursors.Hand : Cursors.Default;
            if (Cursor != want) Cursor = want;
        }

        void PointerLeave()
        {
            // Dragging slider or file: stay open
            if (dragId != null || draggingOut) return;
            if (prompterSizing != 0) return;
            pointerOver = false;
            shellDown = false;
            if (pane != null) pane.Dim();
            ResumeToast();
            PointerShape(null);
            hoverTimer.Stop();
            Rearm(leaveTimer);
            hoverKey = null;
            Kick();
            PrompterHover(mouse, false);
        }

        static void Rearm(WinTimer t)
        {
            t.Enabled = false;
            t.Enabled = true;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (pointerOver) PointerLeave();
        }

        // Capture lost mid-resize: keep what's there
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (prompterSizing != 0 && !Capture) EndPrompterSize();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                var pt = new PointF(e.X / scale, e.Y / scale);
                if (current == View.Prompter && PrompterGrab(pt, Control.MousePosition)) return;
                pressKey = HitAt(pt);
                if (pressKey != null) hoverTimer.Stop();
                SwipeDown(pt);
                var h = HitById(pressKey);
                if (h != null && h.Drag != null) { dragId = pressKey; Capture = true; h.Drag(Fraction(h, pt)); }
                // Bare pill or a pill-wide hit
                shellDown = InShape(pt) && (h == null || h.Rect.Width >= shell.Width * 0.9f);
                Kick();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            shellDown = false;
            var pt = new PointF(e.X / scale, e.Y / scale);
            if (prompterSizing != 0)
            {
                EndPrompterSize();
                Capture = false;
                if (!InShape(pt)) PointerLeave();
                return;
            }
            if (SwipeUp()) return;
            if (dragId != null)
            {
                var dh = HitById(dragId);
                if (dh != null && dh.DragEnd != null) dh.DragEnd();
                dragId = null;
                Capture = false;
                pressKey = null;
                Kick();
                return;
            }
            if (e.Button == MouseButtons.Right)
            {
                var mh = HitById(HitAt(pt));
                if (mh != null && mh.Menu != null) { mh.Menu(); return; }
                MenuGuard.Watch(menu);
                menu.Show(Cursor.Position);
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            string id = HitAt(pt);
            // Click: released on what was pressed
            if (id != null && id == pressKey) { hoverTimer.Stop(); RunHit(hits.Find(h => h.Id == id)); }
            else if (id == null && current == View.Prompter && InShape(pt)) TogglePrompter();
            else if (id == null && !expanded && InShape(pt) && CanExpand())
            {
                hoverTimer.Stop();
                bool onBubble = !bubbleRect.IsEmpty && bubbleRect.Contains(pt);
                if (onBubble && BubbleKind() == View.Task) ShowTasks();
                else if (onBubble && BubbleKind() == View.Timer) Expand(PageControl);
                else Expand(onBubble && BubbleKind() == View.Agent ? PageAgents : ToastPage(false));
            }
            // Let go elsewhere: hovering counts again
            else if (pressKey != null && pointerOver && !expanded && settings.Get("panel.open", "hover") != "click") Rearm(hoverTimer);
            pressKey = null;
            Kick();
        }

        void RunHit(Hit h)
        {
            try { h.Act(); }
            catch (Exception ex) { Log.Write("action " + h.Id + ": " + ex.Message); }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (StageOn && !stage.Wheel) return;
            if (current == View.Prompter) { ScrollPrompter(e.Delta); return; }
            if (current == View.Approve && ScrollApproval(e.Delta)) return;
            // Open panel: wheel changes tabs, lists scroll
            if (expanded)
            {
                bool overTabs = mouse.Y - shell.Y < PanelTop - 2;
                if (overTabs || !ScrollPanel(e.Delta)) WheelTab(-e.Delta);
                return;
            }
            if (current == View.Approve) return;
            // Each notch: 4% volume
            float notches = e.Delta / 120f;
            vol = Ease.Clamp01(vol + notches * 0.04f);
            volume.Set(vol);
            volBar.Target = vol;
        }

        bool Docked { get { return settings.GetBool("dock", true); } }

        // Hide on demand; permission cards still show
        const int HideHotkey = 1;
        bool hiddenByUser;

        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint vk);


        void ToggleHidden()
        {
            if (islandOff) return;
            hiddenByUser = !hiddenByUser;
            if (hiddenByUser) expanded = false;
            if (hiddenByUser && dockWin != null) dockWin.GiveFocus();
            if (dockWin != null) dockWin.FollowHidden();
            // Hidden island can't say how to return, so the tray does
            if (hiddenByUser && tray != null)
            {
                tray.ShowBalloonTip(5000, Lang.T("Island disembunyikan"), HotkeyText(HideHotkey).Length > 0 ? Lang.F("Klik ikon Tepi di tray atau tekan {0} untuk memunculkannya lagi.", HotkeyText(HideHotkey)) : Lang.T("Klik ikon Tepi di tray untuk memunculkannya lagi."), ToolTipIcon.None);
            }
            Kick();
        }

        // Toasts

        // Waiting behind a reminder, shown after
        readonly List<Toast> heldToasts = new List<Toast>();

        static bool IsReminder(View v) { return v == View.Remind || v == View.Pray; }

        // Passing feedback is dropped, news waits
        static bool Fleeting(View v) { return v == View.Volume || v == View.Brightness || v == View.Locks || v == View.Mic || v == View.Track || v == View.AudioDevice || v == View.Network || v == View.Privacy; }

        Toast ShowToast(View v, double seconds, int priority, bool interactive, bool force = false)
        {
            Toast kept;
            if (stage != null && StageToast(v, seconds, priority, interactive, out kept)) return kept;
            if (toast != null && toast.Hold && !IsReminder(v))
            {
                if (Fleeting(v)) return null;
                var w = new Toast { View = v, Priority = priority, Interactive = interactive, Seconds = seconds };
                heldToasts.RemoveAll(h => h.View == v);
                heldToasts.Add(w);
                return w;
            }
            if (toast != null && priority < toast.Priority) return null;
            if (Hushed(v, priority)) return null;
            if (islandOff && !OffShows(v)) return ToDock(v, seconds, priority, interactive);
            // Retracted: quiet news stays in the sliver
            if (MiniOn() && !MiniLets(v, priority)) return null;
            // Open panel yields to urgent ones only
            if (expanded && !force)
            {
                if (priority >= 3) expanded = false;
                else return null;
            }
            bool same = toast != null && toast.View == v;
            if (!same)
            {
                toast = new Toast { ShownUtc = DateTime.UtcNow };
                // Arrival dip
                if (!Anim.Reduced) topGap.Velocity += 70;
            }
            else if (current == v && !Anim.Reduced && (v == View.Notif || v == View.Track || v == View.Info || v == View.Done))
            {
                // New words in the same toast: crossfade
                snapWanted = true;
                previous = v;
                viewSinceUtc = DateTime.UtcNow;
                topGap.Velocity += 35;
            }
            var t = toast;
            t.View = v;
            t.Priority = priority;
            t.Interactive = interactive;
            t.Seconds = seconds;
            // Callers set it again after
            t.Page = -1;
            if (!same) EyesToast(v, t);
            ResetSwipe();
            ArmToast(seconds * 1000);
            Kick();
            // Text is filled after: size again
            Post(Kick);
            return t;
        }

        // Senyap: only what can't wait
        // Calls hold the same quiet news
        bool Hushed(View v, int priority) { return priority < 3 && (v == View.Notif || v == View.Track || v == View.Network || v == View.Privacy || v == View.Remind || v == View.Download || v == View.Info || v == View.Done) && (Quiet || MeetingOn || ExceptQuieted() || FocusHold); }

        // Notices that pass Senyap, like timers
        void ShowNotice(char glyph, string title, string detail)
        {
            var t = ShowToast(View.Info, 3.2, 3, false, true);
            if (t == null) return;
            EyesReact(EyeMood.Happy, 0);
            t.Glyph = glyph;
            t.Title = title;
            t.Detail = detail;
        }

        // Follows the message switch and quiet mode
        bool FlashNotice(string title, string detail)
        {
            if (!NotifOn) return false;
            var t = ShowToast(View.Info, 3.2, 1, false);
            if (t == null) return false;
            t.Glyph = '\uE8BD';
            t.Kind = 0;
            t.Title = title;
            t.Detail = detail;
            return true;
        }

        void ShowInfo(char glyph, string title, string detail, bool force = false) { ShowKind(0, glyph, title, detail, force); }
        void ShowOk(char glyph, string title, string detail, bool force = false) { ShowKind(1, glyph, title, detail, force); }
        void ShowWarn(char glyph, string title, string detail, bool force = false) { ShowKind(2, glyph, title, detail, force); }
        void ShowFail(char glyph, string title, string detail, bool force = false) { ShowKind(3, glyph, title, detail, force); }

        const char IcoCheck = '\uE73E';

        void ShowKind(int kind, char glyph, string title, string detail, bool force)
        {
            // Failures stay a little longer to be read
            var t = ShowToast(View.Info, kind == 3 ? 4 : 2.8, kind == 3 ? 2 : 1, false, force);
            if (t == null) return;
            t.Glyph = glyph != '\0' ? glyph : kind == 1 ? IcoCheck : kind >= 2 ? IcoAlert : '\0';
            t.Kind = kind;
            t.Title = title;
            t.Detail = detail;
        }

        void DismissToast()
        {
            toastTimer.Stop();
            ResetSwipe();
            bool held = toast != null && toast.Hold;
            toast = null;
            if (held) StopRemind();
            ReleaseHeld();
            Kick();
        }

        // Next waiting toast, in arrival order
        void ReleaseHeld()
        {
            if (heldToasts.Count == 0) return;
            var t = heldToasts[0];
            heldToasts.RemoveAt(0);
            t.ShownUtc = DateTime.UtcNow;
            toast = t;
            EyesToast(t.View, t);
            ArmToast(t.Seconds * 1000);
            Post(Kick);
        }

        // System

        void CheckFullscreen()
        {
            bool fs = Native.IsFullscreenOn(monitorHandle) || ExceptHidden();
            if (!fs && onScreen) KeepOnTop();
            if (fs != fullscreen)
            {
                fullscreen = fs;
                // Fullscreen app closes the panel
                if (fs) expanded = false;
                SyncLyricWin();
                Kick();
            }
        }

        void ClockTick()
        {
            clockTimer.Interval = Math.Max(200, 1000 - DateTime.Now.Millisecond + 20);
            var nowUtc = DateTime.UtcNow;
            string hm = Fmt.Clock(DateTime.Now);
            bool minute = hm != clockRoller.Value;
            clockRoller.Set(hm);
            // The clock rolls only where it shows
            bool redraw = minute && current == View.Idle && (!IdleEyes || SlotsTimed());
            redraw |= LifeTick(minute);
            redraw |= NetSlotTick();
            CornersTick();
            HotCornersTick();
            TickTerima();
            TickKirim();
            AutoDarkTick();
            IdleScreenTick();
            // Running timers tick in their live areas
            TimerTick(nowUtc);
            TickRapat();
            TickOneShots();
            // Borderless switches raise no event
            if (Native.IsFullscreenOn(monitorHandle) != fullscreen) CheckFullscreen();
            redraw |= EdgeTick();
            redraw |= RemindTick(nowUtc);
            RemindSoundTick();
            ThemeTick(nowUtc);
            MemoryWatch();
            ProfTick();
            MiniClock();
            // Panel texts change by the minute
            if (redraw || (expanded && minute) || DesiredView() != current) Kick();
        }

        bool unplugWarned;

        // Low battery steps that warn once each
        static readonly int[] LowMarks = { 20, 10, 5 };

        static bool CrossedLow(int before, int now)
        {
            foreach (int mark in LowMarks)
                if (before > mark && now <= mark) return true;
            return false;
        }

        void ReadPower()
        {
            bool hb, ac;
            int level;
            Native.ReadPower(out hb, out ac, out level);
            // First reading sets the baseline only
            bool baseline = !powerKnown, acChanged = ac != onAc;
            int prev = battery;
            powerKnown = true;
            hasBattery = hb;
            onAc = ac;
            battery = level;
            FollowPower();
            if (baseline || !hb) return;
            if (!ac) unplugWarned = false;
            // Battery care: unplug at the chosen level
            int unplugAt = settings.GetInt("battery.unplug", 0);
            bool enough = ac && !acChanged && unplugAt > 0 && level >= unplugAt && prev < unplugAt && !unplugWarned;
            Toast t = null;
            if (acChanged) t = ShowToast(View.Power, 3.2, 2, false);
            else if (enough) { unplugWarned = true; t = ShowToast(View.Power, 6, 2, false); }
            else if (ac && level >= 100 && prev < 100) t = ShowToast(View.Power, 4, 2, false);
            else if (!ac && CrossedLow(prev, level)) t = ShowToast(View.Power, 5, 2, false);
            if (t != null)
            {
                t.Flag = ac;
                t.Data = acChanged ? (ac ? "plug" : "unplug") : enough ? "enough" : ac ? "full" : "low";
                batteryFill.Snap(0);
                batteryFill.Target = battery / 100f;
            }
            Kick();
        }

        // Tray

        void BuildTray()
        {
            // Rebuilt when the language changes
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
            if (menu != null) menu.Dispose();
            if (trayIcon != null) trayIcon.Dispose();
            menu = new ContextMenuStrip { ShowCheckMargin = true, ShowImageMargin = false };
            MenuLook.Apply(menu);
            Lang.LoadPanduan();
            var title = new ToolStripMenuItem("Tepi") { Enabled = false };
            var kuliaItem = new ToolStripMenuItem("Kulia");
            var hookItem = new ToolStripMenuItem(Lang.T("Hubungkan agen"));
            var dataItem = new ToolStripMenuItem(Lang.T("Buka folder data"), null, delegate
            {
                try { Process.Start("explorer.exe", "\"" + Settings.Dir + "\""); } catch (Exception ex) { Log.Write("open dir: " + ex.Message); }
            });
            var updateItem = new ToolStripMenuItem(Lang.T("Perbarui"), null, delegate { InstallUpdate(); }) { Visible = false };
            var hideItem = new ToolStripMenuItem(Lang.T("Sembunyikan island"), null, delegate { ToggleHidden(); }) { ShortcutKeyDisplayString = HotkeyText(HideHotkey) };
            var keysItem = new ToolStripMenuItem(Lang.T("Navigasi keyboard"), null, delegate { EnterKeyboard(); }) { ShortcutKeyDisplayString = HotkeyText(KeysHotkey) };
            var miniItem = new ToolStripMenuItem(Lang.T("Mini"), null, delegate { ToggleMini(); }) { ShortcutKeyDisplayString = HotkeyText(MiniHotkey) };
            var prompterItem = new ToolStripMenuItem(Lang.T("Teleprompter"), null, delegate { if (!PrompterOn) OpenPrompter(); });
            var lyricWinItem = new ToolStripMenuItem(Lang.T("Jendela lirik"), null, delegate { ToggleLyricWin(); });
            var barItem = new ToolStripMenuItem(Lang.T("Bar atas"), null, delegate { SetDesk(!TopBarOn); });
            var islandItem = new ToolStripMenuItem(Lang.T("Island"), null, delegate { SetIslandOn(islandOff); });
            var focusItem = new ToolStripMenuItem(Lang.T("Timer"));
            var noteItem = new ToolStripMenuItem(Lang.T("Catatan kilat"), null, delegate { OpenNote(); }) { ShortcutKeyDisplayString = HotkeyText(NoteHotkey) };
            var rapatItem = new ToolStripMenuItem(Lang.T("Rekam rapat"), null, delegate { ToggleRapat(); });
            var suruhItem = new ToolStripMenuItem(Lang.T("Suruh Tepi…"), null, delegate { BeginInvoke(new Action(OpenSuruh)); });
            var mirrorItem = new ToolStripMenuItem(Lang.T("Cermin kamera"), null, delegate { ToggleMirror(); }) { ShortcutKeyDisplayString = HotkeyText(MirrorHotkey) };
            var pickerItem = new ToolStripMenuItem(Lang.T("Ambil warna"), null, delegate { BeginInvoke(new Action(OpenPicker)); });
            var screenTextItem = new ToolStripMenuItem(Lang.T("Salin teks dari layar"), null, delegate { BeginInvoke(new Action(ReadScreenText)); });
            var askItem = new ToolStripMenuItem(Lang.T("Tunjuk lalu tanya"), null, delegate { BeginInvoke(new Action(AskScreen)); });
            var exit = new ToolStripMenuItem(Lang.T("Keluar"), null, delegate { Close(); });
            var prefsItem = new ToolStripMenuItem(Lang.T("Pengaturan…"), null, delegate { OpenPrefs(); });
            var guideItem = new ToolStripMenuItem(Lang.T("Panduan"), null, delegate { OpenPrefs("panduan"); });
            menu.Items.AddRange(new ToolStripItem[] { title, new ToolStripSeparator(), updateItem, miniItem, hideItem, keysItem, focusItem, noteItem, suruhItem, rapatItem, mirrorItem, TerimaTrayItem(), pickerItem, screenTextItem, askItem });
            menu.Items.AddRange(CaptureMenu());
            menu.Items.AddRange(new ToolStripItem[] { prompterItem, lyricWinItem, islandItem, barItem, hookItem, kuliaItem, new ToolStripSeparator(), prefsItem, guideItem, dataItem, exit });
            menu.Opening += delegate
            {
                // Style submenus after they're rebuilt
                BeginInvoke(new Action(delegate { MenuLook.Apply(menu); }));
                // Shortcuts may have been remapped
                hideItem.ShortcutKeyDisplayString = HotkeyText(HideHotkey);
                keysItem.ShortcutKeyDisplayString = HotkeyText(KeysHotkey);
                miniItem.ShortcutKeyDisplayString = HotkeyText(MiniHotkey);
                noteItem.ShortcutKeyDisplayString = HotkeyText(NoteHotkey);
                rapatItem.Text = RapatOn ? Lang.T("Hentikan rekaman rapat") : Lang.T("Rekam rapat");
                rapatItem.Enabled = !rapatWriting;
                rapatItem.ShortcutKeyDisplayString = HotkeyText(RapatHotkey);
                suruhItem.ShortcutKeyDisplayString = HotkeyText(SuruhHotkey);
                mirrorItem.ShortcutKeyDisplayString = HotkeyText(MirrorHotkey);
                pickerItem.ShortcutKeyDisplayString = HotkeyText(PickerHotkey);
                screenTextItem.ShortcutKeyDisplayString = HotkeyText(ScreenTextHotkey);
                askItem.ShortcutKeyDisplayString = HotkeyText(AskHotkey);
                SyncCaptureMenu();
                hideItem.Checked = hiddenByUser;
                miniItem.Checked = MiniWanted();
                // Island off: its own items rest
                hideItem.Enabled = miniItem.Enabled = keysItem.Enabled = !islandOff;
                islandItem.Checked = !islandOff;
                prompterItem.Checked = PrompterOn;
                lyricWinItem.Checked = LyricWinWanted;
                barItem.Checked = TopBarOn;
                // Running script: controls live here
                prompterItem.DropDownItems.Clear();
                if (PrompterOn)
                    prompterItem.DropDownItems.AddRange(new ToolStripItem[]
                    {
                        new ToolStripMenuItem(Lang.T(prompterPaused ? "Lanjutkan" : "Jeda"), null, delegate { TogglePrompter(); }) { ShortcutKeyDisplayString = HotkeyText(PrompterHotkey) },
                        new ToolStripMenuItem(Lang.T("Ulang dari awal"), null, delegate { RestartPrompter(); }) { ShortcutKeyDisplayString = HotkeyText(PrompterRestart) },
                        new ToolStripMenuItem(Lang.T("Mundur 5 detik"), null, delegate { SeekPrompter(-5); }) { ShortcutKeyDisplayString = HotkeyText(PrompterBack) },
                        new ToolStripMenuItem(Lang.T("Maju 5 detik"), null, delegate { SeekPrompter(5); }) { ShortcutKeyDisplayString = HotkeyText(PrompterAhead) },
                        new ToolStripMenuItem(Lang.T("Atur…"), null, delegate { BeginInvoke(new Action(OpenPrompter)); }) { ShortcutKeyDisplayString = HotkeyText(PrompterSetupKey) },
                        new ToolStripMenuItem(Lang.T("Lebih cepat"), null, delegate { NudgeSpeed(1); }) { ShortcutKeyDisplayString = HotkeyText(PrompterFaster) },
                        new ToolStripMenuItem(Lang.T("Lebih lambat"), null, delegate { NudgeSpeed(-1); }) { ShortcutKeyDisplayString = HotkeyText(PrompterSlower) },
                        new ToolStripSeparator(),
                        new ToolStripMenuItem(Lang.T("Hentikan"), null, delegate { StopPrompter(); }) { ShortcutKeyDisplayString = HotkeyText(PrompterStop) },
                    });
                FillFocusMenu(focusItem);
                updateItem.Visible = newVersion != null;
                if (newVersion != null) updateItem.Text = newRebuild && newAsset != null ? Lang.T("Perbarui Tepi") : Lang.F(newAsset != null ? Lang.T("Perbarui ke Tepi {0}") : Lang.T("Unduh Tepi {0}"), newVersion);
                CheckLinks();
                hookItem.DropDownItems.Clear();
                hookItem.DropDownItems.Add(new ToolStripMenuItem("Claude Code" + (hookProfiles > 0 ? "" : Lang.T(" · tidak ditemukan")), null, delegate { ToggleHooks(); })
                {
                    Checked = hooksOn,
                    Enabled = hookProfiles > 0
                });
                foreach (var agentId in AgentSetup.Ids)
                {
                    string id = agentId;
                    bool present = AgentSetup.Present(id);
                    hookItem.DropDownItems.Add(new ToolStripMenuItem(AgentSetup.Label(id) + (present ? "" : Lang.T(" · tidak ditemukan")), null, delegate { ToggleAgent(id); })
                    {
                        Checked = present && linked.Contains(AgentSetup.Label(id)),
                        Enabled = present
                    });
                }
                kuliaItem.DropDownItems.Clear();
                if (kulia != null && kulia.SignedIn)
                {
                    kuliaItem.DropDownItems.Add(new ToolStripMenuItem(Lang.T("Masuk sebagai ") + kulia.Email) { Enabled = false });
                    kuliaItem.DropDownItems.Add(Lang.T("Perbarui tugas"), null, delegate { RefreshTasks(true); });
                    kuliaItem.DropDownItems.Add(Lang.T("Keluar dari Kulia"), null, delegate { SignOutKulia(); });
                }
                else kuliaItem.DropDownItems.Add(Lang.T("Masuk ke Kulia…"), null, delegate { OpenLogin(); });
            };
            menu.Items.Insert(menu.Items.IndexOf(pickerItem), KirimTrayItem());
            trayIcon = MakeTrayIcon();
            KitWindow.AppIcon = AppMark() ?? trayIcon;
            tray = new NotifyIcon { Icon = trayIcon, Text = "Tepi", ContextMenuStrip = menu, Visible = true };
            tray.MouseClick += (s, e) => { if (e.Button != MouseButtons.Left) return; if (islandOff) OpenPrefs(); else if (hiddenByUser) ToggleHidden(); else Expand(DefaultPage(false)); };
        }



        // Rebuilt each time the menu opens
        void FillFocusMenu(ToolStripMenuItem focusItem)
        {
            focusItem.DropDownItems.Clear();
            focusItem.Checked = TimerOn;
            foreach (var m in new[] { 25, 50 })
            {
                int minutes = m;
                focusItem.DropDownItems.Add(new ToolStripMenuItem(Lang.T("Fokus ") + minutes + Lang.T(" menit"), null, delegate { StartTimer(TimerKind.Focus, minutes); }));
            }
            focusItem.DropDownItems.Add(new ToolStripSeparator());
            foreach (var m in new[] { 5, 10, 15 })
            {
                int minutes = m;
                focusItem.DropDownItems.Add(new ToolStripMenuItem(Lang.F("Timer {0} menit", minutes), null, delegate { StartTimer(TimerKind.Countdown, minutes); }));
            }
            focusItem.DropDownItems.Add(new ToolStripMenuItem(Lang.T("Stopwatch"), null, delegate { StartTimer(TimerKind.Stopwatch, 0); }));
            var sleep = new ToolStripMenuItem(Lang.T("Timer tidur"));
            FillSleepMenu(sleep.DropDownItems);
            focusItem.DropDownItems.Add(sleep);

            focusItem.DropDownItems.Add(new ToolStripSeparator());
            focusItem.DropDownItems.Add(new ToolStripMenuItem(timerPaused ? Lang.T("Lanjutkan") : Lang.T("Jeda"), null, delegate { ToggleTimerPause(); }) { Enabled = TimerOn });
            focusItem.DropDownItems.Add(new ToolStripMenuItem(Lang.T("Hentikan"), null, delegate { StopTimer(); }) { Enabled = TimerOn });
        }

        // Placeholder mark: the island's own pill shape
        // Tepi's mark at every size: window icons, taskbar, Alt+Tab
        static Icon AppMark()
        {
            try
            {
                using (var s = typeof(Island).Assembly.GetManifestResourceStream("Tepi.ico"))
                    return s != null ? new Icon(s) : null;
            }
            catch (Exception ex) { Log.Write("app icon: " + ex.Message); return null; }
        }

        // Black pill, light rim, white dot
        static Icon MakeTrayIcon()
        {
            using (var art = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            {
                using (var gr = Graphics.FromImage(art))
                using (var outline = Ink.Round(new RectangleF(2.5f, 9.5f, 27, 13), 6.5f))
                using (var rim = new Pen(Color.FromArgb(255, 235, 235, 235), 1.4f))
                {
                    gr.SmoothingMode = SmoothingMode.AntiAlias;
                    gr.FillPath(Brushes.Black, outline);
                    gr.DrawPath(rim, outline);
                    gr.FillEllipse(Brushes.White, 20f, 13f, 6, 6);
                }
                return IconFile.From(art);
            }
        }
    }
}
