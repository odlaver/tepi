using System;
using System.Threading;

namespace Tepi
{
    // Background GDI+ stands aside while animating
    static class DrawGate
    {
        const int QuietMs = 50, MaxWaitMs = 400, BurstMs = 2000;
        static volatile int last, ui;
        static volatile bool seen;
        // Per thread: waiting spent this burst
        [ThreadStatic] static int spent, since;

        // UI thread, once per animation frame
        public static void Busy()
        {
            ui = Thread.CurrentThread.ManagedThreadId;
            last = Environment.TickCount;
            seen = true;
        }

        public static bool Moving { get { return seen && (uint)(Environment.TickCount - last) < QuietMs; } }

        // Call before GDI+ work; never holds UI
        public static void Wait()
        {
            if (!Moving || Thread.CurrentThread.ManagedThreadId == ui) return;
            int now = Environment.TickCount;
            if ((uint)(now - since) > BurstMs) { since = now; spent = 0; }
            while (Moving && spent < MaxWaitMs)
            {
                Thread.Sleep(15);
                int t = Environment.TickCount;
                spent += Math.Max(1, t - now);
                now = t;
            }
        }
    }
}
