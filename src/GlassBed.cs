using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tepi
{
    // Live glass kept under one window: Dock, card, sheet, bar, menu
    sealed class GlassBed : IDisposable
    {
        // Clear edge around the frosted body, DIP
        public const float Ring = 4;
        // Screen edges: outline runs past the window
        public const float Beyond = 24;

        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hw);

        readonly Control win;
        readonly float shine;
        GlassPane pane;
        float made;
        bool condense, hid;

        public GlassBed(Control win, float shine = 1)
        {
            this.win = win;
            this.shine = shine;
        }

        public GlassPane Pane { get { return pane; } }
        public bool Moving { get { return pane != null && pane.Moving; } }

        // Bigger glass holds more of its own colour
        public static float DepthOf(float w, float h) { return Ease.Clamp01((Math.Min(w, h) - 64) / 180); }

        // True when this frame lies on glass. The box holds every spot the outline visits
        public bool Ready(bool wanted, Rectangle box, GlassLook look, float scale, bool hidden)
        {
            if (!wanted || GlassHost.Broke || !win.IsHandleCreated || box.Width < 1 || box.Height < 1) { Drop(); return false; }
            if (pane != null && (pane.Stale || made != scale)) Drop();
            try
            {
                if (pane == null)
                {
                    pane = new GlassPane(win.Handle, box, look, scale, shine);
                    made = scale;
                    hid = false;
                    if (condense) pane.Condense(260);
                    if (IsWindowVisible(win.Handle)) pane.Show(true);
                }
                else
                {
                    pane.Place(box);
                    pane.Relook(look);
                }
                condense = false;
                if (hidden != hid && CaptureGuard.Exclude(pane.Handle, hidden)) hid = hidden;
                return true;
            }
            catch (Exception ex)
            {
                Drop();
                GlassHost.Fail(ex);
                return false;
            }
        }

        // Next opening: the backdrop slides out of focus
        public void Condense()
        {
            if (pane != null) pane.Condense(260);
            else condense = true;
        }

        // Rounded outline r, in the window's DIPs; at is where the window lands
        public void Round(RectangleF r, float radius, PointF at, float alpha)
        {
            using (var outer = Outline(r, radius))
            using (var inner = Body(r, radius))
                Shape(outer, inner, at, alpha, DepthOf(r.Width, r.Height));
        }

        public void Shape(GraphicsPath outer, GraphicsPath inner, PointF at, float alpha, float depth)
        {
            if (pane == null) return;
            // Effects are first made here
            try
            {
                pane.Begin();
                if (alpha > 0.002f) pane.Add(outer, inner, null, null, made, at.X - pane.Bounds.X, at.Y - pane.Bounds.Y, alpha, depth);
                pane.End();
            }
            catch (Exception ex)
            {
                Drop();
                GlassHost.Fail(ex);
            }
        }

        // Inside the clear edge: where tinted content may go
        public static GraphicsPath Body(RectangleF r, float radius) { return Outline(RectangleF.Inflate(r, -Ring, -Ring), radius - Ring); }

        static GraphicsPath Outline(RectangleF r, float radius)
        {
            if (radius > 0) return Ink.Round(r, radius);
            var box = new GraphicsPath();
            box.AddRectangle(r);
            return box;
        }

        // Nothing drawn this frame
        public void Clear()
        {
            if (pane == null) return;
            pane.Begin();
            pane.End();
        }

        [StructLayout(LayoutKind.Sequential)] struct WinPos { public IntPtr Hwnd, After; public int X, Y, Cx, Cy, Flags; }

        // WM_WINDOWPOSCHANGED flags; SWP_NOZORDER for anything else
        public static int Moved(ref Message m) { return m.Msg == 0x47 ? ((WinPos)Marshal.PtrToStructure(m.LParam, typeof(WinPos))).Flags : 0x4; }

        // Shown, hidden and stacked with its window
        public void Follow(ref Message m)
        {
            if (pane == null) return;
            int f = Moved(ref m);
            if ((f & 0x80) != 0) pane.Show(false);
            else if ((f & 0x40) != 0) pane.Show(true);
            else if ((f & 0x4) == 0) pane.Restack();
        }

        // Pointer in window pixels
        public void Light(PointF at, Point window)
        {
            if (pane == null || !LiquidLook.CursorOn || Anim.Reduced) return;
            pane.Light(new PointF(window.X + at.X - pane.Bounds.X, window.Y + at.Y - pane.Bounds.Y));
        }

        public void Dim() { if (pane != null) pane.Dim(); }

        void Drop()
        {
            if (pane == null) return;
            pane.Dispose();
            pane = null;
        }

        public void Dispose() { Drop(); }
    }
}
