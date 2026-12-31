using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using WinTimer = System.Windows.Forms.Timer;

namespace Tepi
{
    // Leak guard and one trim at rest
    partial class Island
    {
        [StructLayout(LayoutKind.Sequential)]
        struct MemCounters
        {
            public uint cb, PageFaultCount;
            public UIntPtr PeakWorkingSetSize, WorkingSetSize, QuotaPeakPagedPoolUsage, QuotaPagedPoolUsage, QuotaPeakNonPagedPoolUsage, QuotaNonPagedPoolUsage, PagefileUsage, PeakPagefileUsage, PrivateUsage, PrivateWorkingSetSize, SharedCommitUsage;
        }

        [DllImport("psapi.dll")] static extern bool GetProcessMemoryInfo(IntPtr process, ref MemCounters c, uint size);
        [DllImport("user32.dll")] static extern uint GetGuiResources(IntPtr process, uint kind);

        const double LeakMb = 150, FreedMb = 10;
        DateTime collectUtc, breakdownUtc;
        // Quiet this long after motion, then trim
        const int RestMs = 3000;
        readonly WinTimer trimTimer = new WinTimer { Interval = RestMs };
        DateTime leakCheckUtc;
        bool trimWanted;

        // Private bytes, what the process really holds
        static double PrivateMb()
        {
            var c = new MemCounters { cb = (uint)Marshal.SizeOf(typeof(MemCounters)) };
            if (!GetProcessMemoryInfo(Native.GetCurrentProcess(), ref c, c.cb)) return 0;
            return c.PrivateUsage.ToUInt64() / 1048576.0;
        }

        // Per minute: collect past leak line
        void MemoryWatch()
        {
            var now = DateTime.UtcNow;
            if ((now - leakCheckUtc).TotalSeconds < 60) return;
            double mb = PrivateMb();
            if (mb > LeakMb && (now - breakdownUtc).TotalHours >= 1) { breakdownUtc = now; LogMemory(mb); }
            // Busy: ask again next tick
            if (!AtRest()) return;
            leakCheckUtc = now;
            if (mb > LeakMb)
            {
                if (now < collectUtc) return;
                Trim();
                double after = PrivateMb();
                // Little freed: try far less often
                collectUtc = now.AddSeconds(mb - after < FreedMb ? 599 : 59);
                Log.Write("memory " + mb.ToString("0") + " MB private, " + after.ToString("0") + " MB after collecting");
                return;
            }
            // Pages crept back while idle: trim again
            if ((now - lastMotionUtc).TotalSeconds > 30 && WorkingSetMb() > trimmedMb + DriftMb) Trim();
        }

        // Nothing moving, nothing open
        bool AtRest()
        {
            if (animating || expanded || current == View.Panel || PrompterOn || dragId != null || DrawGate.Moving) return false;
            if (dockWin != null && dockWin.Busy) return false;
            foreach (Form f in Application.OpenForms) if (f is KitWindow && f.Visible) return false;
            return true;
        }

        // Where a large footprint sits
        void LogMemory(double mb)
        {
            try
            {
                var on = new List<string>();
                if (dockWin != null) on.Add("dock");
                if (topBar != null) on.Add("bar");
                if (lyricWin != null) on.Add("lyrics");
                if (dictState != DictState.Off) on.Add("dictate");
                if (HearOn) on.Add("listen");
                if (RapatOn) on.Add("meeting");
                if (CaptureShown) on.Add("capture");
                if (ConvertOn) on.Add("convert");
                if (MirrorOn) on.Add("mirror");
                if (PrompterOn) on.Add("prompter");
                if (idleScreen != null && !idleScreen.IsDisposed) on.Add("idle screen");
                if (phone != null) on.Add("phone");
                var caches = new List<KeyValuePair<long, string>>();
                Tally(caches, "start icons", StartCard.CachedIcons());
                if (dockWin != null) Tally(caches, "dock icons", dockWin.CachedIcons());
                Tally(caches, "covers", coverCache.Values);
                Tally(caches, "shadows", shadows.Values);
                Tally(caches, "tab icons", tabIcons.Values);
                var history = new List<Bitmap>();
                long png = 0;
                foreach (var c in clips) { if (c.Thumb != null) history.Add(c.Thumb); if (c.Png != null) png += c.Png.Length; }
                Tally(caches, "clipboard", history, png);
                var thumbs = new List<Bitmap>();
                foreach (var item in shelf) if (item.Thumb != null) thumbs.Add(item.Thumb);
                Tally(caches, "shelf", thumbs);
                caches.Sort((a, b) => b.Key.CompareTo(a.Key));
                var top = new List<string>();
                for (int i = 0; i < caches.Count && i < 3; i++) top.Add(caches[i].Value);
                Log.Write("memory " + mb.ToString("0") + " MB: heap " + (GC.GetTotalMemory(false) / 1048576.0).ToString("0") + " MB, gdi " +
                          GetGuiResources(Native.GetCurrentProcess(), 0) + ", user " + GetGuiResources(Native.GetCurrentProcess(), 1) +
                          "; on " + string.Join(", ", on.ToArray()) + "; caches " + string.Join(", ", top.ToArray()));
            }
            catch (Exception ex) { Log.Write("memory breakdown: " + ex.Message); }
        }

        // Count and pixel bytes of one cache
        static void Tally(List<KeyValuePair<long, string>> into, string name, IEnumerable<Bitmap> pictures, long extra = 0)
        {
            int n = 0;
            long bytes = extra;
            foreach (var b in pictures)
            {
                if (b == null) continue;
                n++;
                bytes += (long)b.Width * b.Height * 4;
            }
            if (n > 0) into.Add(new KeyValuePair<long, string>(bytes, name + " " + n + " (" + (bytes / 1048576.0).ToString("0.0") + " MB)"));
        }

        sealed partial class DockWindow
        {
            public List<Bitmap> CachedIcons()
            {
                var all = new List<Bitmap>();
                foreach (var cache in new[] { icons, restIcons, bigIcons, restDim, bigDim, ghosts, stackIcons, groupIcons }) all.AddRange(cache.Values);
                return all;
            }
        }

        // Working set grown this much since a trim
        const double DriftMb = 6;
        double trimmedMb;

        static double WorkingSetMb()
        {
            var c = new MemCounters { cb = (uint)Marshal.SizeOf(typeof(MemCounters)) };
            if (!GetProcessMemoryInfo(Native.GetCurrentProcess(), ref c, c.cb)) return 0;
            return c.WorkingSetSize.ToUInt64() / 1048576.0;
        }

        // Big view gone: trim once it rests
        void TrimSoon()
        {
            trimWanted = true;
            RestTimer();
        }

        // Motion ended: restart the rest countdown
        void RestTimer()
        {
            if (!trimWanted) return;
            trimTimer.Stop();
            trimTimer.Start();
        }

        void TrimAtRest()
        {
            // Busy again: wait for the next rest
            if (!trimWanted) return;
            if (!AtRest())
            {
                // Island motion re-arms by itself
                if (!animating && !expanded) RestTimer();
                return;
            }
            if ((DateTime.UtcNow - lastMotionUtc).TotalMilliseconds < RestMs - 100) { RestTimer(); return; }
            trimWanted = false;
            Trim();
        }

        void Trim()
        {
            double t0 = clock.Elapsed.TotalMilliseconds;
            // Close holes left by large arrays
            System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect();
            GC.WaitForPendingFinalizers();
            Native.SetProcessWorkingSetSize(Native.GetCurrentProcess(), (IntPtr)(-1), (IntPtr)(-1));
            trimmedMb = WorkingSetMb();
            if (fpsLog) Log.Write("trim " + (clock.Elapsed.TotalMilliseconds - t0).ToString("0.0") + "ms");
        }
    }
}
