using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace Tepi
{
    // Counts only: no prompt or code kept
    class AgentHistory
    {
        public const int Days = 7;
        public static readonly string[] Agents = { "Claude", "Codex", "Copilot" };
        public readonly DateTime[] Day = new DateTime[Days];
        public readonly int[,] Sessions = new int[3, Days];
        public readonly double[] Minutes = new double[Days];
        public int FileCount, Scanned;
        public bool Capped;
        public long Ms;
        // Most edited file names, name only
        public readonly List<KeyValuePair<string, int>> TopFiles = new List<KeyValuePair<string, int>>();
        // Quota series: label, max % per day (NaN: none)
        public readonly List<KeyValuePair<string, float[]>> Quota = new List<KeyValuePair<string, float[]>>();

        public int Total(int day) { return Sessions[0, day] + Sessions[1, day] + Sessions[2, day]; }

        // Bounds: files, bytes, time
        const int MaxFiles = 300, IdleGapMin = 5;
        const long MaxBytes = 96L * 1024 * 1024, FileTail = 24L * 1024 * 1024;
        const int BudgetMs = 6000;

        DateTime since;
        long bytes;
        Stopwatch clock;
        readonly Dictionary<string, int> files = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<int, float[]> codexQuota = new Dictionary<int, float[]>();
        float[] copilotQuota;

        static readonly Regex ClaudeEdit = new Regex("\"name\":\"(?:Edit|Write|MultiEdit|NotebookEdit)\",\"input\":\\{\"(?:file_path|notebook_path)\":\"((?:[^\"\\\\]|\\\\.){1,400})\"", RegexOptions.Compiled);
        static readonly Regex PatchFile = new Regex("\\*\\*\\* (?:Update|Add) File: ((?:[^\"\\\\]|\\\\[^n]){1,400})", RegexOptions.Compiled);
        static readonly Regex CopilotEdit = new Regex("\"toolName\":\"(?:edit|create)\".{0,200}?\"path\":\"((?:[^\"\\\\]|\\\\.){1,400})\"", RegexOptions.Compiled);
        static readonly Regex Window = new Regex("\"(?:primary|secondary)\":\\{([^{}]{0,400})\\}", RegexOptions.Compiled);
        static readonly Regex Used = new Regex("\"used_percent\":([0-9.]+)", RegexOptions.Compiled);
        static readonly Regex WinMinutes = new Regex("\"window_minutes\":([0-9]+)", RegexOptions.Compiled);
        static readonly Regex Premium = new Regex("\"premium_interactions\":\\{[^{}]{0,800}?\"remainingPercentage\":([0-9.]+)", RegexOptions.Compiled);

        public static AgentHistory Read(string home)
        {
            var h = new AgentHistory();
            h.Scan(home);
            return h;
        }

        void Scan(string home)
        {
            clock = Stopwatch.StartNew();
            var today = DateTime.Now.Date;
            for (int i = 0; i < Days; i++) Day[i] = today.AddDays(i - Days + 1);
            since = Day[0].ToUniversalTime();
            try
            {
                foreach (var profile in Profiles(home))
                {
                    string projects = Path.Combine(profile, "projects");
                    if (!Directory.Exists(projects)) continue;
                    foreach (var proj in Directory.GetDirectories(projects))
                        foreach (var f in Recent(Directory.GetFiles(proj, "*.jsonl"))) ScanFile(f, 0);
                }
                string codex = Path.Combine(AgentDir(home, "codex"), "sessions");
                for (int d = 0; d < Days + 1; d++)
                {
                    var day = today.AddDays(-d);
                    string dir = Path.Combine(codex, day.ToString("yyyy", CultureInfo.InvariantCulture), day.ToString("MM", CultureInfo.InvariantCulture), day.ToString("dd", CultureInfo.InvariantCulture));
                    if (Directory.Exists(dir)) foreach (var f in Recent(Directory.GetFiles(dir, "rollout-*.jsonl"))) ScanFile(f, 1);
                }
                string copilot = Path.Combine(AgentDir(home, "copilot"), "session-state");
                if (Directory.Exists(copilot))
                    foreach (var d in Directory.GetDirectories(copilot))
                        foreach (var f in Recent(new[] { Path.Combine(d, "events.jsonl") })) ScanFile(f, 2);
            }
            catch (Exception ex) { Log.Write("agent history: " + ex.Message); }
            Finish();
            Ms = clock.ElapsedMilliseconds;
        }

        // Own home honours CODEX_HOME and COPILOT_HOME
        static string AgentDir(string home, string id)
        {
            if (home == Settings.Home) return Path.GetDirectoryName(AgentSetup.ConfigFile(id));
            return Path.Combine(home, AgentKinds.Find(id).Dir);
        }

        static IEnumerable<string> Profiles(string home)
        {
            if (!Directory.Exists(home)) yield break;
            foreach (var dir in Directory.GetDirectories(home, ".claude*"))
            {
                string name = Path.GetFileName(dir);
                if (name == ".claude" || name.StartsWith(".claude-")) yield return dir;
            }
        }

        IEnumerable<string> Recent(string[] paths)
        {
            foreach (var p in paths)
            {
                var fi = new FileInfo(p);
                if (fi.Exists && fi.LastWriteTimeUtc >= since) yield return p;
            }
        }

        bool Spent()
        {
            if (Scanned >= MaxFiles || bytes >= MaxBytes || clock.ElapsedMilliseconds > BudgetMs) { Capped = true; return true; }
            return false;
        }

        // One session log, line by line
        void ScanFile(string path, int agent)
        {
            if (Spent()) return;
            Scanned++;
            var seen = new bool[Days];
            DateTime last = DateTime.MinValue;
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    bool cut = fs.Length > FileTail;
                    if (cut) { fs.Seek(fs.Length - FileTail, SeekOrigin.Begin); Capped = true; }
                    using (var r = new StreamReader(fs, Encoding.UTF8))
                    {
                        if (cut) r.ReadLine();
                        string line;
                        while ((line = r.ReadLine()) != null)
                        {
                            bytes += line.Length + 1;
                            if (bytes >= MaxBytes) { Capped = true; break; }
                            DateTime ts;
                            if (!Stamp(line, out ts) || ts < since) continue;
                            int day = (int)(ts.ToLocalTime().Date - Day[0]).TotalDays;
                            if (day < 0 || day >= Days) continue;
                            if (!seen[day]) { seen[day] = true; Sessions[agent, day]++; }
                            double gap = last == DateTime.MinValue ? 0 : (ts - last).TotalMinutes;
                            if (gap > 0 && gap <= IdleGapMin) Minutes[day] += gap;
                            if (ts > last) last = ts;
                            Line(line, agent, day);
                        }
                    }
                }
            }
            catch (Exception ex) { Log.Write("agent history file: " + ex.Message); }
        }

        void Line(string line, int agent, int day)
        {
            if (agent == 0)
            {
                if (line.IndexOf("\"tool_use\"", StringComparison.Ordinal) >= 0)
                    foreach (Match m in ClaudeEdit.Matches(line)) Touch(m.Groups[1].Value);
                return;
            }
            if (line.IndexOf("apply_patch", StringComparison.Ordinal) >= 0)
                foreach (Match m in PatchFile.Matches(line)) Touch(m.Groups[1].Value);
            if (agent == 1)
            {
                if (line.IndexOf("\"rate_limits\":{", StringComparison.Ordinal) < 0) return;
                foreach (Match w in Window.Matches(line))
                {
                    var u = Used.Match(w.Groups[1].Value);
                    var mins = WinMinutes.Match(w.Groups[1].Value);
                    float pct;
                    int wm;
                    if (!u.Success || !mins.Success || !float.TryParse(u.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out pct) || !int.TryParse(mins.Groups[1].Value, out wm)) continue;
                    float[] s;
                    if (!codexQuota.TryGetValue(wm, out s)) { if (codexQuota.Count >= 3) continue; codexQuota[wm] = s = Blank(); }
                    s[day] = float.IsNaN(s[day]) ? pct : Math.Max(s[day], pct);
                }
                return;
            }
            if (line.IndexOf("\"toolName\":\"", StringComparison.Ordinal) >= 0 && line.IndexOf("tool.execution_start", StringComparison.Ordinal) >= 0)
                foreach (Match m in CopilotEdit.Matches(line)) Touch(m.Groups[1].Value);
            if (line.IndexOf("\"premium_interactions\":{", StringComparison.Ordinal) >= 0)
            {
                var m = Premium.Match(line);
                float left;
                if (m.Success && float.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out left))
                {
                    if (copilotQuota == null) copilotQuota = Blank();
                    float used = Math.Max(0, Math.Min(100, 100 - left));
                    copilotQuota[day] = float.IsNaN(copilotQuota[day]) ? used : Math.Max(copilotQuota[day], used);
                }
            }
        }

        static float[] Blank()
        {
            var a = new float[Days];
            for (int i = 0; i < Days; i++) a[i] = float.NaN;
            return a;
        }

        // Full path only to count; name kept
        void Touch(string escaped)
        {
            string p = escaped.Replace("\\\\", "\\").Replace("\\/", "/").Trim();
            if (p.Length == 0 || files.Count >= 5000) return;
            int n;
            files.TryGetValue(p, out n);
            files[p] = n + 1;
        }

        // ISO stamp after "timestamp":"
        static bool Stamp(string line, out DateTime ts)
        {
            ts = DateTime.MinValue;
            int at = line.LastIndexOf("\"timestamp\":\"", StringComparison.Ordinal);
            if (at < 0) return false;
            at += 13;
            int end = line.IndexOf('"', at);
            if (end < 0 || end - at > 40) return false;
            return DateTime.TryParse(line.Substring(at, end - at), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out ts);
        }

        void Finish()
        {
            FileCount = files.Count;
            var names = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in files)
            {
                string name = AgentHub.LastPart(kv.Key);
                int n;
                names.TryGetValue(name, out n);
                names[name] = n + kv.Value;
            }
            files.Clear();
            var list = new List<KeyValuePair<string, int>>(names);
            list.Sort((a, b) => b.Value != a.Value ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key));
            for (int i = 0; i < list.Count && i < 5; i++) TopFiles.Add(list[i]);
            var windows = new List<int>(codexQuota.Keys);
            windows.Sort();
            foreach (var wm in windows) Quota.Add(new KeyValuePair<string, float[]>("Codex " + WindowName(wm), codexQuota[wm]));
            if (copilotQuota != null) Quota.Add(new KeyValuePair<string, float[]>(Lang.T("Copilot bulanan"), copilotQuota));
        }

        static string WindowName(int minutes)
        {
            if (minutes > 0 && minutes % 1440 == 0) return Lang.F("{0} hari", minutes / 1440);
            if (minutes > 0 && minutes % 60 == 0) return Lang.F("{0} jam", minutes / 60);
            return minutes + Lang.T(" mnt");
        }
    }

    // Settings › Agen: 7 days of agent work
    class AgentHistoryRow : KitRow
    {
        AgentHistory data;
        volatile bool gone;
        bool started;

        // ready: kept by the open Settings window only
        public AgentHistoryRow(string home, AgentHistory ready, Action<AgentHistory> done)
        {
            AccessibleName = Lang.T("Riwayat agent");
            if (ready != null) { data = ready; AccessibleDescription = Summary(); return; }
            // Read off the UI thread, once per view
            var t = new Thread(delegate ()
            {
                AgentHistory h = null;
                try { h = AgentHistory.Read(home); }
                catch (Exception ex) { Log.Write("agent history: " + ex.Message); }
                if (gone || h == null) return;
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        data = h;
                        AccessibleDescription = Summary();
                        Invalidate();
                        if (done != null) done(h);
                    }));
                }
                catch (InvalidOperationException) { }
            }) { IsBackground = true, Name = "agent history", Priority = ThreadPriority.BelowNormal };
            HandleCreated += delegate { if (started) return; started = true; t.Start(); };
        }

        public AgentHistory Data { get { return data; } set { data = value; Invalidate(); } }

        protected override void Dispose(bool disposing) { gone = true; base.Dispose(disposing); }

        string Summary()
        {
            if (data == null) return "";
            int total = 0;
            double min = 0;
            for (int i = 0; i < AgentHistory.Days; i++) { total += data.Total(i); min += data.Minutes[i]; }
            return Lang.F("{0} sesi", total) + " · " + Hours(min) + " · " + Lang.F("{0} berkas diubah", data.FileCount);
        }

        static string Hours(double min)
        {
            int m = (int)Math.Round(min);
            return m < 60 ? m + Lang.T(" mnt") : (m / 60) + Lang.T(" j ") + (m % 60) + Lang.T(" mnt");
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var w = FindForm() as KitWindow;
            Draw(e.Graphics, Width, Height, w != null ? w.Ui : 1f);
        }

        public void Draw(Graphics g, int width, int height, float s)
        {
            KitInk.Smooth(g);
            using (var title = new Font(Ink.MenuFamily, 13.5f * s, GraphicsUnit.Pixel))
            using (var small = new Font(Ink.MenuFamily, 11.5f * s, GraphicsUnit.Pixel))
            {
                float x0 = 16 * s, x1 = width - 16 * s;
                KitInk.Draw(g, Lang.T("7 hari terakhir"), title, KitInk.Text, new RectangleF(x0, 8 * s, x1 - x0, 22 * s), ContentAlignment.MiddleLeft);
                if (data == null)
                {
                    KitInk.Draw(g, Lang.T("Membaca log sesi…"), small, KitInk.Sub, new RectangleF(x0, 32 * s, x1 - x0, 20 * s), ContentAlignment.MiddleLeft);
                    return;
                }
                KitInk.Draw(g, Summary(), small, KitInk.Sub, new RectangleF(x0, 30 * s, x1 - x0, 20 * s), ContentAlignment.MiddleLeft);
                float top = 60 * s, barsH = 78 * s;
                int all = 0;
                for (int i = 0; i < AgentHistory.Days; i++) all += data.Total(i);
                if (all == 0)
                    KitInk.Draw(g, Lang.T("Tidak ada sesi agent di log 7 hari terakhir"), small, KitInk.Faint, new RectangleF(x0, top + barsH / 2 - 10 * s, x1 - x0, 20 * s), ContentAlignment.MiddleCenter);
                Bars(g, small, x0, x1, top, barsH, s);
                float qTop = top + barsH + 62 * s;
                Quota(g, small, x0, x1, qTop, 56 * s, s);
                string names = "";
                foreach (var kv in data.TopFiles) names += (names.Length > 0 ? ", " : "") + kv.Key + " " + kv.Value + "×";
                string foot = names.Length > 0 ? Lang.T("Paling sering diubah: ") + names : Lang.T("Belum ada berkas yang diubah");
                if (data.Capped) foot += Lang.T(" · sebagian log dilewati");
                KitInk.Draw(g, foot, small, KitInk.Sub, new RectangleF(x0, height - 28 * s, x1 - x0, 20 * s), ContentAlignment.MiddleLeft);
            }
        }

        // Sessions per day, stacked by agent
        void Bars(Graphics g, Font f, float x0, float x1, float top, float h, float s)
        {
            int peak = 1;
            for (int i = 0; i < AgentHistory.Days; i++) peak = Math.Max(peak, data.Total(i));
            float col = (x1 - x0) / AgentHistory.Days, bw = Math.Min(28 * s, col * 0.5f), baseY = top + h;
            float[] tone = { 1f, 0.55f, 0.3f };
            using (var line = new Pen(KitInk.Line, 1f)) g.DrawLine(line, x0, baseY + 0.5f, x1, baseY + 0.5f);
            for (int i = 0; i < AgentHistory.Days; i++)
            {
                float cx = x0 + col * (i + 0.5f), y = baseY;
                int total = data.Total(i);
                for (int a = 0; a < 3; a++)
                {
                    int n = data.Sessions[a, i];
                    if (n == 0) continue;
                    float bh = Math.Max(3 * s, h * n / peak);
                    var r = new RectangleF(cx - bw / 2, y - bh, bw, bh);
                    using (var path = Ink.Round(r, Math.Min(5 * s, bh / 2)))
                    using (var b = new SolidBrush(Ink.Mix(KitInk.Group, KitInk.Text, tone[a]))) g.FillPath(b, path);
                    y -= bh + 1.5f * s;
                }
                if (total > 0) KitInk.Draw(g, total.ToString(), f, KitInk.Sub, new RectangleF(cx - col / 2, y - 18 * s, col, 16 * s), ContentAlignment.MiddleCenter);
                bool today = i == AgentHistory.Days - 1;
                KitInk.Draw(g, data.Day[i].ToString("ddd", Fmt.Id), f, today ? KitInk.Text : KitInk.Sub, new RectangleF(cx - col / 2, baseY + 4 * s, col, 16 * s), ContentAlignment.MiddleCenter);
                int mins = (int)Math.Round(data.Minutes[i]);
                string time = mins >= 1 ? (mins / 60) + ":" + (mins % 60).ToString("00") : "";
                if (time.Length > 0) KitInk.Draw(g, time, f, KitInk.Faint, new RectangleF(cx - col / 2, baseY + 19 * s, col, 15 * s), ContentAlignment.MiddleCenter);
            }
            // Legend: agents with any session
            float lx = x1;
            for (int a = 2; a >= 0; a--)
            {
                int n = 0;
                for (int i = 0; i < AgentHistory.Days; i++) n += data.Sessions[a, i];
                if (n == 0) continue;
                float tw = TextRenderer.MeasureText(AgentHistory.Agents[a], f).Width;
                KitInk.Draw(g, AgentHistory.Agents[a], f, KitInk.Sub, new RectangleF(lx - tw, 8 * s, tw, 22 * s), ContentAlignment.MiddleLeft);
                lx -= tw + 12 * s;
                using (var b = new SolidBrush(Ink.Mix(KitInk.Group, KitInk.Text, tone[a]))) g.FillEllipse(b, lx + 2 * s, 15 * s, 8 * s, 8 * s);
                lx -= 8 * s;
            }
        }

        // Quota per day, 0-100%
        void Quota(Graphics g, Font f, float x0, float x1, float top, float h, float s)
        {
            if (data.Quota.Count == 0)
            {
                KitInk.Draw(g, Lang.T("Kuota: belum ada di log Codex atau Copilot"), f, KitInk.Faint, new RectangleF(x0, top, x1 - x0, 18 * s), ContentAlignment.MiddleLeft);
                return;
            }
            float labelW = 112 * s, cx0 = x0 + labelW, col = (x1 - cx0) / AgentHistory.Days;
            float rowH = Math.Min(h / data.Quota.Count, 20 * s);
            for (int q = 0; q < data.Quota.Count && q < 3; q++)
            {
                var kv = data.Quota[q];
                float cy = top + rowH * (q + 0.5f);
                KitInk.Draw(g, kv.Key, f, KitInk.Sub, new RectangleF(x0, cy - 9 * s, labelW - 8 * s, 18 * s), ContentAlignment.MiddleLeft);
                for (int i = 0; i < AgentHistory.Days; i++)
                {
                    float px = cx0 + col * (i + 0.5f), w = Math.Min(28 * s, col * 0.5f), th = 5 * s;
                    var track = new RectangleF(px - w / 2, cy - th / 2, w, th);
                    using (var path = Ink.Round(track, th / 2))
                    using (var b = new SolidBrush(KitInk.Line)) g.FillPath(b, path);
                    float v = kv.Value[i];
                    if (float.IsNaN(v)) continue;
                    var fill = new RectangleF(track.X, track.Y, Math.Max(th, w * Math.Min(100, v) / 100f), th);
                    using (var path = Ink.Round(fill, th / 2))
                    using (var b = new SolidBrush(v >= 80 ? KitInk.Text : Ink.Mix(KitInk.Group, KitInk.Text, 0.55f))) g.FillPath(b, path);
                }
            }
            KitInk.Draw(g, Lang.T("Puncak per hari"), f, KitInk.Faint, new RectangleF(x0, top - 20 * s, x1 - x0, 18 * s), ContentAlignment.MiddleLeft);
        }
    }
}
