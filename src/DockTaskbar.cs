using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Tepi
{
    // Windows taskbar edge, thickness and auto-hide
    sealed class TaskbarSpot
    {
        // Left, top, right, bottom; -1 none
        public int Edge = -1;
        public int Thick;
        public bool AutoHide;

        public static readonly TaskbarSpot None = new TaskbarSpot();

        public string Sig { get { return Edge + ":" + Thick + ":" + AutoHide; } }

        // Px kept free on one edge
        public int Gap(int edge)
        {
            if (edge != Edge || Thick <= 0) return 0;
            return AutoHide ? Math.Min(Thick, 2) : Thick;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string name);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);

        static readonly int ownPid = System.Diagnostics.Process.GetCurrentProcess().Id;

        // Bar rectangle against the monitor
        public static TaskbarSpot From(Rectangle mon, Rectangle bar, bool autoHide)
        {
            if (bar.Width <= 0 || bar.Height <= 0) return None;
            var s = new TaskbarSpot { AutoHide = autoHide };
            bool across = bar.Width >= bar.Height;
            if (across) s.Edge = bar.Top + bar.Bottom < mon.Top + mon.Bottom ? 1 : 3;
            else s.Edge = bar.Left + bar.Right < mon.Left + mon.Right ? 0 : 2;
            if (autoHide) s.Thick = across ? bar.Height : bar.Width;
            else
            {
                var on = Rectangle.Intersect(bar, mon);
                s.Thick = on.IsEmpty ? 0 : across ? on.Height : on.Width;
            }
            if (s.Thick <= 0 || s.Thick > (across ? mon.Height : mon.Width) / 3) return None;
            return s;
        }

        // Explorer's bar on this monitor
        public static TaskbarSpot Read(Rectangle mon, IntPtr monitor)
        {
            try
            {
                IntPtr main = IntPtr.Zero;
                for (IntPtr h = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null); h != IntPtr.Zero; h = FindWindowEx(IntPtr.Zero, h, "Shell_TrayWnd", null))
                {
                    int pid;
                    GetWindowThreadProcessId(h, out pid);
                    if (pid != ownPid) { main = h; break; }
                }
                if (main == IntPtr.Zero) return None;
                var abd = new Native.APPBARDATA { cbSize = Marshal.SizeOf(typeof(Native.APPBARDATA)), hWnd = main };
                bool auto = (Native.SHAppBarMessage(4, ref abd).ToInt64() & 1) != 0;
                var spot = Mine(main, mon, monitor, auto);
                if (spot != null) return spot;
                for (IntPtr h = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_SecondaryTrayWnd", null); h != IntPtr.Zero; h = FindWindowEx(IntPtr.Zero, h, "Shell_SecondaryTrayWnd", null))
                {
                    spot = Mine(h, mon, monitor, auto);
                    if (spot != null) return spot;
                }
            }
            catch (Exception ex) { Log.Write("taskbar spot: " + ex.Message); }
            return None;
        }

        static TaskbarSpot Mine(IntPtr h, Rectangle mon, IntPtr monitor, bool auto)
        {
            if (!IsWindowVisible(h)) return null;
            if (monitor != IntPtr.Zero && Native.MonitorFromWindow(h, 2) != monitor) return null;
            Native.RECT r;
            if (!Native.GetWindowRect(h, out r)) return null;
            var s = From(mon, Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom), auto);
            return s.Edge < 0 ? null : s;
        }
    }

    partial class Island
    {
        sealed partial class DockWindow
        {
            TaskbarSpot tbSpot = TaskbarSpot.None;

            // Test runs keep the given spot
            bool ReadTaskbar()
            {
                var now = tbSpot;
                if (Replacing) now = TaskbarSpot.None;
                else if (!Dry) now = TaskbarSpot.Read(mon, isle.monitorHandle);
                if (now.Sig == tbSpot.Sig) return false;
                tbSpot = now;
                Log.Write("dock taskbar " + now.Sig);
                return true;
            }

            // Bottom and auto-hide docks keep their edge
            int EdgeGap(int edge)
            {
                if (edge == 3 && Pos == "bottom") return 0;
                int own = Pos == "left" ? 0 : Pos == "right" ? 2 : 3;
                if (edge == own && tbSpot.AutoHide && HideMode != "never") return 0;
                return tbSpot.Gap(edge);
            }

            // Top bar offset below the taskbar
            public int TopGap { get { return tbSpot.Gap(1); } }

            // Width a bottom dock may use
            Rectangle Span { get { return Rectangle.FromLTRB(mon.Left + EdgeGap(0), mon.Top, mon.Right - EdgeGap(2), mon.Bottom); } }

            // Side strip beside the taskbar
            Rectangle Beside(Rectangle edge)
            {
                return Rectangle.FromLTRB(Math.Max(edge.Left, mon.Left + EdgeGap(0)), edge.Top, Math.Min(edge.Right, mon.Right - EdgeGap(2)), edge.Bottom);
            }

            // Taskbar moved, resized, or switched auto-hide
            void TaskbarMoved()
            {
                if (closing || !IsHandleCreated || !ReadTaskbar()) return;
                Reserve(Reserving && !Dry);
                Place();
                drawnSig = "";
                Render();
                if (isle.topBar != null) isle.topBar.Changed();
            }
        }
    }
}
