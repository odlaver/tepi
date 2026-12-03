using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Tepi
{
    // Window tiling: halves, thirds, quarters, center, full
    static class Tile
    {
        public static readonly string[] Actions = { "left", "right", "top", "bottom", "third1", "third2", "third3", "tl", "tr", "bl", "br", "center", "full" };

        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, int flags);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attr, out Native.RECT r, int size);

        const int ThickFrame = 0x40000, Caption = 0xC00000, Child = 0x40000000;
        const uint Flags = 0x0004 | 0x0010 | 0x0200;

        // Visible frame for an action inside a work area
        public static Rectangle Rect(Rectangle work, string action, Size now)
        {
            int l = work.Left, t = work.Top, w = work.Width, h = work.Height, hw = w / 2, hh = h / 2;
            switch (action)
            {
                case "left": return new Rectangle(l, t, hw, h);
                case "right": return new Rectangle(l + hw, t, w - hw, h);
                case "top": return new Rectangle(l, t, w, hh);
                case "bottom": return new Rectangle(l, t + hh, w, h - hh);
                case "third1": return Third(work, 0);
                case "third2": return Third(work, 1);
                case "third3": return Third(work, 2);
                case "tl": return new Rectangle(l, t, hw, hh);
                case "tr": return new Rectangle(l + hw, t, w - hw, hh);
                case "bl": return new Rectangle(l, t + hh, hw, h - hh);
                case "br": return new Rectangle(l + hw, t + hh, w - hw, h - hh);
                case "center":
                    int cw = Math.Min(now.Width > 0 ? now.Width : w * 2 / 3, w), ch = Math.Min(now.Height > 0 ? now.Height : h * 2 / 3, h);
                    return new Rectangle(l + (w - cw) / 2, t + (h - ch) / 2, cw, ch);
                default: return work;
            }
        }

        static Rectangle Third(Rectangle work, int i)
        {
            int x0 = work.Left + work.Width * i / 3, x1 = work.Left + work.Width * (i + 1) / 3;
            return new Rectangle(x0, work.Top, x1 - x0, work.Height);
        }

        // A framed window of another app, not the desktop
        public static bool Tileable(IntPtr h)
        {
            if (h == IntPtr.Zero || !IsWindow(h) || !IsWindowVisible(h)) return false;
            int pid;
            GetWindowThreadProcessId(h, out pid);
            if (pid == Process.GetCurrentProcess().Id) return false;
            int style = Native.GetWindowLong(h, -16);
            if ((style & Child) != 0 || (style & (Caption | ThickFrame)) == 0) return false;
            var cls = new StringBuilder(64);
            Native.GetClassName(h, cls, 64);
            switch (cls.ToString())
            {
                case "Progman": case "WorkerW": case "Shell_TrayWnd": case "Shell_SecondaryTrayWnd": case "Windows.UI.Core.CoreWindow": return false;
            }
            return true;
        }

        // Work area of the monitor the window is on
        public static Rectangle WorkOf(IntPtr h)
        {
            var mi = new Native.MONITORINFO { cbSize = Marshal.SizeOf(typeof(Native.MONITORINFO)) };
            if (!Native.GetMonitorInfo(Native.MonitorFromWindow(h, 2), ref mi)) return Rectangle.Empty;
            return Rectangle.FromLTRB(mi.rcWork.Left, mi.rcWork.Top, mi.rcWork.Right, mi.rcWork.Bottom);
        }

        public static bool Apply(IntPtr h, string action)
        {
            h = GetAncestor(h, 2);
            if (!Tileable(h) || IsHungAppWindow(h)) return false;
            var work = WorkOf(h);
            if (work.IsEmpty) return false;
            if (IsZoomed(h) || IsIconic(h)) Native.ShowWindow(h, 9);
            var target = Rect(work, action, Frame(h).Size);
            return Place(h, target, work);
        }

        // What shows, without the invisible resize borders
        public static Rectangle Frame(IntPtr h)
        {
            Native.RECT r;
            if (DwmGetWindowAttribute(h, 9, out r, Marshal.SizeOf(typeof(Native.RECT))) != 0 && !Native.GetWindowRect(h, out r)) return Rectangle.Empty;
            return Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        }

        static Rectangle Outer(IntPtr h)
        {
            Native.RECT r;
            if (!Native.GetWindowRect(h, out r)) return Rectangle.Empty;
            return Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        }

        // Moves so the visible frame lands on target; elevated windows refuse quietly
        public static bool Place(IntPtr h, Rectangle target, Rectangle work)
        {
            bool sizable = (Native.GetWindowLong(h, -16) & ThickFrame) != 0;
            for (int pass = 0; pass < 2; pass++)
            {
                Rectangle outer = Outer(h), frame = Frame(h);
                if (outer.IsEmpty || frame.IsEmpty) return false;
                var want = target;
                // Fixed size: centered in the spot
                if (!sizable) want = Inside(new Rectangle(target.Left + (target.Width - frame.Width) / 2, target.Top + (target.Height - frame.Height) / 2, frame.Width, frame.Height), work);
                if (pass > 0)
                {
                    // Minimum size won: keep it inside the work area
                    want.Size = new Size(Math.Max(want.Width, frame.Width), Math.Max(want.Height, frame.Height));
                    want = Inside(want, work);
                    if (want == frame) return true;
                }
                int l = frame.Left - outer.Left, t = frame.Top - outer.Top, r = outer.Right - frame.Right, b = outer.Bottom - frame.Bottom;
                if (!Native.SetWindowPos(h, IntPtr.Zero, want.Left - l, want.Top - t, want.Width + l + r, want.Height + t + b, Flags | (sizable ? 0 : Native.SWP_NOSIZE))) return false;
                if (Frame(h) == want) return true;
            }
            return true;
        }

        static Rectangle Inside(Rectangle r, Rectangle work)
        {
            int x = Math.Max(work.Left, Math.Min(r.Left, work.Right - r.Width)), y = Math.Max(work.Top, Math.Min(r.Top, work.Bottom - r.Height));
            return new Rectangle(x, y, r.Width, r.Height);
        }

        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc f, IntPtr l);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr h);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int v, int size);
        delegate bool EnumProc(IntPtr h, IntPtr l);

        public static IntPtr RootOwner(IntPtr h) { return GetAncestor(h, 3); }

        // After current, skipping minimized ones
        public static IntPtr NextOf(List<IntPtr> list, IntPtr current)
        {
            int at = list.IndexOf(current), n = list.Count;
            if (at < 0 || n < 2) return IntPtr.Zero;
            for (int k = 1; k < n; k++)
            {
                var next = list[(at + k) % n];
                if (!IsIconic(next)) return next;
            }
            return IntPtr.Zero;
        }

        // Dock off: the process's taskbar windows, by handle
        public static List<IntPtr> SameProcess(IntPtr root)
        {
            var list = new List<IntPtr>();
            int pid;
            GetWindowThreadProcessId(root, out pid);
            // Store apps share one frame host
            if (pid == 0 || ShellApp.ProcessPath(pid).EndsWith("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase)) return list;
            EnumWindows(delegate (IntPtr h, IntPtr l)
            {
                int p, cloaked;
                GetWindowThreadProcessId(h, out p);
                if (p != pid || !IsWindowVisible(h) || GetWindow(h, 4) != IntPtr.Zero || GetWindowTextLength(h) == 0) return true;
                if ((Native.GetWindowLong(h, -20) & 0x80) != 0) return true;
                if (DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0) return true;
                list.Add(h);
                return true;
            }, IntPtr.Zero);
            list.Sort((a, b) => a.ToInt64().CompareTo(b.ToInt64()));
            return list;
        }
    }

    partial class Island
    {
        // Hotkey ids for tiling, then the window cycle
        const int TileHotkeys = 60, NextWindowHotkey = 73;

        static string TileName(string action)
        {
            switch (action)
            {
                case "left": return "Separuh kiri";
                case "right": return "Separuh kanan";
                case "top": return "Separuh atas";
                case "bottom": return "Separuh bawah";
                case "third1": return "Sepertiga kiri";
                case "third2": return "Sepertiga tengah";
                case "third3": return "Sepertiga kanan";
                case "tl": return "Seperempat kiri atas";
                case "tr": return "Seperempat kanan atas";
                case "bl": return "Seperempat kiri bawah";
                case "br": return "Seperempat kanan bawah";
                case "center": return "Tengah layar";
                default: return "Penuh, tanpa maksimalkan";
            }
        }

        static bool IsWindowHotkey(int id) { return id >= TileHotkeys && id <= NextWindowHotkey; }

        void WindowHotkey(int id)
        {
            if (id == NextWindowHotkey) { NextAppWindow(); return; }
            int i = id - TileHotkeys;
            if (i >= 0 && i < Tile.Actions.Length && !Tile.Apply(Native.GetForegroundWindow(), Tile.Actions[i])) Log.Write("tile " + Tile.Actions[i] + ": skipped");
        }

        // Tiling items for a window menu, with their shortcuts
        public ToolStripMenuItem TileMenu(IntPtr target, bool any, params string[] skip)
        {
            var root = new ToolStripMenuItem(Lang.T("Tata jendela")) { Enabled = any };
            for (int i = 0; i < Tile.Actions.Length; i++)
            {
                string a = Tile.Actions[i];
                if (Array.IndexOf(skip, a) >= 0) continue;
                if (a == "top" || a == "third1" || a == "tl" || a == "center") if (root.DropDownItems.Count > 0) root.DropDownItems.Add(new ToolStripSeparator());
                var it = new ToolStripMenuItem(Lang.T(TileName(a)), null, delegate { Tile.Apply(target, a); });
                string keys = HotkeyText(TileHotkeys + i);
                if (keys.Length > 0) it.ShortcutKeyDisplayString = keys;
                root.DropDownItems.Add(it);
            }
            return root;
        }

        // Next window of the app in front, in a fixed order
        void NextAppWindow()
        {
            IntPtr fg = Native.GetForegroundWindow();
            IntPtr root = fg == IntPtr.Zero ? IntPtr.Zero : Tile.RootOwner(fg);
            if (root == IntPtr.Zero) return;
            List<IntPtr> list = dockWin != null ? dockWin.SameApp(root) : null;
            if (list == null) list = Tile.SameProcess(root);
            var next = Tile.NextOf(list, root);
            if (next != IntPtr.Zero) ShellApp.Activate(next);
        }

        sealed partial class TopBar
        {
            static string NullIfEmpty(string s) { return s.Length == 0 ? null : s; }
        }

        sealed partial class DockWindow
        {
            // Windows of the Dock app that holds h, in Dock order
            public List<IntPtr> SameApp(IntPtr h)
            {
                foreach (var a in apps)
                {
                    if (!a.Wins.Exists(w => w.H == h)) continue;
                    var list = new List<IntPtr>();
                    foreach (var w in a.Wins) list.Add(w.H);
                    return list;
                }
                return null;
            }
        }
    }
}
