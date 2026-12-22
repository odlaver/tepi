using System;
using System.Drawing;
using System.Drawing.Text;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tepi
{
    // Menus on live glass
    partial class MenuLook
    {
        // Island hands these in; opaque until then
        public static Func<bool> Wanted = () => false, Hidden = () => false;
        public static Func<GlassLook> Look;

        static Color GlassHover { get { return Ink.A(Ink.Base.Text, 0.13f); } }
        static Color GlassLine { get { return Ink.A(Ink.Base.Text, 0.16f); } }

        // Disabled ink, opaque over the worst glass
        static Color GlassSub()
        {
            int e = Look().Worst;
            return Opaque(Ink.Over(GlassInk.For(Ink.Base, e).Sub, Color.FromArgb(255, e, e, e)));
        }

        static readonly ConditionalWeakTable<ToolStripDropDown, Watcher> watched = new ConditionalWeakTable<ToolStripDropDown, Watcher>();

        static bool OnGlass(ToolStrip ts)
        {
            Watcher w;
            var menu = ts as ToolStripDropDown;
            return menu != null && watched.TryGetValue(menu, out w) && w.On;
        }

        // Menu and its submenus. Menus of a normal window stay in recordings
        static void Watch(ToolStripDropDown menu, bool recorded)
        {
            Watcher w;
            if (watched.TryGetValue(menu, out w)) return;
            w = new Watcher(menu, recorded);
            watched.Add(menu, w);
            // Windows 11 shades round corners by itself
            if (Wanted()) menu.DropShadowEnabled = false;
            menu.HandleCreated += delegate { Native.RoundCorners(menu.Handle); w.Hook(); };
            menu.Closed += delegate { w.Drop(); };
            menu.Disposed += delegate { w.Drop(); };
            foreach (ToolStripItem it in menu.Items) WatchSub(it, recorded);
            menu.ItemAdded += (s, e) => WatchSub(e.Item, recorded);
            if (menu.IsHandleCreated) w.Hook();
        }

        // Submenus filled late: just before each opens
        static void WatchSub(ToolStripItem it, bool recorded)
        {
            var dd = it as ToolStripDropDownItem;
            if (dd != null) dd.DropDownOpening += delegate { Watch(dd.DropDown, recorded); Space(dd.DropDown); };
        }

        // GDI text has no alpha, so glass draws its own
        static void GlassText(ToolStripItemTextRenderEventArgs e)
        {
            if (string.IsNullOrEmpty(e.Text)) return;
            var flags = e.TextFormat;
            var r = (RectangleF)e.TextRectangle;
            // The padding GDI leaves beside its text
            float pad = e.TextFont.GetHeight(e.Graphics) / 8;
            bool right = (flags & TextFormatFlags.Right) != 0, mid = (flags & TextFormatFlags.HorizontalCenter) != 0;
            using (var sf = new StringFormat(StringFormat.GenericTypographic))
            using (var b = new SolidBrush(e.TextColor))
            {
                sf.FormatFlags |= StringFormatFlags.NoWrap | StringFormatFlags.NoClip;
                sf.LineAlignment = StringAlignment.Center;
                sf.Alignment = right ? StringAlignment.Far : mid ? StringAlignment.Center : StringAlignment.Near;
                sf.HotkeyPrefix = (flags & TextFormatFlags.NoPrefix) != 0 ? HotkeyPrefix.None : (flags & TextFormatFlags.HidePrefix) != 0 ? HotkeyPrefix.Hide : HotkeyPrefix.Show;
                if (right) r.Width -= pad; else if (!mid) { r.X += pad; r.Width -= pad; }
                var was = e.Graphics.TextRenderingHint;
                e.Graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
                e.Graphics.DrawString(e.Text, e.TextFont, b, r, sf);
                e.Graphics.TextRenderingHint = was;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct WINDOWPOS { public IntPtr Hwnd, After; public int X, Y, Cx, Cy; public uint Flags; }

        [StructLayout(LayoutKind.Sequential)] struct Margins { public int L, R, T, B; }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hw, int attr, ref int value, int size);
        [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr hw, ref Margins m);

        // Lays the glass just before the menu shows
        sealed class Watcher : NativeWindow
        {
            // Matches the Windows 11 round corner
            const float Radius = 8;
            readonly ToolStripDropDown menu;
            readonly GlassBed bed;
            readonly bool recorded;
            bool dressed;

            public bool On { get; private set; }

            public Watcher(ToolStripDropDown menu, bool recorded)
            {
                this.menu = menu;
                this.recorded = recorded;
                bed = new GlassBed(menu);
            }

            public void Hook()
            {
                if (Handle != IntPtr.Zero || menu.IsDisposed) return;
                dressed = false;
                AssignHandle(menu.Handle);
            }

            public void Drop()
            {
                On = false;
                bed.Dispose();
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x46) Moving(m.LParam);
                base.WndProc(ref m);
                bed.Follow(ref m);
            }

            void Moving(IntPtr lp)
            {
                var wp = (WINDOWPOS)Marshal.PtrToStructure(lp, typeof(WINDOWPOS));
                bool still = (wp.Flags & 2) != 0, same = (wp.Flags & 1) != 0, shows = (wp.Flags & 0x40) != 0;
                if (!shows && (!On || (still && same))) return;
                Native.RECT cur;
                Native.GetWindowRect(Handle, out cur);
                var r = new Rectangle(still ? cur.Left : wp.X, still ? cur.Top : wp.Y, same ? cur.Right - cur.Left : wp.Cx, same ? cur.Bottom - cur.Top : wp.Cy);
                float sc = Native.ScaleOf(Handle);
                bool hide = !recorded && Hidden();
                CaptureGuard.Exclude(Handle, hide);
                bool wanted = Wanted() && menu.Renderer is MenuLook && !Hosts();
                On = bed.Ready(wanted, r, wanted ? Look() : null, sc, hide);
                if (On != dressed) Dress();
                if (!On) return;
                bed.Round(new RectangleF(0, 0, r.Width / sc, r.Height / sc), Radius, r.Location, 1);
                GlassHost.Push();
            }

            // Text boxes paint no alpha
            bool Hosts()
            {
                foreach (ToolStripItem it in menu.Items) if (it is ToolStripControlHost) return true;
                return false;
            }

            // Own rim on glass, Windows' border without
            void Dress()
            {
                dressed = On;
                int border = unchecked((int)(On ? 0xFFFFFFFE : 0xFFFFFFFF)), all = On ? -1 : 0;
                var m = new Margins { L = all, R = all, T = all, B = all };
                DwmExtendFrameIntoClientArea(Handle, ref m);
                DwmSetWindowAttribute(Handle, 34, ref border, 4);
            }
        }
    }

    partial class Island
    {
        // Menu glass and morph, once at start
        void StartSurfaces()
        {
            morphOn = settings.GetBool("glass.morph", false);
            MenuLook.Wanted = () => GlassOn;
            MenuLook.Look = () => PaneLook;
            MenuLook.Hidden = () => HideFromCapture;
        }
    }
}
