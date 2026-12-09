using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tepi
{
    // Menus in Liquid: one capture as they open
    partial class MenuLook
    {
        // Island hands these in; null keeps menus opaque
        public static Func<Rectangle, float, Bitmap> Bake;
        public static Func<bool> Wanted;
        // Last capture and render, ms
        public static double LastBakeMs;

        static Color GlassHover { get { return Ink.A(Ink.Base.Text, 0.13f); } }
        static Color GlassLine { get { return Ink.A(Ink.Base.Text, 0.16f); } }

        // Disabled ink, opaque over the worst glass
        static Color GlassSub(ToolStrip ts)
        {
            var gl = GlassOf(ts);
            int worst = gl != null && gl.Tag is int ? (int)gl.Tag : -1;
            var t = GlassInk.For(Ink.Base, worst);
            int e = worst < 0 ? GlassInk.Edge : worst;
            return Opaque(Ink.Over(t.Sub, Color.FromArgb(255, e, e, e)));
        }

        // Per dropdown: submenus share the renderer
        sealed class Glassed { public Bitmap Image; }
        static readonly ConditionalWeakTable<ToolStrip, Glassed> glassOf = new ConditionalWeakTable<ToolStrip, Glassed>();
        static readonly ConditionalWeakTable<ToolStripDropDown, Watcher> watched = new ConditionalWeakTable<ToolStripDropDown, Watcher>();

        internal static Bitmap GlassOf(ToolStrip ts)
        {
            Glassed g;
            return ts != null && glassOf.TryGetValue(ts, out g) ? g.Image : null;
        }

        static bool OnGlass(ToolStrip ts) { return GlassOf(ts) != null; }

        static void SetGlass(ToolStrip ts, Bitmap b)
        {
            var g = glassOf.GetOrCreateValue(ts);
            var old = g.Image;
            g.Image = b;
            if (old != null) old.Dispose();
        }

        // Menu and its submenus, only in Liquid
        static void Watch(ToolStripDropDown menu)
        {
            if (Bake == null || Wanted == null || !Wanted()) return;
            Watcher w;
            if (watched.TryGetValue(menu, out w)) return;
            w = new Watcher(menu);
            watched.Add(menu, w);
            menu.HandleCreated += delegate { w.Hook(); };
            menu.Closed += delegate { SetGlass(menu, null); };
            menu.Disposed += delegate { SetGlass(menu, null); };
            foreach (ToolStripItem it in menu.Items) WatchSub(it);
            menu.ItemAdded += (s, e) => WatchSub(e.Item);
            if (menu.IsHandleCreated) w.Hook();
        }

        // Submenus: just before each opens
        static void WatchSub(ToolStripItem it)
        {
            var dd = it as ToolStripDropDownItem;
            if (dd != null) dd.DropDownOpening += delegate { Watch(dd.DropDown); };
        }

        // Glass at its size, else opaque
        static bool DrawGlass(ToolStripRenderEventArgs e)
        {
            var gl = GlassOf(e.ToolStrip);
            if (gl == null) return false;
            if (gl.Width != e.ToolStrip.Width || gl.Height != e.ToolStrip.Height) { SetGlass(e.ToolStrip, null); return false; }
            e.Graphics.DrawImageUnscaled(gl, 0, 0);
            return true;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct WINDOWPOS { public IntPtr Hwnd, After; public int X, Y, Cx, Cy; public uint Flags; }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hw, int attr, ref int value, int size);

        // Sees the menu just before it shows
        sealed class Watcher : NativeWindow
        {
            readonly ToolStripDropDown menu;
            bool refused;

            public Watcher(ToolStripDropDown menu) { this.menu = menu; }

            public void Hook()
            {
                if (refused || Handle != IntPtr.Zero || menu.IsDisposed) return;
                // Out of captures: no glass on glass
                if (!Native.SetWindowDisplayAffinity(menu.Handle, Native.WDA_EXCLUDEFROMCAPTURE)) { refused = true; return; }
                AssignHandle(menu.Handle);
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x46) Showing(m.LParam);
                base.WndProc(ref m);
            }

            void Showing(IntPtr lp)
            {
                var wp = (WINDOWPOS)Marshal.PtrToStructure(lp, typeof(WINDOWPOS));
                if ((wp.Flags & 0x40) == 0) return;
                var bake = Bake;
                if (!(menu.Renderer is MenuLook) || bake == null) return;
                Native.RECT cur;
                Native.GetWindowRect(Handle, out cur);
                bool still = (wp.Flags & 2) != 0, same = (wp.Flags & 1) != 0;
                var r = new Rectangle(still ? cur.Left : wp.X, still ? cur.Top : wp.Y, same ? cur.Right - cur.Left : wp.Cx, same ? cur.Bottom - cur.Top : wp.Cy);
                var sw = Stopwatch.StartNew();
                Bitmap b = null;
                try { b = bake(r, menu.DeviceDpi / 96f); }
                catch (Exception ex) { Log.Write("menu glass: " + ex.Message); }
                LastBakeMs = sw.Elapsed.TotalMilliseconds;
                SetGlass(menu, b);
                // Our rim is the edge; Windows' line only when opaque
                int border = b != null ? unchecked((int)0xFFFFFFFE) : unchecked((int)0xFFFFFFFF);
                DwmSetWindowAttribute(Handle, 34, ref border, 4);
            }
        }
    }

    partial class Island
    {
        // Matches the Windows 11 round corner
        const float MenuRadius = 8;
        const int MenuDiv = 4;
        // Same reading veil as the cards
        const float MenuVeil = 0.34f;

        // Menu glass and morph, once at start
        void StartSurfaces()
        {
            morphOn = settings.GetBool("glass.morph", false);
            MenuLook.Wanted = () => LiquidOn;
            MenuLook.Bake = BakeMenu;
        }

        // One capture behind a menu, lensed and veiled
        Bitmap BakeMenu(Rectangle r, float sc)
        {
            if (!LiquidOn || r.Width < 16 || r.Height < 16) return null;
            int pad = LiquidLook.Reach(sc);
            var cap = Rectangle.Inflate(r, pad, pad);
            if (DockFrost.Backdrop == null)
            {
                var inside = Rectangle.Intersect(cap, SystemInformation.VirtualScreen);
                cap = inside.IsEmpty ? r : Rectangle.Union(inside, r);
            }
            int tw = Math.Max(4, cap.Width / MenuDiv), th = Math.Max(4, cap.Height / MenuDiv), stride;
            byte[] raw;
            using (var tiny = new Bitmap(tw, th, PixelFormat.Format32bppRgb))
            {
                DockFrost.Capture(tiny, cap);
                var d = tiny.LockBits(new Rectangle(0, 0, tw, th), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
                stride = d.Stride;
                raw = new byte[stride * th];
                Marshal.Copy(d.Scan0, raw, 0, raw.Length);
                tiny.UnlockBits(d);
            }
            var img = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppPArgb);
            try
            {
                var shape = GlassShape.Round(new RectangleF(0.5f, 0.5f, r.Width - 1, r.Height - 1), MenuRadius * sc);
                LiquidLook.Render(raw, stride, tw, th, r.Width, r.Height, r.X - cap.X, r.Y - cap.Y, cap.Width, cap.Height, Ink.Base.Bg, Ink.Light, 1.25f, shape, sc, false, img);
                img.Tag = GlassInk.After(LiquidLook.LastWorst, MenuVeil);
                using (var vg = Graphics.FromImage(img))
                using (var b = new SolidBrush(Ink.A(Ink.Base.Bg, MenuVeil))) vg.FillRectangle(b, 0, 0, r.Width, r.Height);
            }
            catch (Exception) { img.Dispose(); throw; }
            return img;
        }
    }
}
