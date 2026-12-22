using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Tepi
{
    // One tray log line per program, reason, day
    static class TrayOnce
    {
        const int Max = 128;
        static readonly object gate = new object();
        static readonly Dictionary<string, string> seen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        static string Today { get { return DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture); } }

        public static void Write(string reason, string who, string line)
        {
            string key = reason + "|" + who, day = Today;
            lock (gate)
            {
                string was;
                if (seen.TryGetValue(key, out was) && was == day) return;
                if (seen.Count >= Max) seen.Clear();
                seen[key] = day;
            }
            Log.Write(line);
        }

        public static List<string> Keys()
        {
            var list = new List<string>();
            lock (gate) foreach (var kv in seen) if (kv.Value == Today) list.Add(kv.Key);
            return list;
        }

        public static void Recall(string day, string key)
        {
            if (day == Today && key.Length < 200) lock (gate) if (seen.Count < Max) seen[key] = day;
        }
    }

    // Icons kept while the Dock tray is off
    static class TrayMemo
    {
        const int MaxBytes = 512 * 1024, MaxPicture = 256 * 1024, MaxIcons = 40;

        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, int pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll")] static extern int GetCurrentProcessId();
        [DllImport("kernel32.dll")] static extern bool GetProcessTimes(IntPtr h, out long born, out long gone, out long kernel, out long user);

        static string FilePath { get { return Path.Combine(Settings.Dir, "tray.txt"); } }

        // Start time; with the pid it names one process
        public static long Born(int pid)
        {
            IntPtr h = OpenProcess(0x1000, false, pid);
            if (h == IntPtr.Zero) return 0;
            try
            {
                long born, a, b, c;
                return GetProcessTimes(h, out born, out a, out b, out c) ? born : 0;
            }
            finally { CloseHandle(h); }
        }

        // Only apps not known to add icons again
        public static void Save(TrayHost host)
        {
            try
            {
                var sb = new StringBuilder("1\n");
                foreach (var key in TrayOnce.Keys()) sb.Append("n\t").Append(DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture)).Append('\t').Append(key).Append('\n');
                int self = GetCurrentProcessId(), n = 0;
                foreach (var ic in host.Snapshot())
                {
                    if (ic.Lost || ic.IsSystem || !ic.Added || ic.Answers || ic.Callback == 0 || ic.Pid == self || !IsWindow(ic.Hwnd)) continue;
                    long born = Born(ic.Pid);
                    if (born == 0 || ++n > MaxIcons) continue;
                    var pic = Encode(host.Picture(ic));
                    if (pic == null) continue;
                    sb.Append("i\t").Append(ic.Hwnd.ToInt64()).Append('\t').Append(ic.Pid).Append('\t').Append(born).Append('\t').Append(ic.Uid).Append('\t').Append(ic.Callback).Append('\t').Append(ic.Version)
                      .Append('\t').Append(ic.Guid.ToString()).Append('\t').Append(ic.Hidden ? 1 : 0).Append('\t').Append(ic.ShowTip ? 1 : 0)
                      .Append('\t').Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(ic.Tip))).Append('\t').Append(Convert.ToBase64String(pic)).Append('\n');
                }
                DiskQueue.Replace(FilePath, Encoding.UTF8.GetBytes(sb.ToString()));
            }
            catch (Exception ex) { Log.Write("tray memo: " + ex.Message); }
        }

        // Read once, then gone
        public static List<TrayIcon> Load()
        {
            var list = new List<TrayIcon>();
            try
            {
                DiskQueue.Flush();
                var f = new FileInfo(FilePath);
                if (!f.Exists) return list;
                string text = f.Length <= MaxBytes ? File.ReadAllText(FilePath, Encoding.UTF8) : "";
                f.Delete();
                var lines = text.Split('\n');
                if (lines[0] != "1") return list;
                foreach (var line in lines)
                {
                    var p = line.Split('\t');
                    if (p.Length == 3 && p[0] == "n") TrayOnce.Recall(p[1], p[2]);
                    if (p.Length != 12 || p[0] != "i" || list.Count >= MaxIcons) continue;
                    try { var ic = Parse(p); if (ic != null) list.Add(ic); }
                    catch (FormatException) { }
                    catch (OverflowException) { }
                }
            }
            catch (Exception ex) { Log.Write("tray memo: " + ex.Message); }
            return list;
        }

        // Same window of the same process, or nothing
        static TrayIcon Parse(string[] p)
        {
            var inv = CultureInfo.InvariantCulture;
            var ic = new TrayIcon { Hwnd = new IntPtr(long.Parse(p[1], inv)), Pid = int.Parse(p[2], inv), Uid = uint.Parse(p[4], inv), Callback = uint.Parse(p[5], inv), Version = uint.Parse(p[6], inv), Guid = new Guid(p[7]), Hidden = p[8] == "1", ShowTip = p[9] == "1", Added = true };
            int pid;
            if (!IsWindow(ic.Hwnd)) return null;
            GetWindowThreadProcessId(ic.Hwnd, out pid);
            if (pid != ic.Pid || Born(pid) != long.Parse(p[3], inv)) return null;
            ic.Exe = ShellApp.ProcessPath(pid);
            ic.Tip = Encoding.UTF8.GetString(Convert.FromBase64String(p[10]));
            ic.Own = Decode(Convert.FromBase64String(p[11]));
            return ic;
        }

        static byte[] Encode(Bitmap b)
        {
            if (b == null) return null;
            using (var small = Fit(b))
            using (var ms = new MemoryStream()) { small.Save(ms, ImageFormat.Png); return ms.ToArray(); }
        }

        public static Bitmap Decode(byte[] png)
        {
            if (png == null || png.Length == 0 || png.Length > MaxPicture) return null;
            try
            {
                DrawGate.Wait();
                using (var ms = new MemoryStream(png))
                using (var b = new Bitmap(ms))
                    return b.Width > 1024 || b.Height > 1024 ? null : Fit(b);
            }
            catch (Exception) { return null; }
        }

        // Copy of at most 48 px
        static Bitmap Fit(Bitmap b)
        {
            float k = Math.Min(1f, 48f / Math.Max(b.Width, b.Height));
            var to = new Bitmap(Math.Max(1, (int)(b.Width * k)), Math.Max(1, (int)(b.Height * k)), PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(to))
            {
                g.InterpolationMode = k < 1 ? InterpolationMode.HighQualityBicubic : InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(b, new Rectangle(0, 0, to.Width, to.Height), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel);
            }
            return to;
        }
    }
}
