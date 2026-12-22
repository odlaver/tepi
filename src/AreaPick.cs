using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tepi
{
    // Dim layer: drag a box, or click for one screen
    sealed class AreaPick : Form
    {
        [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr hwnd, uint affinity);

        public event Action<Rectangle> Picked;
        readonly RecFrame frame = new RecFrame();
        readonly Timer giveUp = new Timer { Interval = 60000 };
        Point from;
        bool dragging;

        public AreaPick()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Bounds = SystemInformation.VirtualScreen;
            BackColor = Color.Black;
            Opacity = 0.3;
            Cursor = Cursors.Cross;
            KeyPreview = true;
            FocusHome.Guard(this);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x80;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            SetWindowDisplayAffinity(Handle, 0x11);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // Forgotten picker gives the screen back
            giveUp.Tick += delegate { Close(); };
            giveUp.Start();
        }

        public static Rectangle Box(Point a, Point b)
        {
            return Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            from = Cursor.Position;
            dragging = true;
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!dragging) return;
            var r = Box(from, Cursor.Position);
            if (r.Width < 4 || r.Height < 4) return;
            Hole(r);
            frame.Mark(r);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !dragging) { Close(); return; }
            dragging = false;
            var at = Cursor.Position;
            var r = Box(from, at);
            if (r.Width < 8 && r.Height < 8) r = Screen.FromPoint(at).Bounds;
            Close();
            var h = Picked;
            if (h != null) h(r);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) Close();
        }

        // Clear where it will record
        void Hole(Rectangle r)
        {
            var reg = new Region(new Rectangle(0, 0, Width, Height));
            reg.Exclude(new Rectangle(r.X - Left, r.Y - Top, r.Width, r.Height));
            var old = Region;
            Region = reg;
            if (old != null) old.Dispose();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { giveUp.Dispose(); frame.Dispose(); if (Region != null) Region.Dispose(); }
            base.Dispose(disposing);
        }
    }

    // Thin line just outside an area; clicks pass through
    sealed class RecFrame : Form
    {
        [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr hwnd, uint affinity);
        public const int Gap = 2, Line = 2;

        public RecFrame()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.FromArgb(255, 69, 58);
            Opacity = 0.9;
            Bounds = new Rectangle(-32000, -32000, 8, 8);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                // Click-through, no focus, no taskbar button
                cp.ExStyle |= 0x20 | 0x80 | 0x80000 | 0x08000000;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // Screen edge puts the line inside: kept out of capture
            SetWindowDisplayAffinity(Handle, 0x11);
        }

        // Outer ring; clipped to the screens
        public static Rectangle[] Ring(Rectangle area, Rectangle screens)
        {
            var outer = Rectangle.Intersect(Rectangle.Inflate(area, Gap + Line, Gap + Line), screens);
            var inner = Rectangle.FromLTRB(outer.Left + Line, outer.Top + Line, outer.Right - Line, outer.Bottom - Line);
            return new[] { outer, inner };
        }

        public void Mark(Rectangle area)
        {
            var ring = Ring(area, SystemInformation.VirtualScreen);
            var outer = ring[0];
            if (outer.Width <= 2 * Line || outer.Height <= 2 * Line) return;
            Bounds = outer;
            var reg = new Region(new Rectangle(0, 0, outer.Width, outer.Height));
            reg.Exclude(new Rectangle(ring[1].X - outer.X, ring[1].Y - outer.Y, ring[1].Width, ring[1].Height));
            var old = Region;
            Region = reg;
            if (old != null) old.Dispose();
            if (!Visible) Show();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && Region != null) Region.Dispose();
            base.Dispose(disposing);
        }
    }
}
