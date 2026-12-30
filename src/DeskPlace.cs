using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Tepi
{
    enum WinAt { None, Here, Away }

    // Is a window on this desktop
    static class DeskPlace
    {
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int value, int size);

        // Replaceable answer
        public static Func<IntPtr, bool> Here = delegate (IntPtr h) { return Cloak(h) == 0; };

        // Set while desktops are watched
        public static volatile Func<IntPtr, bool> JustLeft;

        // Here, also halfway through a switch
        public static bool Shown(IntPtr h)
        {
            var left = JustLeft;
            return Here(h) && (left == null || !left(h));
        }

        // Asked once while no one watches
        public static bool Strayed(IntPtr h)
        {
            if (JustLeft != null || Thread.CurrentThread.GetApartmentState() != ApartmentState.STA) return false;
            using (var d = new DeskWatch(null))
                try
                {
                    d.Look();
                    return d.Elsewhere(h);
                }
                catch (Exception ex) { Log.Write("desktops ask: " + ex.Message); return false; }
        }

        // Invisible focus keepers must follow the active virtual desktop.
        // Otherwise taking focus after a desktop switch can pull Windows back
        // to the desktop where the keeper was first created.
        public static void FollowCurrent(IntPtr h)
        {
            if (h == IntPtr.Zero) return;
            using (var d = new DeskWatch(null))
                try
                {
                    d.Look();
                    if (!d.Elsewhere(h)) return;
                    int hr = d.MoveTo(h, d.Current);
                    if (hr != 0) Log.Write("desktops keeper move: 0x" + hr.ToString("X8"));
                }
                catch (Exception ex) { Log.Write("desktops keeper move: " + ex.Message); }
        }

        public static int Cloak(IntPtr h)
        {
            int v;
            return DwmGetWindowAttribute(h, 14, out v, 4) == 0 ? v : 0;
        }

        // Tepi's own window comes here, then forward
        public static void Bring(Form f)
        {
            if (f == null || f.IsDisposed || !f.IsHandleCreated) return;
            IntPtr h = f.Handle;
            if (!Fetch(h))
            {
                // Shown anew, it opens on this desktop
                Native.ShowWindow(h, Native.SW_HIDE);
                Native.ShowWindow(h, 8);
            }
            if (f.WindowState == FormWindowState.Minimized) Native.ShowWindow(h, 9);
            // Activate() alone can be ignored when Windows' foreground lock
            // belongs to another process (for example a taskbar click).
            ShellApp.Activate(h);
        }

        // False: it stays on another desktop
        static bool Fetch(IntPtr h)
        {
            using (var d = new DeskWatch(null))
                try
                {
                    d.Look();
                    if (d.Elsewhere(h))
                    {
                        int hr = d.MoveTo(h, d.Current);
                        if (hr != 0) Log.Write("desktops move: 0x" + hr.ToString("X8"));
                        return hr == 0;
                    }
                    bool on;
                    return Cloak(h) != 2 || (d.OnCurrent(h, out on) == 0 && on);
                }
                catch (Exception ex) { Log.Write("desktops move: " + ex.Message); }
            return Cloak(h) != 2;
        }
    }

    partial class Island
    {
        sealed partial class DockWindow
        {
            // Mark strength of an app open elsewhere
            const float AwayDot = 0.7f;

            // Windows of the app on this desktop
            List<DockWin> WinsHere(DockApp a) { return a.Wins.FindAll(w => IsHere(w.H)); }

            bool IsHere(IntPtr h) { return DeskPlace.Shown(h); }

            // Hand focus on before hiding
            internal void GiveFocus()
            {
                if (keyMode) ExitKeys(true);
                else FocusHome.Leave(Handle, FocusHome.Last);
            }

            // Filled dot here, ring elsewhere
            void MarkDot(DockApp a, RectangleF r, float radius, Color c)
            {
                if (a.AwayOnly) p.StrokeRound(Inset(r, 0.6f), radius - 0.6f, c, 1.2f);
                else p.FillRound(r, radius, c);
            }

            // Icon label of an app open elsewhere
            static string AwayLabel(DockApp a)
            {
                string desk = a.Wins[0].Desk;
                bool one = desk != null && a.Wins.TrueForAll(w => w.Desk == desk);
                return a.Name + " · " + (one ? Lang.F("Terbuka di {0}", desk) : Lang.T("Terbuka di desktop lain"));
            }

            // Preview title, led by its desktop
            internal static string CardTitle(DockWin w) { return w.Away && w.Desk != null ? w.Desk + " · " + w.Title : w.Title; }

            // Window list of the right-click menu
            void WindowItems(ContextMenuStrip m, DockApp a)
            {
                if (a.Wins.Count < 2 && WinsHere(a).Count == a.Wins.Count) return;
                m.Items.Add(new ToolStripSeparator());
                foreach (var w in a.Wins)
                {
                    var h = w.H;
                    string title = watch.Title(h);
                    if (title.Length > 60) title = title.Substring(0, 57) + "…";
                    var it = new ToolStripMenuItem(title, null, delegate { ShellApp.Activate(h); });
                    string desk = IsHere(h) ? null : (allDesks != null ? allDesks.NameOf(h) : null) ?? w.Desk;
                    if (desk != null)
                    {
                        it.ShortcutKeyDisplayString = desk;
                        it.AccessibleName = title + ", " + desk;
                    }
                    m.Items.Add(it);
                }
            }
        }
    }
}
