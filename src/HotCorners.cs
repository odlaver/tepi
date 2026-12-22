using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tepi
{
    // Corner dwell: arm, wait, fire once until left
    sealed class CornerArm
    {
        public const int Armed = 0, Dwelling = 1, Fired = 2;
        public int State;
        public DateTime Since;
        public int DelayMs = 300;

        // Pointer moved on the sensor; true starts the wait
        public bool Move(DateTime now, bool blocked)
        {
            if (State == Fired) return false;
            if (blocked) { State = Armed; return false; }
            if (State == Dwelling) return false;
            State = Dwelling;
            Since = now;
            return true;
        }

        // Wait over: 0 fires, above 0 waits more, -1 nothing
        public int Due(DateTime now, bool blocked, bool inside)
        {
            if (State != Dwelling) return -1;
            if (blocked || !inside) { State = Armed; return -1; }
            int left = DelayMs - (int)(now - Since).TotalMilliseconds;
            if (left > 10) return left;
            State = Fired;
            return 0;
        }

        public void Leave() { State = Armed; }
    }

    partial class Island
    {
        readonly List<CornerSensor> hotSensors = new List<CornerSensor>();
        bool hotHidden;
        int hotTick;

        static readonly string[] CornerKeys = { "corners.tl", "corners.tr", "corners.bl", "corners.br" };
        static readonly string[] CornerTitles = { "Pojok kiri atas", "Pojok kanan atas", "Pojok kiri bawah", "Pojok kanan bawah" };
        static readonly string[] CornerActs = { "", "start", "spot", "desktop", "mini" };
        static readonly string[] CornerNames = { "Tidak ada", "Tepi Start", "Kapsul cari", "Tampilkan desktop", "Mini" };

        bool HotCornersOn { get { return settings.GetBool("corners.on", false); } }

        int CornerDelay { get { return Math.Max(100, Math.Min(1000, settings.GetInt("corners.delay", 300))); } }

        void SetHotCorner(string key, string value)
        {
            settings.Set(key, value);
            settings.Save();
            ApplyHotCorners();
        }

        // Sensors only on corners with an action
        void ApplyHotCorners()
        {
            foreach (var s in hotSensors) s.Close();
            hotSensors.Clear();
            if (!HotCornersOn) return;
            var screens = Screen.AllScreens;
            var all = new Rectangle[screens.Length];
            for (int i = 0; i < screens.Length; i++) all[i] = screens[i].Bounds;
            foreach (var b in all)
                for (int which = 0; which < 4; which++)
                {
                    if (settings.Get(CornerKeys[which], "").Length == 0) continue;
                    var at = CornerPixel(b, which);
                    if (!RealCorner(all, at, which)) continue;
                    var s = new CornerSensor(this, at, which, CornerDelay);
                    s.Show();
                    if (fullscreen) s.Hide();
                    hotSensors.Add(s);
                }
            hotHidden = fullscreen;
        }

        internal static Point CornerPixel(Rectangle b, int which)
        {
            return new Point(which % 2 == 0 ? b.Left : b.Right - 1, which < 2 ? b.Top : b.Bottom - 1);
        }

        // Cursor stops here: no screen beyond either edge
        internal static bool RealCorner(Rectangle[] screens, Point at, int which)
        {
            int dx = which % 2 == 0 ? -1 : 1, dy = which < 2 ? -1 : 1;
            foreach (var r in screens)
                if (r.Contains(at.X + dx, at.Y) || r.Contains(at.X, at.Y + dy) || r.Contains(at.X + dx, at.Y + dy)) return false;
            return true;
        }

        // Shared tick: fullscreen hides, topmost kept
        void HotCornersTick()
        {
            if (hotSensors.Count == 0) return;
            if (fullscreen != hotHidden)
            {
                hotHidden = fullscreen;
                foreach (var s in hotSensors) if (hotHidden) s.Hide(); else s.Show();
            }
            if (++hotTick % 3 == 0 && !hotHidden) foreach (var s in hotSensors) s.KeepTop();
        }

        void CornerFire(int which)
        {
            string act = settings.Get(CornerKeys[which], "");
            if (act == "start")
            {
                if (dockWin != null) dockWin.CornerStart();
                else ShowWarn((char)0xE721, Lang.T("Tepi Start butuh Dock"), Lang.T("Nyalakan di Pengaturan › Dock"));
            }
            else if (act == "spot") OpenSpot();
            else if (act == "desktop") DockWindow.CornerDesktop();
            else if (act == "mini") ToggleMini();
        }

        sealed partial class DockWindow
        {
            public void CornerStart()
            {
                if (keyMode) ExitKeys(false);
                ToggleSheet("start");
            }

            public static void CornerDesktop() { ShowDesktop(); }
        }

        // 1 px, almost transparent: the pointer finds it
        sealed class CornerSensor : Form
        {
            readonly Island isle;
            readonly Point at;
            readonly int which;
            readonly CornerArm arm = new CornerArm();
            Timer dwell, back;

            [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);

            public CornerSensor(Island isle, Point at, int which, int delay)
            {
                this.isle = isle;
                this.at = at;
                this.which = which;
                arm.DelayMs = delay;
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                AutoScaleMode = AutoScaleMode.None;
                BackColor = Color.Black;
                Text = "";
                Bounds = new Rectangle(at.X, at.Y, 1, 1);
            }

            protected override bool ShowWithoutActivation { get { return true; } }

            protected override CreateParams CreateParams
            {
                get
                {
                    var cp = base.CreateParams;
                    cp.Style = Native.WS_POPUP;
                    cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST;
                    return cp;
                }
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                // Alpha 1: invisible, still hit-tested
                SetLayeredWindowAttributes(Handle, 0, 1, 2);
            }

            public void KeepTop() { if (IsHandleCreated && Visible) Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE); }

            bool Blocked()
            {
                if (Control.MouseButtons != MouseButtons.None) return true;
                return Native.IsFullscreenOn(Native.MonitorFromPoint(new Native.POINT(at.X, at.Y), 2));
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                if (!arm.Move(DateTime.UtcNow, Blocked())) return;
                Wait(arm.DelayMs);
            }

            void Wait(int ms)
            {
                if (dwell == null)
                {
                    dwell = new Timer();
                    dwell.Tick += delegate { dwell.Stop(); Fire(); };
                }
                dwell.Stop();
                dwell.Interval = Math.Max(10, ms);
                dwell.Start();
            }

            void Fire()
            {
                int r = arm.Due(DateTime.UtcNow, Blocked(), Control.MousePosition == at);
                if (r > 0) Wait(r);
                else if (r == 0) isle.CornerFire(which);
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                arm.Leave();
                if (dwell != null) dwell.Stop();
            }

            // A click at the very corner: step aside briefly
            protected override void WndProc(ref Message m)
            {
                if (m.Msg == Native.WM_MOUSEACTIVATE) { m.Result = (IntPtr)Native.MA_NOACTIVATE; return; }
                if (m.Msg == 0x201 || m.Msg == 0x204 || m.Msg == 0x207)
                {
                    arm.Leave();
                    if (dwell != null) dwell.Stop();
                    Hide();
                    if (back == null)
                    {
                        back = new Timer { Interval = 1500 };
                        back.Tick += delegate { back.Stop(); if (!isle.hotHidden) { Show(); KeepTop(); } };
                    }
                    back.Stop();
                    back.Start();
                    return;
                }
                base.WndProc(ref m);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    if (dwell != null) dwell.Dispose();
                    if (back != null) back.Dispose();
                }
                base.Dispose(disposing);
            }
        }

        partial class PrefsWindow
        {
            // Dock page, beside the rounded corners
            void HotCornerRows(Action<KitRow> add, Action<KitRow> late)
            {
                bool on = settings.GetBool("corners.on", false);
                var row = Row(Lang.T("Sudut aktif"), Lang.T("Kursor yang didorong ke pojok layar menjalankan aksi pilihan"),
                    Switch("corners.on", false, v => { settings.Set("corners.on", v); settings.Save(); island.ApplyHotCorners(); Relayout(); }));
                row.Glyph = (char)0xE7F4;
                add(row);
                if (!on) { add(Turunan("Pojok kiri atas", "Pojok kanan atas", "Pojok kiri bawah", "Pojok kanan bawah", "Jeda sudut")); return; }
                var names = Array.ConvertAll(CornerNames, n => Lang.T(n));
                for (int i = 0; i < 4; i++)
                {
                    string key = CornerKeys[i];
                    var pick = Popup(names, Math.Max(0, Array.IndexOf(CornerActs, settings.Get(key, ""))), k => island.SetHotCorner(key, CornerActs[k]));
                    var r = Row(Lang.T(CornerTitles[i]), i == 0 ? Lang.T("Tepi Start dan kapsul cari butuh Dock") : i == 1 ? Lang.T("Klik tepat di titik pojok tertahan sekali, misalnya tombol tutup") : null, pick);
                    r.Glyph = (char)0xE7F4;
                    add(r);
                }
                var delay = Slider(100, 1000, 50, settings.GetInt("corners.delay", 300), v => v + " ms", v => { settings.Set("corners.delay", v); settings.Save(); island.ApplyHotCorners(); });
                var dr = Row(Lang.T("Jeda sudut"), Lang.T("Lama kursor diam di pojok sebelum aksi jalan"), delay);
                dr.Glyph = (char)0xE916;
                late(dr);
            }
        }
    }
}
