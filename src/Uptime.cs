using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Tepi
{
    // Time since the last Windows restart
    static class Uptime
    {
        [DllImport("kernel32.dll")]
        static extern ulong GetTickCount64();

        static int fast = -1;

        // Read when asked, nothing polls
        public static TimeSpan Now() { return TimeSpan.FromMilliseconds(GetTickCount64()); }

        // Fast startup keeps the count across a shutdown
        public static bool FastStartup()
        {
            if (fast >= 0) return fast == 1;
            fast = 0;
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager\Power"))
                    if (k != null && Convert.ToInt32(k.GetValue("HiberbootEnabled", 0)) == 1) fast = 1;
            }
            catch (Exception) { }
            return fast == 1;
        }

        public static string Text(TimeSpan t)
        {
            if (t.TotalDays >= 1) return Lang.F("{0} hari {1} jam", (int)t.TotalDays, t.Hours);
            if (t.TotalHours >= 1) return Lang.F("{0} jam {1} menit", t.Hours, t.Minutes);
            return Lang.F("{0} menit", t.Minutes);
        }

        // Dock hover label
        public static string Label() { return Lang.F("Menyala {0} sejak restart terakhir", Text(Now())); }

        // Settings row detail
        public static string Detail()
        {
            string s = Lang.F("{0} sejak restart terakhir", Text(Now()));
            return FastStartup() ? s + ". " + Lang.T("Mulai Cepat nyala: mematikan PC tidak mengatur ulang hitungan ini") : s;
        }
    }
}
