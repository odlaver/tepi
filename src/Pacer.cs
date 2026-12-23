using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace Tepi
{
    // UtcNow moves in uneven steps; motion shows it
    static class FineClock
    {
        [DllImport("kernel32.dll")] static extern void GetSystemTimePreciseAsFileTime(out long at);

        public static DateTime Utc { get { long at; GetSystemTimePreciseAsFileTime(out at); return DateTime.FromFileTimeUtc(at); } }
    }

    partial class Island
    {
        // Timer look-alike on the vsync pacer
        internal sealed class PacedTimer
        {
            static readonly int Msg = Taskbar.RegisterWindowMessage("TepiPacedTick");
            static Sink sink;
            static readonly System.Collections.Generic.List<PacedTimer> live = new System.Collections.Generic.List<PacedTimer>();

            public event EventHandler Tick;
            public bool Enabled { get; private set; }

            public void Start()
            {
                Enabled = true;
                if (!live.Contains(this)) live.Add(this);
                if (sink == null) sink = new Sink();
                sink.Pacer.Want();
            }

            public void Stop() { Enabled = false; }

            public void Dispose() { Stop(); }

            static void Fire()
            {
                try
                {
                    foreach (var t in live.ToArray())
                    {
                        var h = t.Tick;
                        if (t.Enabled && h != null) h(t, EventArgs.Empty);
                    }
                }
                finally
                {
                    live.RemoveAll(t => !t.Enabled);
                    sink.Pacer.Done(live.Count > 0);
                }
            }

            // Message-only window the pacer posts to
            sealed class Sink : System.Windows.Forms.NativeWindow
            {
                public readonly DockPacer Pacer;

                public Sink()
                {
                    CreateHandle(new System.Windows.Forms.CreateParams { Parent = new IntPtr(-3) });
                    Pacer = new DockPacer(Handle, Msg);
                }

                protected override void WndProc(ref System.Windows.Forms.Message m)
                {
                    if (m.Msg == Msg) { Fire(); return; }
                    base.WndProc(ref m);
                }
            }
        }

        // Frames per refresh, fast screens included
        internal sealed class Cadence
        {
            [DllImport("dwmapi.dll")] static extern int DwmGetCompositionTimingInfo(IntPtr hwnd, byte[] info);

            public double Period = 1000.0 / 60;
            double cost, readMs = double.MinValue;
            bool full = true;

            // Largest whole divisor keeping 60 fps
            public static int Whole(double periodMs) { return Math.Max(1, (int)(1000.0 / periodMs / 60 + 0.02)); }

            // Least time between frames, in ms
            public static double Gap(double periodMs, int divisor) { return divisor == 1 ? Math.Min(12, periodMs * 0.75) : periodMs * (divisor - 0.5); }

            // Whole refreshes, so late wakes look even
            public float Advance(double now, ref double last)
            {
                double p = Period / 1000, step = Math.Max(1, Math.Round((now - last) / p)) * p;
                last = Math.Abs(now - last - step) < p ? last + step : now;
                return (float)Math.Min(0.05, step);
            }

            // Decaying peak of recent frame times
            // Since: naps up to the frame's start
            public void Spent(double ms, double since) { cost = Math.Max(ms - (Naps - since), cost * 0.9); }

            // Time slept before presenting, never drawing
            public static double Naps { get; private set; }

            // 1 while frames fit half a refresh
            public int Divisor(double nowMs)
            {
                if (nowMs - readMs > 2000 || nowMs < readMs)
                {
                    readMs = nowMs;
                    double ms = RefreshMs();
                    if (ms > 1 && ms < 100) { Period = refresh = ms; safe = 2 + ms / 2; }
                }
                full = cost < Period * (full ? 0.5 : 0.4);
                return full ? 1 : Whole(Period);
            }

            // Windows 11 wakes us right at the refresh
            [DllImport("dcomp.dll")] static extern uint DCompositionWaitForCompositorClock(uint count, IntPtr[] handles, uint ms);
            [DllImport("kernel32.dll")] static extern IntPtr CreateWaitableTimerExW(IntPtr security, IntPtr name, int flags, int access);
            [DllImport("kernel32.dll")] static extern bool SetWaitableTimer(IntPtr timer, ref long due, int period, IntPtr done, IntPtr arg, bool resume);
            [DllImport("kernel32.dll")] static extern int WaitForSingleObject(IntPtr handle, int ms);
            static bool onClock = true;
            static double clockFrom, beat = -1000, safe = 10, refresh = 1000.0 / 60;
            static bool asks = true;
            [ThreadStatic] static IntPtr nap;
            double woke, tick;
            int rush;

            static double Now { get { return Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency; } }

            // DwmFlush comes back only after DWM draws
            static bool Tick()
            {
                if (onClock && Now >= clockFrom)
                    try
                    {
                        uint r = DCompositionWaitForCompositorClock(0, null, 100);
                        if (r == 0) { beat = Now; return true; }
                        // No beat: DwmFlush for a while
                        if (r == uint.MaxValue) onClock = false;
                        else clockFrom = Now + 5000;
                    }
                    catch (EntryPointNotFoundException) { onClock = false; }
                return Native.DwmFlush() == 0;
            }

            const double Edge = 0.6;

            // Windows 11 tells when DWM is composing
            [DllImport("dcomp.dll")] static extern int DCompositionGetFrameId(int kind, out ulong id);
            static bool Composing()
            {
                ulong begun = 0, done = 0;
                if (asks)
                    try { asks = DCompositionGetFrameId(0, out begun) == 0 && DCompositionGetFrameId(1, out done) == 0; }
                    catch (EntryPointNotFoundException) { asks = false; }
                return begun > done;
            }

            // Next refresh; false when the compositor stands still
            public bool Wait()
            {
                for (;;)
                {
                    if (!Tick()) return false;
                    double now = Now, near = Period * 0.6;
                    // A faster second screen ticks more often
                    rush = Math.Max(0, Math.Min(6, rush + (now - tick < near ? 1 : -1)));
                    tick = now;
                    if (onClock && rush > 2 && now - woke < near) continue;
                    woke = now;
                    return true;
                }
            }

            // Refreshes that carried our own frames
            public static int Shown { get; private set; }
            static double shownAt = -1000;

            // While composing, DWM still takes new content
            // but no new glass: send both after it
            public static void Land()
            {
                double from = Now, now = from;
                if (from - shownAt > 5) { shownAt = from; Shown++; }
                bool busy = Composing();
                // Windows 10: past the middle of the refresh
                double left = beat + safe - from;
                if (!asks) { if (left >= 0.3 && left <= safe) Nap(left); }
                else for (; now - from < refresh * 1.5; now = Now, busy = Composing())
                {
                    double at = (now - beat) % refresh, rest = refresh - at;
                    // Both must fit before the next refresh
                    if (at < Edge || rest < Edge) Nap(at < Edge ? Edge - at : rest + Edge);
                    else if (busy) Nap(0.6);
                    else break;
                }
                Naps += Now - from;
            }

            static void Nap(double ms)
            {
                if (nap == IntPtr.Zero) nap = CreateWaitableTimerExW(IntPtr.Zero, IntPtr.Zero, 2, 0x1F0003);
                long due = -(long)(ms * 10000);
                if (nap != IntPtr.Zero && SetWaitableTimer(nap, ref due, 0, IntPtr.Zero, IntPtr.Zero, false)) WaitForSingleObject(nap, 20);
                else Thread.Sleep(1);
            }

            public static double RefreshMs()
            {
                // Packed DWM_TIMING_INFO; period at byte 12
                var info = new byte[292];
                BitConverter.GetBytes(info.Length).CopyTo(info, 0);
                if (DwmGetCompositionTimingInfo(IntPtr.Zero, info) != 0) return 0;
                return BitConverter.ToInt64(info, 12) * 1000.0 / Stopwatch.Frequency;
            }
        }

        // Frames on vsync, only while asked
        sealed class DockPacer
        {
            [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

            readonly IntPtr hwnd;
            readonly int msg;
            readonly AutoResetEvent wake = new AutoResetEvent(false);
            volatile bool run = true, want;
            int posted;
            readonly Stopwatch sw = Stopwatch.StartNew();
            readonly Cadence cadence = new Cadence();
            double postedMs, postedNaps;

            public DockPacer(IntPtr hwnd, int msg)
            {
                this.hwnd = hwnd;
                this.msg = msg;
                new Thread(Prof.Wrap(Loop)) { IsBackground = true, Name = "dock frames" }.Start();
            }

            // A frame is coming anyway
            public bool Running { get { return want; } }

            public float Advance(double now, ref double last) { return cadence.Advance(now, ref last); }

            // True when frames were idle until now
            public bool Want()
            {
                bool idle = !want;
                want = true;
                wake.Set();
                return idle;
            }

            public void Done(bool more)
            {
                // Frame time, queue wait included
                cadence.Spent(sw.Elapsed.TotalMilliseconds - postedMs, postedNaps);
                DrawGate.Busy();
                if (!more) want = false;
                Interlocked.Exchange(ref posted, 0);
            }

            public void Stop()
            {
                run = false;
                wake.Set();
            }

            void Loop()
            {
                double last = -100;
                while (run)
                {
                    if (!want) { wake.WaitOne(); continue; }
                    if (!cadence.Wait()) Thread.Sleep(15);
                    double now = sw.Elapsed.TotalMilliseconds;
                    int divisor = cadence.Divisor(now);
                    if (now - last < Cadence.Gap(cadence.Period, divisor)) continue;
                    if (Interlocked.CompareExchange(ref posted, 1, 0) != 0) continue;
                    last = postedMs = now;
                    postedNaps = Cadence.Naps;
                    if (!PostMessage(hwnd, msg, IntPtr.Zero, IntPtr.Zero)) Interlocked.Exchange(ref posted, 0);
                }
            }
        }
    }
}
