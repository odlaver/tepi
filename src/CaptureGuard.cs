using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Tepi
{
    // Windows kept out of recordings, even after DWM restarts
    static class CaptureGuard
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowW(string cls, string title);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool GetWindowDisplayAffinity(IntPtr h, out uint affinity);
        const uint Hidden = Native.WDA_EXCLUDEFROMCAPTURE;
        // A new DWM needs a moment before latches hold
        const int SettleMs = 1500;

        static readonly HashSet<IntPtr> hidden = new HashSet<IntPtr>();
        static IntPtr dwm;
        static int lostTick;
        static bool lost;

        // Older builds would record a black box
        public static readonly bool Can = Environment.OSVersion.Version.Build >= 19041;

        // DWM came back: glass must be rebuilt
        public static event Action Restarted;

        public static bool Exclude(IntPtr h, bool on)
        {
            if (h == IntPtr.Zero || (on && !Can)) return false;
            lock (hidden)
            {
                uint now;
                // Handles get reused, so ask Windows too
                if (on ? hidden.Contains(h) && GetWindowDisplayAffinity(h, out now) && now == Hidden : !hidden.Contains(h)) return true;
                if (!(on ? Latch(h) : Native.SetWindowDisplayAffinity(h, 0)))
                {
                    Log.Write("display affinity failed: " + Marshal.GetLastWin32Error());
                    return false;
                }
                if (on) hidden.Add(h); else hidden.Remove(h);
                return true;
            }
        }

        // Cleared first: a stale latch records as black
        static bool Latch(IntPtr h)
        {
            Native.SetWindowDisplayAffinity(h, 0);
            return Native.SetWindowDisplayAffinity(h, Hidden);
        }

        public static void Relatch()
        {
            lock (hidden)
            {
                hidden.RemoveWhere(h => !IsWindow(h));
                foreach (var h in hidden) Latch(h);
            }
        }

        // Each second: DWM's own window tells when it restarted
        public static void Tick()
        {
            if (!lost)
            {
                if (dwm == IntPtr.Zero) dwm = FindWindowW("Dwm", null);
                if (dwm == IntPtr.Zero || IsWindow(dwm)) return;
                lost = true;
                lostTick = Environment.TickCount;
                return;
            }
            var back = FindWindowW("Dwm", null);
            if (back == IntPtr.Zero || Environment.TickCount - lostTick < SettleMs) return;
            dwm = back;
            lost = false;
            Log.Write("dwm restarted: capture latches renewed");
            Relatch();
            if (Restarted != null) Restarted();
        }
    }
}
