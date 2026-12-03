using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tepi
{
    // Rounded screen corners: four still, click-through masks per monitor
    partial class Island
    {
        readonly List<CornerWin> corners = new List<CornerWin>();
        int cornerTick;

        bool CornersOn { get { return settings.GetBool("screen.corners", false); } }

        void ApplyCorners()
        {
            foreach (var c in corners) c.Close();
            corners.Clear();
            if (!CornersOn) return;
            int r0 = Math.Max(4, Math.Min(32, settings.GetInt("screen.corners.r", 12)));
            foreach (var s in Screen.AllScreens)
            {
                var b = s.Bounds;
                var mon = Native.MonitorFromPoint(new Native.POINT(b.Left + b.Width / 2, b.Top + b.Height / 2), 2);
                int r = Math.Max(4, (int)Math.Round(r0 * DpiScale(mon)));
                for (int i = 0; i < 4; i++)
                {
                    var w = new CornerWin(b, r, i);
                    w.Show();
                    corners.Add(w);
                }
            }
        }

        // Every 3 s: back above windows that took the top
        void CornersTick()
        {
            if (corners.Count == 0 || ++cornerTick % 3 != 0) return;
            foreach (var c in corners) c.KeepTop();
        }

        sealed class CornerWin : Form
        {
            readonly int r, which;

            [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr h, uint affinity);
            [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
            [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
            [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
            [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);

            // 0 top left, 1 top right, 2 bottom left, 3 bottom right
            public CornerWin(Rectangle screen, int r, int which)
            {
                this.r = r;
                this.which = which;
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                AutoScaleMode = AutoScaleMode.None;
                Text = "";
                Bounds = new Rectangle(which % 2 == 0 ? screen.Left : screen.Right - r, which < 2 ? screen.Top : screen.Bottom - r, r, r);
            }

            protected override bool ShowWithoutActivation { get { return true; } }

            protected override CreateParams CreateParams
            {
                get
                {
                    var cp = base.CreateParams;
                    cp.Style = unchecked((int)0x80000000);
                    // Layered, click-through, no taskbar button, never focused, topmost
                    cp.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x08000000 | 0x8;
                    return cp;
                }
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                // Screenshots show the real corner
                SetWindowDisplayAffinity(Handle, 0x11);
                Push();
            }

            public void KeepTop() { if (IsHandleCreated) Native.SetWindowPos(Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x13); }

            // Black outside the arc, soft edge one pixel wide
            internal static int[] Mask(int r, int which)
            {
                var px = new int[r * r];
                float cx = which % 2 == 0 ? r : 0, cy = which < 2 ? r : 0;
                for (int y = 0; y < r; y++)
                    for (int x = 0; x < r; x++)
                    {
                        float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                        float a = (float)Math.Sqrt(dx * dx + dy * dy) - r + 0.5f;
                        int alpha = (int)Math.Round(255 * Math.Max(0, Math.Min(1, a)));
                        px[y * r + x] = alpha << 24;
                    }
                return px;
            }

            void Push()
            {
                using (var bmp = new Bitmap(r, r, PixelFormat.Format32bppPArgb))
                {
                    var data = bmp.LockBits(new Rectangle(0, 0, r, r), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
                    var px = Mask(r, which);
                    Marshal.Copy(px, 0, data.Scan0, px.Length);
                    bmp.UnlockBits(data);
                    IntPtr screenDc = Native.GetDC(IntPtr.Zero), memDc = CreateCompatibleDC(screenDc);
                    IntPtr hbmp = bmp.GetHbitmap(Color.FromArgb(0)), old = SelectObject(memDc, hbmp);
                    try
                    {
                        var size = new Native.SIZE(r, r);
                        var src = new Native.POINT(0, 0);
                        var dst = new Native.POINT(Left, Top);
                        var blend = new Native.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };
                        Native.UpdateLayeredWindow(Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, 2);
                    }
                    finally
                    {
                        SelectObject(memDc, old);
                        DeleteObject(hbmp);
                        DeleteDC(memDc);
                        Native.ReleaseDC(IntPtr.Zero, screenDc);
                    }
                }
            }
        }
    }
}
