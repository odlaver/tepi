using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace Tepi
{
    static class Log
    {
        static readonly object gate = new object();
        const long RotateBytes = 512 * 1024;

        public static string FilePath { get { return Path.Combine(Settings.Dir, "tepi.log"); } }

        // Repeats inside a minute are counted
        static string previous;
        static DateTime previousUtc;
        static int skipped;

        public static void Write(string message)
        {
            try
            {
                string text;
                lock (gate)
                {
                    var utc = DateTime.UtcNow;
                    if (message == previous && (utc - previousUtc).TotalSeconds < 60)
                    {
                        skipped++;
                        return;
                    }
                    string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ");
                    text = stamp + message + Environment.NewLine;
                    if (skipped > 0) text = stamp + "(previous line " + skipped + " more times)" + Environment.NewLine + text;
                    previous = message;
                    previousUtc = utc;
                    skipped = 0;
                }
                DiskQueue.Append(text);
            }
            catch (Exception) { }
        }

        // Disk writer only
        public static void Commit(string lines)
        {
            try
            {
                Directory.CreateDirectory(Settings.Dir);
                Rotate();
                File.AppendAllText(FilePath, lines);
            }
            catch (Exception) { }
        }

        // One older file, tepi.log.1
        static void Rotate()
        {
            var current = new FileInfo(FilePath);
            if (!current.Exists || current.Length <= RotateBytes) return;
            string older = FilePath + ".1";
            File.Delete(older);
            current.MoveTo(older);
        }
    }

    // key=value store in %APPDATA%\Tepi\settings.ini
    class Settings
    {
        // TEPI_DIR: isolated copy for test runs
        static readonly string testDir = Environment.GetEnvironmentVariable("TEPI_DIR");
        public static bool TestMode { get { return !string.IsNullOrEmpty(testDir); } }

        public static readonly string Dir = TestMode ? Path.GetFullPath(testDir) : Paket.DataDir(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Tepi"));

        // Agent config home; tests get a fake
        public static string Home
        {
            get
            {
                string home = Environment.GetEnvironmentVariable("TEPI_HOME");
                if (!string.IsNullOrEmpty(home)) return home;
                return TestMode ? Path.Combine(Dir, "home") : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            }
        }

        public static bool FakeHome { get { return TestMode || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TEPI_HOME")); } }

        // Test copies run beside the real island
        public static string MutexName
        {
            get { return TestMode ? @"Local\TepiIsland-" + (Dir.ToLowerInvariant().GetHashCode() & 0x7fffffff) : @"Local\TepiIsland"; }
        }

        // Sorted, so the file lists A-Z
        readonly SortedDictionary<string, string> entries = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public readonly string FilePath = Path.Combine(Dir, "settings.ini");

        // No settings file yet: a first run
        public readonly bool Fresh;

        public Settings()
        {
            DiskQueue.Flush();
            Fresh = !File.Exists(FilePath);
            Load();
        }

        // One ini line; false for blanks and comments
        public static bool ParseLine(string raw, out string key, out string value)
        {
            key = value = null;
            string line = raw.Trim().TrimStart('﻿');
            if (line.Length == 0 || line[0] == '#') return false;
            var halves = line.Split(new[] { '=' }, 2);
            if (halves.Length < 2 || halves[0].Length == 0) return false;
            key = halves[0].Trim();
            value = halves[1].Trim();
            return true;
        }

        public void Load()
        {
            // Pending saves land before reading
            DiskQueue.Flush();
            var read = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (File.Exists(FilePath))
                {
                    // Shared read; saves may replace it
                    using (var fs = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var reader = new StreamReader(fs, Encoding.UTF8))
                    {
                        string key, value;
                        for (var raw = reader.ReadLine(); raw != null; raw = reader.ReadLine())
                            if (ParseLine(raw, out key, out value)) read[key] = value;
                    }
                }
            }
            catch (Exception ex) { Log.Write("settings load: " + ex.Message); }
            lock (entries)
            {
                entries.Clear();
                foreach (var kv in read) entries.Add(kv.Key, kv.Value);
            }
        }

        public void Save()
        {
            try
            {
                var text = new StringBuilder();
                // Snapshot and queue in one order
                lock (entries)
                {
                    foreach (var kv in entries) text.Append(kv.Key).Append('=').Append(kv.Value).Append("\r\n");
                    DiskQueue.Replace(FilePath, new UTF8Encoding(false).GetBytes(text.ToString()));
                }
            }
            catch (Exception ex) { Log.Write("settings save: " + ex.Message); }
        }

        public bool Has(string key) { return Get(key, "").Length > 0; }

        // Values shown by the tour, never stored
        Dictionary<string, string> shown;
        int shownTo;

        public void Lend(Dictionary<string, string> values)
        {
            shownTo = Environment.CurrentManagedThreadId;
            shown = values;
        }

        public string Get(string key, string fallback)
        {
            string v;
            var lent = shown;
            if (lent != null && shownTo == Environment.CurrentManagedThreadId && lent.TryGetValue(key, out v)) return v;
            lock (entries)
                if (entries.TryGetValue(key, out v)) return v;
            return fallback;
        }

        public int GetInt(string key, int fallback)
        {
            int n;
            if (!int.TryParse(Get(key, ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) n = fallback;
            return n;
        }

        static readonly HashSet<string> Yes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "1", "true" };
        static readonly HashSet<string> No = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "0", "false" };

        public bool GetBool(string key, bool fallback)
        {
            string v = Get(key, "");
            if (Yes.Contains(v)) return true;
            return !No.Contains(v) && fallback;
        }

        // Bools stored as 1/0, numbers invariant
        static readonly char[] Breaks = { '\r', '\n' };

        public void Set(string key, object value)
        {
            string text = value is bool ? ((bool)value ? "1" : "0") : Convert.ToString(value, CultureInfo.InvariantCulture);
            // One value never becomes two lines
            if (text.IndexOfAny(Breaks) >= 0) text = string.Join(" ", text.Split(Breaks, StringSplitOptions.RemoveEmptyEntries));
            lock (entries) entries[key] = text;
        }

        public void Remove(string key) { lock (entries) entries.Remove(key); }

        public List<string> Keys() { lock (entries) return new List<string>(entries.Keys); }

        public void Toggle(string key, bool fallback)
        {
            Set(key, !GetBool(key, fallback));
            Save();
        }
    }

    // HKCU Run entry named Tepi
    static class AutoStart
    {
        const string Entry = "Tepi";
        const string Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

        static RegistryKey RunKey(bool write)
        {
            const string path = @"Software\Microsoft\Windows\CurrentVersion\Run";
            return write ? Registry.CurrentUser.CreateSubKey(path) : Registry.CurrentUser.OpenSubKey(path);
        }

        public static bool Enabled
        {
            get
            {
                if (Paket.Ada) return Paket.Startup;
                using (var run = RunKey(false))
                    if (run == null || run.GetValue(Entry) == null) return false;
                // Odd first byte: off in Task Manager
                using (var ok = Registry.CurrentUser.OpenSubKey(Approved))
                {
                    var flag = ok != null ? ok.GetValue(Entry) as byte[] : null;
                    return flag == null || flag.Length == 0 || (flag[0] & 1) == 0;
                }
            }
            set
            {
                if (Settings.TestMode)
                {
                    Log.Write("test mode: autostart untouched");
                    return;
                }
                if (Paket.Ada) { Paket.Startup = value; return; }
                using (var run = RunKey(true))
                {
                    if (!value) { run.DeleteValue(Entry, false); return; }
                    run.SetValue(Entry, '"' + System.Windows.Forms.Application.ExecutablePath + '"');
                }
                using (var ok = Registry.CurrentUser.OpenSubKey(Approved, true))
                    if (ok != null) ok.DeleteValue(Entry, false);
            }
        }

        // Tepi.exe moved: the entry follows
        public static void Follow()
        {
            if (Settings.TestMode || Paket.Ada) return;
            using (var run = RunKey(true))
            {
                string old = run.GetValue(Entry) as string;
                if (string.IsNullOrEmpty(old) || File.Exists(old.Trim().Trim('"'))) return;
                run.SetValue(Entry, '"' + System.Windows.Forms.Application.ExecutablePath + '"');
                Log.Write("autostart: path updated");
            }
        }
    }

    // Damped spring; K/D retuned for jelly
    class Spring
    {
        public float Value, Velocity, Target, K, D;
        readonly float epsilon;
        // Small fixed steps stay stable
        const float MaxStep = 0.002f;

        public Spring(float value, float k, float d, float epsilon)
        {
            Value = Target = value;
            K = k;
            D = d;
            this.epsilon = epsilon;
        }

        public void Step(float dt)
        {
            if (Settled)
            {
                Snap(Target);
                return;
            }
            int n = (int)Math.Ceiling(dt / MaxStep);
            if (n < 1) n = 1;
            float h = dt / n;
            while (n-- > 0)
            {
                float accel = K * (Target - Value) - D * Velocity;
                Velocity += accel * h;
                Value += Velocity * h;
            }
        }

        public bool Settled
        {
            get { return Math.Abs(Target - Value) < epsilon && Math.Abs(Velocity) < 6 * epsilon; }
        }

        public void Snap(float v)
        {
            Value = Target = v;
            Velocity = 0;
        }
    }

    // Reduced motion: Windows setting or Tepi's
    static class Anim
    {
        public static bool Reduced;
        // motion.feel: tenang, bawaan, lincah
        public static float Pace = 1, Bounce = 1;

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool SystemParametersInfo(uint action, uint param, out bool value, uint winIni);

        // motion.reduce: auto, 1, 0
        public static void Read(Settings settings)
        {
            string feel = settings.Get("motion.feel", "bawaan");
            Pace = feel == "tenang" ? 1.15f : feel == "lincah" ? 0.88f : 1;
            Bounce = feel == "tenang" ? 0 : feel == "lincah" ? 0.85f : 1;
            string v = settings.Get("motion.reduce", "auto");
            if (v == "1") { Reduced = true; return; }
            if (v == "0") { Reduced = false; return; }
            bool on;
            Reduced = SystemParametersInfo(0x1042, 0, out on, 0) && !on;
        }

        public static float Response(float seconds) { return seconds * Pace; }

        // Seconds since last call, sane after idle
        public static float Dt(ref long last)
        {
            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            double s = (double)(now - last) / System.Diagnostics.Stopwatch.Frequency;
            last = now;
            return s > 0.1 || s <= 0 ? 0.016f : (float)s;
        }

        // Calm never overshoots
        public static float Damping(float zeta)
        {
            if (Reduced || Bounce == 0) return Math.Max(1f, zeta);
            return zeta >= 1 ? zeta : Math.Max(0.45f, zeta * Bounce);
        }
    }

    static class Ease
    {
        public static float Clamp01(float t) { return Math.Min(1f, Math.Max(0f, t)); }

        public static float OutCubic(float t)
        {
            float rest = 1 - Clamp01(t);
            return 1 - rest * rest * rest;
        }

        public static float InOutCubic(float t) { t = Clamp01(t); return t < 0.5f ? 4 * t * t * t : 1 - (float)Math.Pow(-2 * t + 2, 3) / 2; }
        public static float OutExpo(float t) { t = Clamp01(t); return t >= 1 ? 1 : 1 - (float)Math.Pow(2, -10 * t); }

        // Overshoots about 10% before settling
        public static float OutBack(float t)
        {
            float back = Clamp01(t) - 1, sq = back * back;
            return 1 + 2.5f * sq * back + 1.5f * sq;
        }

        // Overshoot unless motion is reduced
        public static float Pop(float t) { return Anim.Reduced ? OutCubic(t) : OutBack(t); }

        public static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
    }

    // Loose JSON access over JavaScriptSerializer output
    static class Json
    {
        public static object Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            return new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 }.DeserializeObject(text);
        }

        public static string Encode(object value)
        {
            return new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 }.Serialize(value);
        }

        // Sorted keys: same request, same text
        public static string Canonical(object value)
        {
            var sb = new StringBuilder();
            Canon(value, sb);
            return sb.ToString();
        }

        static void Canon(object o, StringBuilder sb)
        {
            var d = o as Dictionary<string, object>;
            if (d != null)
            {
                var keys = new List<string>(d.Keys);
                keys.Sort(StringComparer.Ordinal);
                sb.Append('{');
                for (int i = 0; i < keys.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append(Encode(keys[i])).Append(':');
                    Canon(d[keys[i]], sb);
                }
                sb.Append('}');
                return;
            }
            var list = o as ArrayList;
            var arr = o as object[] ?? (list != null ? list.ToArray() : null);
            if (arr != null)
            {
                sb.Append('[');
                for (int i = 0; i < arr.Length; i++)
                {
                    if (i > 0) sb.Append(',');
                    Canon(arr[i], sb);
                }
                sb.Append(']');
                return;
            }
            sb.Append(Encode(o));
        }

        public static string Sha256(string text)
        {
            using (var h = SHA256.Create())
            {
                var bytes = h.ComputeHash(Encoding.UTF8.GetBytes(text ?? ""));
                var sb = new StringBuilder(64);
                foreach (var b in bytes) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public static Dictionary<string, object> Obj(object o, string key)
        {
            var d = o as Dictionary<string, object>;
            object v;
            return d != null && d.TryGetValue(key, out v) ? v as Dictionary<string, object> : null;
        }

        public static object[] Arr(object o, string key)
        {
            var d = o as Dictionary<string, object>;
            object v;
            if (d == null || !d.TryGetValue(key, out v) || v == null) return new object[0];
            var a = v as object[];
            if (a != null) return a;
            var list = v as ArrayList;
            return list != null ? list.ToArray() : new object[0];
        }

        public static string Str(object o, string key)
        {
            var d = o as Dictionary<string, object>;
            object v;
            if (d == null || !d.TryGetValue(key, out v) || v == null) return "";
            // Objects and arrays: no type names
            if (v is ICollection) return "";
            return v as string ?? Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        public static double Num(object o, string key, double fallback)
        {
            var d = o as Dictionary<string, object>;
            object v;
            if (d == null || !d.TryGetValue(key, out v) || v == null) return fallback;
            try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); }
            catch (Exception) { return fallback; }
        }

        public static DateTime Time(object o, string key)
        {
            DateTime t;
            string s = Str(o, key);
            if (s.Length > 0 && DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out t))
                return DateTime.SpecifyKind(t, DateTimeKind.Utc);
            return DateTime.MinValue;
        }
    }

    class WebResult
    {
        public int Status;
        public string Body = "";
        public bool Ok { get { return Status >= 200 && Status < 300; } }
    }

    static class Web
    {
        static Web() { Tls(); }

        // TLS 1.2+; own HttpWebRequest calls this
        public static void Tls()
        {
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)(3072 | 12288); }
            catch (Exception) { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; }
        }

        // Status 0: no response at all
        public static WebResult Send(string method, string url, Dictionary<string, string> headers, string body, int timeoutMs)
        {
            var result = new WebResult();
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = method;
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            // Loopback: no proxy auto-detect delay
            if (req.RequestUri.IsLoopback) req.Proxy = null;
            req.UserAgent = "Tepi/" + Island.AppVersion + " (+https://github.com/odlaver/tepi)";
            if (headers != null)
                foreach (var h in headers)
                {
                    if (h.Key == "Content-Type") req.ContentType = h.Value;
                    else req.Headers[h.Key] = h.Value;
                }
            try
            {
                if (body != null)
                {
                    var bytes = Encoding.UTF8.GetBytes(body);
                    if (req.ContentType == null) req.ContentType = "application/json";
                    req.ContentLength = bytes.Length;
                    using (var s = req.GetRequestStream()) s.Write(bytes, 0, bytes.Length);
                }
                using (var resp = (HttpWebResponse)req.GetResponse())
                {
                    result.Status = (int)resp.StatusCode;
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) result.Body = sr.ReadToEnd();
                }
            }
            catch (WebException ex)
            {
                var http = ex.Response as HttpWebResponse;
                if (http == null) { result.Status = 0; result.Body = ex.Message; return result; }
                result.Status = (int)http.StatusCode;
                try { using (var sr = new StreamReader(http.GetResponseStream(), Encoding.UTF8)) result.Body = sr.ReadToEnd(); }
                catch (Exception) { }
            }
            // Dropped mid-body and the like: treat as no response
            catch (Exception ex) { result.Status = 0; result.Body = ex.Message; }
            return result;
        }
    }

    // Temp file then swap: no half-written files
    static class AtomicFile
    {
        public static void Write(string path, byte[] data)
        {
            string tmp = path + ".tmp";
            File.WriteAllBytes(tmp, data);
            if (!File.Exists(path)) { File.Move(tmp, path); return; }
            for (int i = 0; ; i++)
            {
                try { File.Replace(tmp, path, null); return; }
                catch (IOException)
                {
                    if (i >= 2) break;
                    System.Threading.Thread.Sleep(15);
                }
            }
            // Replace refused (odd file system): plain overwrite
            File.Copy(tmp, path, true);
            File.Delete(tmp);
        }
    }

    // DPAPI, bound to the current Windows user
    static class Vault
    {
        public static void Save(string path, string secret)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var data = ProtectedData.Protect(Encoding.UTF8.GetBytes(secret), null, DataProtectionScope.CurrentUser);
            AtomicFile.Write(path, data);
        }

        public static string Load(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser));
            }
            catch (Exception ex) { Log.Write("vault: " + ex.Message); return null; }
        }

        public static void Delete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
                // A crashed swap leaves its copy
                if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            }
            catch (Exception ex) { Log.Write("vault delete: " + ex.Message); }
        }
    }

    // TEPI_FPS frame cost; Beban page parts
    static class Prof
    {
        public static readonly bool On = Environment.GetEnvironmentVariable("TEPI_FPS") == "1";
        static readonly Dictionary<string, double> sums = new Dictionary<string, double>();
        static readonly System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();

        // On for TEPI_FPS or the Beban page
        static volatile bool timing = On;
        static int readers;
        public const int PartIsland = 0, PartDock = 1, PartBar = 2, PartLyric = 3, PartCount = 4;
        static readonly long[] parts = new long[PartCount];

        public static double T() { return timing ? watch.Elapsed.TotalMilliseconds : 0; }

        // UI thread: exclusive microseconds per part
        static int part = -1;
        static double partAt;

        // Wake counts for the pilot, TEPI_HITUNG=1
        public static readonly bool Counting = Environment.GetEnvironmentVariable("TEPI_HITUNG") == "1";
        public static readonly Dictionary<string, int> Counts = new Dictionary<string, int>();
        public static readonly long[] Enters = new long[PartCount], Nested = new long[PartCount];

        public static void Count(string key)
        {
            if (!Counting) return;
            lock (Counts)
            {
                int n;
                Counts.TryGetValue(key, out n);
                Counts[key] = n + 1;
            }
        }

        // Same, keyed by the first caller outside skip
        public static void Cause(string key, string skip)
        {
            if (!Counting) return;
            var st = new System.Diagnostics.StackTrace(1, false);
            for (int i = 0; i < st.FrameCount; i++)
            {
                var m = st.GetFrame(i).GetMethod();
                if (m == null || m.Name == skip || m.Name == "Cause") continue;
                Count(key + " <- " + (m.DeclaringType != null ? m.DeclaringType.Name + "." : "") + m.Name);
                return;
            }
        }

        public static int Enter(int p)
        {
            if (!timing) return -2;
            if (Counting) { Enters[p]++; if (part == p) Nested[p]++; }
            double now = watch.Elapsed.TotalMilliseconds;
            if (part >= 0) parts[part] += (long)((now - partAt) * 1000);
            int prev = part;
            part = p;
            partAt = now;
            return prev;
        }

        public static void Leave(int prev)
        {
            if (prev == -2) return;
            double now = watch.Elapsed.TotalMilliseconds;
            if (part >= 0) parts[part] += (long)((now - partAt) * 1000);
            part = prev;
            partAt = now;
        }

        public static long PartUs(int p) { return parts[p]; }

        // Top level: drop a part left open
        public static void Settle() { part = -1; }

        public static void Watch(bool on)
        {
            lock (parts)
            {
                readers = Math.Max(0, readers + (on ? 1 : -1));
                timing = On || readers > 0;
            }
        }

        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern int GetCurrentThreadId();

        // OS thread id to name
        public static readonly System.Collections.Concurrent.ConcurrentDictionary<int, string> Threads = new System.Collections.Concurrent.ConcurrentDictionary<int, string>();

        // Named once at start, dropped at exit
        public static System.Threading.ThreadStart Wrap(System.Threading.ThreadStart run)
        {
            return delegate
            {
                int id = GetCurrentThreadId();
                Threads[id] = System.Threading.Thread.CurrentThread.Name ?? "?";
                try { run(); }
                finally { string gone; Threads.TryRemove(id, out gone); }
            };
        }

        static readonly Dictionary<string, double> frame = new Dictionary<string, double>();

        public static void Add(string key, double since)
        {
            if (!On) return;
            double took = watch.Elapsed.TotalMilliseconds - since, v;
            sums.TryGetValue(key, out v);
            sums[key] = v + took;
            frame.TryGetValue(key, out v);
            frame[key] = v + took;
        }

        // One frame's breakdown, if slow
        public static string EndFrame(double ms)
        {
            string slow = null;
            if (On && ms > 12)
            {
                var sb = new StringBuilder();
                foreach (var kv in frame) sb.Append(kv.Key).Append('=').Append(kv.Value.ToString("0.0")).Append(' ');
                slow = sb.ToString();
            }
            frame.Clear();
            return slow;
        }

        public static string Dump(int frames)
        {
            var sb = new StringBuilder();
            foreach (var kv in sums) sb.Append(kv.Key).Append('=').Append((kv.Value / Math.Max(1, frames)).ToString("0.00")).Append(' ');
            sums.Clear();
            return sb.ToString();
        }
    }

    static class Fmt
    {
        static readonly CultureInfo idCulture = new CultureInfo("id-ID"), enCulture = new CultureInfo("en-US");
        // Dates follow the UI language
        public static CultureInfo Id { get { return Lang.English ? enCulture : idCulture; } }

        public static string Bytes(long n)
        {
            if (n < 1024) return n + " B";
            if (n < 1024 * 1024) return (n / 1024.0).ToString("0", Id) + " KB";
            if (n < 1024L * 1024 * 1024) return (n / 1048576.0).ToString(n < 100L * 1048576 ? "0.0" : "0", Id) + " MB";
            return (n / 1073741824.0).ToString("0.00", Id) + " GB";
        }

        // clock.24: 24-hour, or 12-hour with am/pm
        public static bool H24 = true;

        public static string Hm(DateTime local)
        {
            if (H24) return local.ToString("HH.mm", CultureInfo.InvariantCulture);
            return local.ToString("h.mm", CultureInfo.InvariantCulture) + (local.Hour < 12 ? " am" : " pm");
        }

        // Big clocks drop am/pm, like a phone
        public static string Clock(DateTime local) { return local.ToString(H24 ? "HH.mm" : "h.mm", CultureInfo.InvariantCulture); }

        public static string Ago(DateTime utc)
        {
            var d = DateTime.UtcNow - utc;
            if (d.TotalSeconds < 45) return Lang.T("baru saja");
            if (d.TotalMinutes < 60) return (int)d.TotalMinutes + Lang.T(" mnt lalu");
            if (d.TotalHours < 24) return (int)d.TotalHours + Lang.T(" jam lalu");
            return (int)d.TotalDays + Lang.T(" hari lalu");
        }

        // Age without "ago": 5 min, 3 h
        public static string AgoShort(DateTime utc)
        {
            var d = DateTime.UtcNow - utc;
            if (d.TotalSeconds < 45) return Lang.T("baru saja");
            if (d.TotalMinutes < 60) return (int)d.TotalMinutes + Lang.T(" mnt");
            if (d.TotalHours < 24) return (int)d.TotalHours + Lang.T(" jam");
            return (int)d.TotalDays + Lang.T(" hari");
        }

        public static string Clock(double ms)
        {
            int s = (int)Math.Max(0, ms / 1000);
            return (s / 60) + ":" + (s % 60).ToString("00");
        }

        // Compact countdown: 2j 14m, 48m, 3h
        public static string Left(TimeSpan t)
        {
            if (t.TotalMinutes < 1) return "<1m";
            if (t.TotalHours < 1) return (int)t.TotalMinutes + "m";
            if (t.TotalHours < 24) return (int)t.TotalHours + (Lang.English ? "h " : "j ") + t.Minutes + "m";
            return (int)t.TotalDays + (Lang.English ? "d" : "h");
        }

        // Bidi, zero-width, control: shown, never obeyed
        public static string Visible(string s)
        {
            if (string.IsNullOrEmpty(s)) return s ?? "";
            StringBuilder sb = null;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                bool hidden = Hidden(c);
                if (!hidden && c != '\r') { if (sb != null) sb.Append(c); continue; }
                if (sb == null) sb = new StringBuilder(s, 0, i, s.Length + 16);
                if (hidden) sb.Append("<U+").Append(((int)c).ToString("X4")).Append('>');
            }
            return sb == null ? s : sb.ToString();
        }

        // Same set, dropped silently
        public static string StripHidden(string s)
        {
            if (string.IsNullOrEmpty(s)) return s ?? "";
            var sb = new StringBuilder(s.Length);
            foreach (char c in s) if (!Hidden(c)) sb.Append(c);
            return sb.ToString();
        }

        static bool Hidden(char c)
        {
            return (c < 0x20 && c != '\n' && c != '\t' && c != '\r') || (c >= 0x7F && c <= 0x9F) || c == 0x00AD || c == 0x061C || c == 0x180E ||
                   (c >= 0x200B && c <= 0x200F) || (c >= 0x202A && c <= 0x202E) || (c >= 0x2060 && c <= 0x2069) || c == 0xFEFF;
        }

        // Whitespace runs to single spaces, capped
        public static string OneLine(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var flat = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                bool gap = c == ' ' || c == '\r' || c == '\n' || c == '\t';
                if (!gap) flat.Append(c);
                else if (flat.Length == 0 || flat[flat.Length - 1] != ' ') flat.Append(' ');
            }
            string one = flat.ToString().Trim();
            return one.Length <= max ? one : one.Substring(0, max);
        }
    }
}
