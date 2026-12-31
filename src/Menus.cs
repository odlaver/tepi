using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tepi
{
    // Closes menus that never got focus
    static class MenuGuard
    {
        const int WH_MOUSE_LL = 14;
        const int WM_LBUTTONDOWN = 0x201, WM_RBUTTONDOWN = 0x204, WM_MBUTTONDOWN = 0x207, WM_NCLBUTTONDOWN = 0xA1;

        delegate IntPtr HookProc(int code, IntPtr msg, IntPtr info);

        [StructLayout(LayoutKind.Sequential)]
        struct MSLLHOOKSTRUCT { public int X, Y, MouseData, Flags, Time; public IntPtr Extra; }

        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, HookProc fn, IntPtr mod, uint thread);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr msg, IntPtr info);
        [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);

        static IntPtr hook = IntPtr.Zero;
        static HookProc proc;
        static ToolStripDropDown watched;
        static bool closing;

        // Hook lives only while the menu shows
        internal static void Watch(ToolStripDropDown menu)
        {
            Stop();
            if (menu == null) return;
            watched = menu;
            menu.Closed += delegate { if (ReferenceEquals(watched, menu)) Stop(); };
            proc = Callback;
            hook = SetWindowsHookEx(WH_MOUSE_LL, proc, GetModuleHandle(null), 0);
            if (hook == IntPtr.Zero) Log.Write("menu guard: hook gagal");
        }

        static void Stop()
        {
            watched = null;
            closing = false;
            proc = null;
            if (hook == IntPtr.Zero) return;
            UnhookWindowsHookEx(hook);
            hook = IntPtr.Zero;
        }

        static IntPtr Callback(int code, IntPtr msg, IntPtr info)
        {
            if (code >= 0 && watched != null)
            {
                int id = msg.ToInt32();
                if (id == WM_LBUTTONDOWN || id == WM_RBUTTONDOWN || id == WM_MBUTTONDOWN || id == WM_NCLBUTTONDOWN)
                {
                    var data = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(info, typeof(MSLLHOOKSTRUCT));
                    Down(new Point(data.X, data.Y));
                }
            }
            return CallNextHookEx(hook, code, msg, info);
        }

        // Menu or any open submenu
        static bool Inside(ToolStripDropDown m, Point at)
        {
            if (m.Bounds.Contains(at)) return true;
            foreach (ToolStripItem it in m.Items)
            {
                var mi = it as ToolStripDropDownItem;
                if (mi != null && mi.HasDropDownItems && mi.DropDown.Visible && Inside(mi.DropDown, at)) return true;
            }
            return false;
        }

        // Click passes through; the menu just closes
        static void Down(Point at)
        {
            var m = watched;
            if (m == null || closing || m.IsDisposed || !m.Visible || Inside(m, at)) return;
            closing = true;
            try
            {
                m.BeginInvoke(new Action(delegate
                {
                    try { if (!m.IsDisposed) m.Close(ToolStripDropDownCloseReason.AppClicked); }
                    catch (Exception ex) { Log.Write("menu guard: " + ex.Message); }
                }));
            }
            catch (Exception ex) { closing = false; Log.Write("menu guard: " + ex.Message); }
        }

        internal static bool Showing { get { var m = watched; return m != null && !m.IsDisposed && m.Visible; } }

        // Dock hid: its menu goes too
        internal static void CloseOpen()
        {
            var m = watched;
            if (m != null && !m.IsDisposed && m.Visible) m.Close(ToolStripDropDownCloseReason.CloseCalled);
        }
    }

    // Menus in island colours, rounded corners
    partial class MenuLook : ToolStripProfessionalRenderer
    {
        static Color Bg { get { return Opaque(Ink.Mix(Ink.Base.Bg, Ink.Base.Text, 0.06f)); } }
        static Color Text { get { return Opaque(Ink.Base.Text); } }
        static Color Sub { get { return Opaque(Ink.Mix(Ink.Base.Bg, Ink.Base.Text, TextLook.SubAlpha / 255f)); } }
        static Color Hover { get { return Opaque(Ink.Mix(Ink.Base.Bg, Ink.Base.Text, 0.16f)); } }
        static Color Line { get { return Opaque(Ink.Mix(Ink.Base.Bg, Ink.Base.Text, 0.14f)); } }

        static Color Opaque(Color c) { return Color.FromArgb(255, c.R, c.G, c.B); }

        public MenuLook() : base(new Colors()) { RoundedEdges = false; }

        public static Font MenuFont = new Font(Ink.MenuFamily, 9.5f * TextLook.Size);

        // Open menus keep the old font
        public static void Refont() { MenuFont = new Font(Ink.MenuFamily, 9.5f * TextLook.Size); }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.Clear(OnGlass(e.ToolStrip) ? Color.Transparent : Bg);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (OnGlass(e.ToolStrip)) return;
            using (var pen = new Pen(Line)) e.Graphics.DrawRectangle(pen, 0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;
            var menu = e.Item.Owner;
            bool glass = OnGlass(menu);
            float gap = glass ? 3 + GlassBed.Ring * Native.ScaleOf(menu.Handle) : 4;
            // Rows can be wider than their menu
            var r = new RectangleF(gap - e.Item.Bounds.X, 1, menu.Width - gap * 2, e.Item.Height - 2);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Ink.Round(r, 6))
            using (var b = new SolidBrush(glass ? GlassHover : Hover)) e.Graphics.FillPath(b, path);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            bool glass = OnGlass(e.Item.Owner);
            e.TextColor = e.Item.Enabled ? Text : glass ? GlassSub() : Sub;
            e.TextFont = MenuFont;
            // Capitals centred on the row
            float px = MenuFont.SizeInPoints * e.Graphics.DpiY / 72;
            int lift = (int)Math.Round(Ink.CapShift(MenuFont) / MenuFont.Size * px);
            e.TextRectangle = new Rectangle(e.TextRectangle.X, lift, e.TextRectangle.Width, e.Item.Height);
            e.TextFormat = e.TextFormat & ~TextFormatFlags.Bottom | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            if (glass) GlassText(e); else base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using (var pen = new Pen(OnGlass(e.Item.Owner) ? GlassLine : Line)) e.Graphics.DrawLine(pen, 10, y, e.Item.Width - 10, y);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var r = e.ImageRectangle;
            float cx = r.X + r.Width / 2f, cy = e.Item.Height / 2f, s = Math.Min(r.Width, r.Height) * 0.7f;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(Text, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                e.Graphics.DrawLines(pen, new[] { new PointF(cx - s * 0.42f, cy), new PointF(cx - s * 0.12f, cy + s * 0.3f), new PointF(cx + s * 0.45f, cy - s * 0.32f) });
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = OnGlass(e.Item.Owner) ? Text : Sub;
            base.OnRenderArrow(e);
        }

        class Colors : ProfessionalColorTable
        {
            public override Color MenuBorder { get { return Line; } }
            public override Color ToolStripDropDownBackground { get { return Bg; } }
            public override Color ImageMarginGradientBegin { get { return Bg; } }
            public override Color ImageMarginGradientMiddle { get { return Bg; } }
            public override Color ImageMarginGradientEnd { get { return Bg; } }
            public override Color MenuItemSelected { get { return Hover; } }
            public override Color MenuItemBorder { get { return Hover; } }
            public override Color SeparatorDark { get { return Line; } }
            public override Color SeparatorLight { get { return Bg; } }
        }

        // Same look down every submenu
        public static void Apply(ToolStripDropDownMenu menu, bool recorded = false)
        {
            menu.Renderer = new MenuLook();
            menu.Font = MenuFont;
            Watch(menu, recorded);
            Space(menu);
            foreach (ToolStripItem item in menu.Items)
            {
                var sub = item as ToolStripMenuItem;
                if (sub != null && sub.HasDropDownItems) Apply((ToolStripDropDownMenu)sub.DropDown, recorded);
            }
        }

        // End rows carry the dropdown padding
        static void Space(ToolStripDropDown menu)
        {
            ToolStripItem first = null, last = null;
            foreach (ToolStripItem item in menu.Items)
            {
                if (item is ToolStripMenuItem) { item.Padding = new Padding(4, 3, 4, 3); item.Margin = Padding.Empty; }
                if (!item.Available) continue;
                if (first == null) first = item;
                last = item;
            }
            if (first is ToolStripMenuItem) first.Margin = new Padding(0, 4, 0, first == last ? 4 : 0);
            if (last is ToolStripMenuItem && last != first) last.Margin = new Padding(0, 0, 0, 4);
        }
    }
}
