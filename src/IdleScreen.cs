using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tepi
{
    // Calm screen while the laptop sits idle: clock, date, the song and its line
    partial class Island
    {
        IdleScreen idleScreen;
        int idleCheck;

        bool IdleScreenOn { get { return settings.GetBool("idle.screen", false); } }
        int IdleScreenMinutes { get { return Math.Max(1, Math.Min(60, settings.GetInt("idle.screen.min", 5))); } }

        [DllImport("powrprof.dll")] static extern uint CallNtPowerInformation(int level, IntPtr input, uint inputLen, out uint output, uint outputLen);

        // A video player asks the screen to stay on
        static bool DisplayHeld()
        {
            uint state;
            return CallNtPowerInformation(16, IntPtr.Zero, 0, out state, 4) == 0 && (state & 0x2) != 0;
        }

        // Every 5 s, only while the setting is on
        void IdleScreenTick()
        {
            if (!IdleScreenOn || ++idleCheck % 5 != 0) return;
            if (idleScreen != null && !idleScreen.IsDisposed) return;
            if (fullscreen || dormant || PrivacyOn || RapatOn || DisplayHeld()) return;
            if (IdleSeconds() < IdleScreenMinutes * 60) return;
            ShowIdleScreen();
        }

        void ShowIdleScreen()
        {
            idleScreen = new IdleScreen(this, Screen.FromRectangle(monitorPx).Bounds);
            idleScreen.Show();
        }

        sealed class IdleScreen : Form
        {
            readonly Island isle;
            readonly Rectangle mon;
            readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer { Interval = 200 };
            readonly float k;
            Bitmap back;
            uint inputAt;
            string drawnSig = "";
            double fade;
            // Checks that ignore the opening click
            int settle;

            public void Settle() { settle = 6; }

            [StructLayout(LayoutKind.Sequential)] struct LastInput { public uint Size, Time; }
            [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput info);

            static uint InputTime()
            {
                var li = new LastInput { Size = (uint)Marshal.SizeOf(typeof(LastInput)) };
                return GetLastInputInfo(ref li) ? li.Time : 0;
            }

            public IdleScreen(Island isle, Rectangle mon)
            {
                this.isle = isle;
                this.mon = mon;
                k = DpiScale(Native.MonitorFromPoint(new Native.POINT(mon.X + mon.Width / 2, mon.Y + mon.Height / 2), 2));
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                AutoScaleMode = AutoScaleMode.None;
                Bounds = mon;
                BackColor = Color.Black;
                DoubleBuffered = true;
                Opacity = 0;
                Text = Lang.T("Layar santai");
                inputAt = InputTime();
                float lo, hi;
                back = Wallpaper.Cut(mon, mon, mon.Width / 2, mon.Height / 2, out lo, out hi);
                tick.Tick += delegate { Step(); };
            }

            protected override bool ShowWithoutActivation { get { return true; } }

            protected override CreateParams CreateParams
            {
                get
                {
                    var cp = base.CreateParams;
                    // Topmost, no taskbar button, never takes the focus
                    cp.ExStyle |= 0x8 | 0x80 | 0x08000000;
                    return cp;
                }
            }

            protected override void OnShown(EventArgs e)
            {
                base.OnShown(e);
                tick.Start();
            }

            // Any input ends it; fades in, redraws only when its text changes
            void Step()
            {
                if (settle > 0) { settle--; inputAt = InputTime(); }
                if (InputTime() != inputAt || isle.fullscreen || isle.dormant || isle.PrivacyOn) { tick.Stop(); Close(); return; }
                if (fade < 1)
                {
                    fade = Math.Min(1, fade + 0.2 / 0.8);
                    Opacity = Anim.Reduced ? 1 : Ease.OutCubic((float)fade);
                }
                string sig = Fmt.Clock(DateTime.Now) + "|" + isle.mediaInfo.Title + "|" + isle.mediaInfo.Playing + "|" + IdleLine();
                if (sig != drawnSig) { drawnSig = sig; Invalidate(); }
            }

            string IdleLine()
            {
                if (!isle.LyricsReady || !isle.mediaInfo.Playing) return "";
                double pos = isle.mediaInfo.Position(DateTime.UtcNow);
                int i = isle.lyrics.IndexAt(pos);
                return i < 0 ? "" : isle.LyricText(i);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                if (back != null) g.DrawImage(back, new Rectangle(0, 0, Width, Height));
                using (var veil = new SolidBrush(Color.FromArgb(150, 0, 0, 0))) g.FillRectangle(veil, 0, 0, Width, Height);
                float W = Width / k, H = Height / k;
                g.ScaleTransform(k, k);
                var now = DateTime.Now;
                using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                using (var white = new SolidBrush(Color.White))
                using (var soft = new SolidBrush(Color.FromArgb(200, 255, 255, 255)))
                {
                    float cy = H * 0.38f;
                    using (var big = new Font(Ink.Display(10f).FontFamily, 132f, FontStyle.Bold, GraphicsUnit.Pixel)) g.DrawString(Fmt.Clock(now), big, white, new RectangleF(0, cy - 90, W, 180), center);
                    string date = now.ToString("dddd, d MMMM", Lang.English ? CultureInfo.InvariantCulture : new CultureInfo("id-ID"));
                    using (var f = new Font(Ink.Text(10f).FontFamily, 26f, FontStyle.Regular, GraphicsUnit.Pixel)) g.DrawString(date, f, soft, new RectangleF(0, cy + 86, W, 40), center);
                    string line = IdleLine();
                    if (line.Length > 0)
                        using (var f = new Font(Ink.Display(10f).FontFamily, 34f, FontStyle.Bold, GraphicsUnit.Pixel)) g.DrawString(line, f, white, new RectangleF(60, H * 0.62f, W - 120, 56), center);
                    var mi = isle.mediaInfo;
                    if (mi.Present && mi.Title.Length > 0)
                    {
                        // Now playing, bottom left
                        float size = 84, x = 56, y = H - size - 56;
                        if (mi.Cover != null)
                        {
                            using (var path = Ink.Round(new RectangleF(x, y, size, size), 14))
                            {
                                var st = g.Save();
                                g.SetClip(path);
                                g.DrawImage(mi.Cover, new RectangleF(x, y, size, size));
                                g.Restore(st);
                            }
                            x += size + 18;
                        }
                        using (var left = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                        using (var t = new Font(Ink.Text(10f).FontFamily, 22f, FontStyle.Bold, GraphicsUnit.Pixel))
                        using (var a = new Font(Ink.Text(10f).FontFamily, 18f, FontStyle.Regular, GraphicsUnit.Pixel))
                        {
                            g.DrawString(mi.Title, t, white, new RectangleF(x, y + size / 2 - 30, W * 0.4f, 30), left);
                            g.DrawString(mi.Artist, a, soft, new RectangleF(x, y + size / 2 + 2, W * 0.4f, 26), left);
                        }
                    }
                }
            }

            protected override void OnFormClosed(FormClosedEventArgs e)
            {
                tick.Dispose();
                if (back != null) back.Dispose();
                base.OnFormClosed(e);
            }
        }
    }
}
