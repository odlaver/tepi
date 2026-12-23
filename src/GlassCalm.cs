using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Tepi
{
    // Glass turns plain while content below moves
    // Live glass makes DWM redraw that content
    static class GlassCalm
    {
        delegate bool Each(IntPtr h, IntPtr l);
        [StructLayout(LayoutKind.Sequential)] struct Box { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)] struct LastInput { public int Size, At; }

        [DllImport("dcomp.dll")] static extern int DCompositionGetFrameId(int type, out ulong id);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int value, int size);
        [DllImport("user32.dll")] static extern bool EnumWindows(Each f, IntPtr l);
        [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h, Each f, IntPtr l);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out Box r);
        [DllImport("user32.dll")] static extern int MapWindowPoints(IntPtr from, IntPtr to, ref Box r, uint points);
        [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput i);

        // DWM frames a second, measured at 60 Hz:
        // still 20-43, film 73, scrolling 119
        const int Still = 29, Enter = 27, AtOnce = 37, Over = 17, Drop = 15;
        const int Beat = 250, Patience = 12;
        // Quiet time before a peek, in ms
        const int Rest = 8000, Longest = 120000, InUse = 60000;
        // Time without a second try, doubling
        const int Doubt = 15000, MostDoubt = 960000;

        // Peek: live again, too faint to see
        enum Step { Live, Trying, Plain, Peek }

        struct App { public Rectangle Box; public long Id; }

        static readonly List<GlassPane> panes = new List<GlassPane>();
        static readonly List<App> apps = new List<App>();
        static readonly StringBuilder name = new StringBuilder(64);
        static readonly int me = System.Diagnostics.Process.GetCurrentProcess().Id;
        static Timer beat;
        static Step step;
        static ulong framesWas;
        static int shownWas, lookedAt, foundAt, movedAt, peekedAt, ownUntil = Environment.TickCount;
        // Last four beats
        static readonly int[] span = new int[4], frames = new int[4], ours = new int[4];
        static int age;
        static float before, floor;
        static int hold = Rest;
        // Motion known to be elsewhere
        static float noise;
        static int noiseUntil, stirredAt, pause = Doubt;
        static long noiseIn;
        // Windows 10 cannot count its frames
        static bool open, blind;

        public static void Join(GlassPane p)
        {
            panes.Add(p);
            if (blind) return;
            if (beat == null)
            {
                beat = new Timer { Interval = Beat };
                beat.Tick += delegate { Look(); };
            }
            beat.Start();
        }

        public static void Leave(GlassPane p)
        {
            panes.Remove(p);
            if (panes.Count == 0 && beat != null) beat.Stop();
        }

        // Compositor fades of ours are not motion
        public static void Own(int ms) { ownUntil = Environment.TickCount + ms; }

        // New glass starts in today's state
        public static void Seat(GlassPane p) { p.Start(step != Step.Live && Meets(p.Reads) != 0); }

        // Panel closed: plain again right away
        public static void Shut() { if (open) Opened(); }

        // An open panel keeps live glass
        static bool Opened()
        {
            bool was = open;
            open = false;
            foreach (var p in panes) open |= p.Open;
            if (open == was) return open;
            // DWM needs quiet before the next peek
            movedAt = Environment.TickCount;
            Spread();
            return open;
        }

        static void Look()
        {
            ulong f = framesWas;
            try { DCompositionGetFrameId(2, out f); }
            catch (EntryPointNotFoundException) { blind = true; }
            catch (DllNotFoundException) { blind = true; }
            if (blind) { beat.Stop(); return; }
            int now = Environment.TickCount, ms = now - lookedAt, shown = Island.Cadence.Shown, i = age % 4;
            span[i] = ms;
            frames[i] = (int)Math.Min(1000, f - framesWas);
            ours[i] = shown - shownWas;
            framesWas = f;
            shownWas = shown;
            lookedAt = now;
            // Asleep, just woken, or our own fades
            if (Opened() || ms < 100 || ms > 1500 || now - ownUntil < 0) { age = 0; return; }
            age++;
            if (step == Step.Live) Watch(now);
            else if (!Covered(now)) Go(Step.Live);
            else if (step == Step.Trying) Judge(now);
            else if (step == Step.Plain) Wait(now);
            else Settle(now);
        }

        // Frames a second over the last beats
        static float Rate(int beats, int[] of)
        {
            int n = 0, ms = 0;
            for (int k = 1; k <= beats; k++) { int i = (age - k) & 3; n += of[i]; ms += span[i]; }
            return n * 1000f / ms;
        }

        // Frames beyond rest, our own and the known
        static float Extra(int beats, float known) { return Rate(beats, frames) - Math.Max(Math.Max(Still, known), Rate(beats, ours)); }

        // Live glass: does anything move below?
        static void Watch(int now)
        {
            int beats = age >= 2 && Extra(2, 0) >= AtOnce ? 2 : 4;
            if (age < beats) return;
            if (beats == 4 && Extra(4, 0) < Enter)
            {
                // Still for a while: that noise is over
                if (now - stirredAt >= pause / 6) noiseUntil = now;
                return;
            }
            stirredAt = now;
            if (!Covered(now)) return;
            if (now - noiseUntil < 0 && noiseIn == Scene() && Extra(beats, noise) < Enter) return;
            before = Extra(beats, 0);
            Go(Step.Trying);
        }

        // Plain glass helps when DWM slows down
        static void Judge(int now)
        {
            if (age < 3) return;
            if (Extra(3, 0) > before - Drop)
            {
                // Windows needs a moment to settle
                if (age < Patience) return;
                Elsewhere(now, Rate(3, frames));
                pause = Math.Min(pause * 2, MostDoubt);
                Go(Step.Live);
                return;
            }
            pause = Doubt;
            hold = Rest;
            movedAt = peekedAt = now;
            Go(Step.Plain);
        }

        static void Elsewhere(int now, float rate)
        {
            noise = rate;
            noiseIn = Scene();
            noiseUntil = now + pause;
        }

        static void Wait(int now)
        {
            if (age < 3) return;
            floor = Rate(3, frames);
            int idle = SinceInput(now), quiet = now - movedAt;
            // Touched since: the film may be over
            if (now - idle - peekedAt > 0) hold = Rest;
            if (quiet < hold || idle < Rest && quiet < InUse) return;
            peekedAt = now;
            Go(Step.Peek);
        }

        static void Settle(int now)
        {
            if (age < 3) return;
            if (Extra(3, floor) >= Over)
            {
                movedAt = now;
                hold = Math.Min(hold * 2, Longest);
                Go(Step.Plain);
                return;
            }
            if (floor >= Still + Over) Elsewhere(now, floor);
            Go(Step.Live);
        }

        static void Go(Step next)
        {
            step = next;
            age = 0;
            stirredAt = Environment.TickCount;
            Spread();
            foreach (var p in panes) p.Peek(step == Step.Peek);
        }

        // Every pane over an app follows
        static void Spread()
        {
            foreach (var p in panes)
            {
                var r = p.Reads;
                if (step == Step.Live) p.Calm = false;
                else if (!r.IsEmpty) p.Calm = !p.Open && Meets(r) != 0;
            }
        }

        // Any glass over an app; looks once a second
        static bool Covered(int now)
        {
            if (now - foundAt >= 1000 || now < foundAt)
            {
                foundAt = now;
                FindApps();
                if (step != Step.Live) Spread();
            }
            return Scene() != 0;
        }

        // Which apps lie under our glass
        static long Scene()
        {
            long s = 0;
            foreach (var p in panes) s += Meets(p.Reads);
            return s;
        }

        static long Meets(Rectangle r)
        {
            long s = 0;
            if (!r.IsEmpty) foreach (var a in apps) if (a.Box.IntersectsWith(r)) s += a.Id;
            return s;
        }

        static int SinceInput(int now)
        {
            var i = new LastInput { Size = 8 };
            return GetLastInputInfo(ref i) ? Math.Max(0, now - i.At) : 0;
        }

        static void FindApps()
        {
            apps.Clear();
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
                if (cls == "Progman" || cls == "WorkerW")
                {
                    int shell = pid;
                    EnumChildWindows(h, delegate (IntPtr c, IntPtr z)
                    {
                        int whose;
                        GetWindowThreadProcessId(c, out whose);
                        if (IsWindowVisible(c) && whose != shell) Note(c);
                        return true;
                    }, IntPtr.Zero);
                }
                else Note(h);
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
            apps.Add(new App { Box = Rectangle.FromLTRB(r.L, r.T, r.R, r.B), Id = h.ToInt64() });
        }
    }
}
