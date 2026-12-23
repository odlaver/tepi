using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace Tepi
{
    // Film under glass: plain tint until it ends
    // Reading a moving screen keeps DWM busy
    static class GlassCalm
    {
        delegate bool Each(IntPtr h, IntPtr l);
        [StructLayout(LayoutKind.Sequential)] struct Box { public int L, T, R, B; }

        [DllImport("dcomp.dll")] static extern int DCompositionGetFrameId(int type, out ulong id);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int value, int size);
        [DllImport("user32.dll")] static extern bool EnumWindows(Each f, IntPtr l);
        [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h, Each f, IntPtr l);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out Box r);
        [DllImport("user32.dll")] static extern int MapWindowPoints(IntPtr from, IntPtr to, ref Box r, uint points);
        [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);

        // Foreign frames a second that count as film
        const int FilmFps = 12;
        // Seconds of film before, and after, a change
        const int Enter = 4, Most = 6;

        static readonly List<GlassPane> panes = new List<GlassPane>();
        static readonly List<Rectangle> under = new List<Rectangle>();
        static readonly StringBuilder name = new StringBuilder(64);
        static readonly int me = System.Diagnostics.Process.GetCurrentProcess().Id;
        static ulong frames;
        static int own, heat, askedAt, lookedAt;
        // Windows 10 cannot count its frames
        static bool shifted, hot, blind;

        public static void Join(GlassPane p) { panes.Add(p); }

        public static void Leave(GlassPane p) { panes.Remove(p); }

        // Once a second; true asks for a one-frame shift
        public static bool Look(int shown)
        {
            if (blind) return false;
            ulong f = Frames();
            int now = Environment.TickCount, ms = now - lookedAt, all = (int)Math.Min(1000, f - frames), ours = shown - own;
            frames = f;
            own = shown;
            lookedAt = now;
            // First look, or back from sleep
            if (ms < 300 || ms > 3000) return false;
            all = all * 1000 / ms;
            ours = ours * 1000 / ms;
            bool film = all - ours >= FilmFps, inStep = !film && all >= 20 && ours >= 10;
            if (film) heat = Math.Min(Most, heat + 1);
            // Still in step after a shift: only us
            else if (!inStep || shifted) heat = Math.Max(0, heat - (shifted ? 3 : 1));
            shifted = false;
            if (heat >= Enter) hot = true;
            else if (heat == 0) hot = false;
            Settle();
            if (!inStep || panes.Count == 0 || now - askedAt < 10000) return false;
            askedAt = now;
            return shifted = true;
        }

        static void Settle()
        {
            bool any = false;
            foreach (var p in panes) any |= hot || p.Calm;
            if (!any) return;
            if (hot) FindUnder();
            bool changed = false;
            foreach (var p in panes)
            {
                bool on = hot && Covered(p.Reads);
                if (on == p.Calm) continue;
                p.Calm = on;
                changed = true;
            }
            if (changed) GlassHost.Push();
        }

        static bool Covered(Rectangle r)
        {
            if (r.IsEmpty) return false;
            foreach (var w in under) if (w.IntersectsWith(r)) return true;
            return false;
        }

        // Frames DWM has finished so far
        static ulong Frames()
        {
            ulong id;
            try { if (DCompositionGetFrameId(2, out id) == 0) return id; }
            catch (EntryPointNotFoundException) { blind = true; }
            catch (DllNotFoundException) { blind = true; }
            return frames;
        }

        // Areas where other apps draw
        static void FindUnder()
        {
            under.Clear();
            EnumWindows(delegate (IntPtr h, IntPtr l)
            {
                int pid, cloaked, ex = Native.GetWindowLong(h, -20);
                // Click-through overlays hold no film
                if (!IsWindowVisible(h) || IsIconic(h) || (ex & 0x20) != 0) return true;
                if (GetWindowThreadProcessId(h, out pid) == 0 || pid == me) return true;
                if (DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0) return true;
                string cls = ClassOf(h);
                if (cls.EndsWith("TrayWnd")) return true;
                // Live wallpapers sit inside the desktop
                bool desk = cls == "Progman" || cls == "WorkerW";
                int found = under.Count, shell = pid;
                if (desk || cls.StartsWith("Chrome_WidgetWin"))
                    EnumChildWindows(h, delegate (IntPtr c, IntPtr z)
                    {
                        int whose;
                        GetWindowThreadProcessId(c, out whose);
                        if (IsWindowVisible(c) && (desk ? whose != shell : ClassOf(c) == "Chrome_RenderWidgetHostHWND")) Note(c);
                        return true;
                    }, IntPtr.Zero);
                if (!desk && under.Count == found) Note(h);
                return true;
            }, IntPtr.Zero);
        }

        static string ClassOf(IntPtr h)
        {
            name.Length = 0;
            Native.GetClassName(h, name, name.Capacity);
            return name.ToString();
        }

        static void Note(IntPtr h)
        {
            Box r;
            if (!GetClientRect(h, out r) || r.R < 80 || r.B < 60) return;
            MapWindowPoints(h, IntPtr.Zero, ref r, 2);
            under.Add(Rectangle.FromLTRB(r.L, r.T, r.R, r.B));
        }
    }
}
