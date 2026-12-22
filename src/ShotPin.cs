using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tepi
{
    // Screenshots pinned above other windows
    partial class Island
    {
        const int MaxPins = 5;
        const char IcoPin = '\uE718';
        readonly List<ShotPin> pins = new List<ShotPin>();

        bool ShotPinOn { get { return settings.GetBool("shots.pin", false); } }

        void PinShot()
        {
            var s = shot;
            if (s == null || s.Path == null) return;
            Bitmap bmp = null;
            try { bmp = ShotPin.ReadImage(s.Path); }
            catch (Exception ex) { Log.Write("pin: " + ex.Message); }
            if (bmp == null) { ShowFail(IcoPin, Lang.T("Gambar tidak bisa disematkan"), "", true); return; }
            // Oldest makes room
            while (pins.Count >= MaxPins) pins[0].Close();
            var pin = new ShotPin(bmp, Screen.FromPoint(Cursor.Position).WorkingArea, pins.Count);
            pin.FormClosed += delegate { pins.Remove(pin); };
            pins.Add(pin);
            pin.Show();
            DismissToast();
        }

        const float ShotPinW = 40;

        // Pin pill: icon only, beside Rak
        void DrawShotPin(RectangleF r, bool ready)
        {
            Pill(r, "shotPin", "", PillKind.Secondary, PinShot, ready);
            p.Icon(IcoPin, 13f, ready ? p.T.Text : p.T.Faint, r.X + r.Width / 2, r.Y + r.Height / 2);
        }

        void ClosePins()
        {
            foreach (var pin in pins.ToArray()) pin.Close();
        }
    }

    // One bitmap, no timers; wheel resizes, Esc closes
    sealed class ShotPin : Form
    {
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int value, int size);

        // Stored copy: long side capped
        public const int MaxStore = 1600;
        readonly Bitmap img;
        bool hover, closeDown;

        public ShotPin(Bitmap image, Rectangle area, int index)
        {
            img = image;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            KeyPreview = true;
            BackColor = Color.FromArgb(32, 32, 32);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Text = Lang.T("Screenshot disematkan");
            var size = FitSize(img.Size, area.Width * 2 / 5, area.Height * 2 / 5);
            int step = 28 * (index % Cascade);
            Bounds = new Rectangle(area.Right - size.Width - 24 - step, area.Top + 24 + step, size.Width, size.Height);
            FocusHome.Guard(this);
        }

        const int Cascade = 5;

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                // Tool window: no taskbar, no Alt+Tab
                cp.ExStyle |= 0x80;
                cp.ClassStyle |= 0x20000;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int small = 3;
            try { DwmSetWindowAttribute(Handle, 33, ref small, 4); } catch (Exception) { }
        }

        // Own copy, file left unlocked
        public static Bitmap ReadImage(string path)
        {
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var src = Image.FromStream(fs))
            {
                var size = FitSize(src.Size, MaxStore, MaxStore);
                var bmp = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(src, new Rectangle(0, 0, size.Width, size.Height));
                }
                return bmp;
            }
        }

        // Scaled down to fit, never up
        public static Size FitSize(Size s, int maxW, int maxH)
        {
            double k = Math.Min(1.0, Math.Min(maxW / (double)Math.Max(1, s.Width), maxH / (double)Math.Max(1, s.Height)));
            return new Size(Math.Max(1, (int)Math.Round(s.Width * k)), Math.Max(1, (int)Math.Round(s.Height * k)));
        }

        float Dpi { get { return Native.ScaleOf(Handle); } }

        Rectangle CloseRect
        {
            get
            {
                int d = (int)(24 * Dpi), m = (int)(6 * Dpi);
                return new Rectangle(ClientSize.Width - d - m, m, d, d);
            }
        }

        // Pilot draws it off screen
        public void Draw(Graphics g, bool showClose)
        {
            g.Clear(BackColor);
            g.InterpolationMode = ClientSize.Width < img.Width ? InterpolationMode.HighQualityBicubic : InterpolationMode.Bilinear;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(img, new Rectangle(0, 0, ClientSize.Width, ClientSize.Height));
            g.PixelOffsetMode = PixelOffsetMode.Default;
            using (var edge = new Pen(Color.FromArgb(70, 128, 128, 128))) g.DrawRectangle(edge, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            if (!showClose || ClientSize.Width < 60 * Dpi || ClientSize.Height < 40 * Dpi) return;
            var r = CloseRect;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var fill = new SolidBrush(Color.FromArgb(closeDown ? 230 : 190, 24, 24, 24))) g.FillEllipse(fill, r);
            float c = r.Width * 0.18f;
            using (var pen = new Pen(Color.White, 1.6f * Dpi))
            {
                g.DrawLine(pen, r.Left + r.Width / 2f - c, r.Top + r.Height / 2f - c, r.Left + r.Width / 2f + c, r.Top + r.Height / 2f + c);
                g.DrawLine(pen, r.Left + r.Width / 2f + c, r.Top + r.Height / 2f - c, r.Left + r.Width / 2f - c, r.Top + r.Height / 2f + c);
            }
        }

        protected override void OnPaint(PaintEventArgs e) { Draw(e.Graphics, hover); }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; closeDown = false; Invalidate(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (CloseRect.Contains(e.Location)) { closeDown = true; Invalidate(CloseRect); return; }
            // Window drag, as a title bar would
            ReleaseCapture();
            SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Middle) { Close(); return; }
            if (e.Button == MouseButtons.Left && closeDown && CloseRect.Contains(e.Location)) { Close(); return; }
            if (closeDown) { closeDown = false; Invalidate(CloseRect); }
        }

        // Wheel: resize around the cursor
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            double k = e.Delta > 0 ? 1.1 : 1 / 1.1;
            var area = Screen.FromControl(this).WorkingArea;
            int minSide = (int)(64 * Dpi);
            double w = Width * k, h = Height * k;
            if (Math.Min(w, h) < minSide) k = minSide / (double)Math.Min(Width, Height);
            if (w > area.Width || h > area.Height) k = Math.Min(area.Width / (double)Width, area.Height / (double)Height);
            int nw = (int)Math.Round(Width * k), nh = (int)Math.Round(Height * k);
            if (nw == Width && nh == Height) return;
            var at = Cursor.Position;
            int nx = at.X - (int)Math.Round((at.X - Left) * (nw / (double)Width));
            int ny = at.Y - (int)Math.Round((at.Y - Top) * (nh / (double)Height));
            SetBounds(nx, ny, nw, nh);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) img.Dispose();
            base.Dispose(disposing);
        }
    }
}
