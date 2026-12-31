using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Tepi
{
    // One remembered agent session in sessions.json. Never prompts, tokens, or pending asks.
    class SessionRecord
    {
        public string Agent = "claude", Id = "", Cwd = "", Project = "", Profile = "", Transcript = "", Activity = "";
        public DateTime LastUtc, StartedUtc;
        // Phone handle (sessions[].id), kept so an open phone page still points at it
        public int Handle;
    }

    // Session list across restarts, plus read-only discovery of Claude Code sessions that started first.
    // Same file format as agent-bridge (Windows and Go): {"v":1,"sessions":[...],"ended":[{"id","at"}]}.
    static class SessionStore
    {
        public const string FileName = "sessions.json";
        // Restored and found sessions live this long after their last sign of life
        public const double KeepHours = 2;
        // Transcripts touched this recently count as running
        public const double DiscoverMinutes = 30;
        public const int TailBytes = 8 * 1024, TailMax = 64 * 1024, ActivityMax = 160, MaxSessions = 64;

        static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public static long Ms(DateTime utc) { return utc <= Epoch ? 0 : (long)(utc - Epoch).TotalMilliseconds; }

        static DateTime FromMs(double ms) { return ms <= 0 || ms > 1e14 ? DateTime.MinValue : Epoch.AddMilliseconds(ms); }

        // Same input, same text: compared to skip writes
        public static string Encode(IEnumerable<SessionRecord> list, IDictionary<string, DateTime> ended)
        {
            var ss = new List<object>();
            foreach (var r in list)
            {
                if (ss.Count >= MaxSessions) break;
                ss.Add(new Dictionary<string, object> {
                    { "agent", r.Agent ?? "" }, { "id", r.Id ?? "" }, { "cwd", r.Cwd ?? "" }, { "project", r.Project ?? "" }, { "profile", r.Profile ?? "" },
                    { "transcript", r.Transcript ?? "" }, { "activity", Fmt.OneLine(r.Activity ?? "", ActivityMax) },
                    { "last", Ms(r.LastUtc) }, { "started", Ms(r.StartedUtc) }, { "handle", r.Handle } });
            }
            var es = new List<object>();
            if (ended != null)
            {
                var keys = new List<string>(ended.Keys);
                keys.Sort(StringComparer.Ordinal);
                foreach (var k in keys) es.Add(new Dictionary<string, object> { { "id", k }, { "at", Ms(ended[k]) } });
            }
            return Json.Encode(new Dictionary<string, object> { { "v", 1 }, { "sessions", ss }, { "ended", es } });
        }

        public static bool Save(string path, string json)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                AtomicFile.Write(path, new UTF8Encoding(false).GetBytes(json));
                return true;
            }
            catch (Exception ex) { Log.Write("sessions save: " + ex.Message); return false; }
        }

        // Entries older than KeepHours are dropped; ended ids fill `ended` (kept as long)
        public static List<SessionRecord> Load(string path, DateTime now, IDictionary<string, DateTime> ended)
        {
            var list = new List<SessionRecord>();
            object root;
            try { root = File.Exists(path) ? Json.Parse(File.ReadAllText(path, Encoding.UTF8)) : null; }
            catch (Exception ex) { Log.Write("sessions load: " + ex.Message); return list; }
            var cut = now.AddHours(-KeepHours);
            var seen = new HashSet<string>();
            foreach (var x in Json.Arr(root, "ended"))
            {
                string id = Json.Str(x, "id");
                var at = FromMs(Json.Num(x, "at", 0));
                if (ended != null && ValidId(id) && at > cut) ended[id] = at;
            }
            foreach (var x in Json.Arr(root, "sessions"))
            {
                var r = new SessionRecord
                {
                    Agent = Json.Str(x, "agent"), Id = Json.Str(x, "id"), Cwd = Json.Str(x, "cwd"), Project = Json.Str(x, "project"), Profile = Json.Str(x, "profile"),
                    Transcript = Json.Str(x, "transcript"), Activity = Fmt.OneLine(Json.Str(x, "activity"), ActivityMax),
                    LastUtc = FromMs(Json.Num(x, "last", 0)), StartedUtc = FromMs(Json.Num(x, "started", 0)), Handle = (int)Json.Num(x, "handle", 0)
                };
                if (!ValidId(r.Id) || r.Agent.Length == 0 || r.Agent.Length > 32 || r.LastUtc <= cut || !seen.Add(r.Id)) continue;
                if (ended != null && ended.ContainsKey(r.Id)) continue;
                if (r.LastUtc > now) r.LastUtc = now;
                if (r.StartedUtc == DateTime.MinValue || r.StartedUtc > r.LastUtc) r.StartedUtc = r.LastUtc;
                if (!LocalFile(r.Transcript)) r.Transcript = "";
                if (r.Project.Length == 0) r.Project = ProjectOf(r.Cwd, "");
                if (r.Handle < 0) r.Handle = 0;
                list.Add(r);
                if (list.Count >= MaxSessions) break;
            }
            return list;
        }

        // Shell commands can carry secrets: only the tool name is stored for them
        public static string SafeActivity(string tool, string activity)
        {
            if (tool == "Bash" || tool == "PowerShell") return tool;
            return Fmt.OneLine(activity ?? "", ActivityMax);
        }

        public static bool ValidId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 128) return false;
            foreach (char c in id) if (!(char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.')) return false;
            return true;
        }

        // Plain local path only: never a share (no network lookups from a stored path)
        public static bool LocalFile(string path)
        {
            if (string.IsNullOrEmpty(path) || path.Length > 1024 || path.StartsWith(@"\\") || path.StartsWith("//")) return false;
            try { return Path.IsPathRooted(path) && path.EndsWith(".jsonl", StringComparison.OrdinalIgnoreCase); }
            catch (ArgumentException) { return false; }
        }

        public static string ProjectOf(string cwd, string folder)
        {
            string name = AgentPath.LastPart(cwd);
            if (name.Length > 0) return name;
            if ((cwd ?? "").Length > 0) return cwd;
            // Claude Code's folder name: path with separators as '-', not reversible; the tail reads best
            string f = (folder ?? "").Trim('-');
            int dash = f.LastIndexOf('-');
            return dash >= 0 && dash < f.Length - 1 ? f.Substring(dash + 1) : f;
        }

        // Claude Code sessions in <profile>/projects/*/<id>.jsonl written in the last DiscoverMinutes.
        // Read-only, the tail of each file only, nothing logged or sent.
        public static List<SessionRecord> Discover(IEnumerable<string> profiles, DateTime now, ICollection<string> skip)
        {
            var found = new List<SessionRecord>();
            var cut = now.AddMinutes(-DiscoverMinutes);
            foreach (var profile in profiles)
            {
                string projects = Path.Combine(profile, "projects");
                string[] dirs;
                try { if (!Directory.Exists(projects)) continue; dirs = Directory.GetDirectories(projects); }
                catch (Exception ex) { Log.Write("discover: " + ex.Message); continue; }
                foreach (var dir in dirs)
                {
                    string[] files;
                    try { files = Directory.GetFiles(dir, "*.jsonl", SearchOption.TopDirectoryOnly); }
                    catch (Exception) { continue; }
                    foreach (var file in files)
                    {
                        string id = Path.GetFileNameWithoutExtension(file);
                        // Old builds kept subagent sidechains beside the session
                        if (!ValidId(id) || id.StartsWith("agent-") || (skip != null && skip.Contains(id))) continue;
                        DateTime m;
                        try { m = File.GetLastWriteTimeUtc(file); }
                        catch (Exception) { continue; }
                        if (m < cut || m > now.AddMinutes(5)) continue;
                        var r = FromTranscript(file, Path.GetFileName(dir));
                        if (r == null) continue;
                        r.LastUtc = r.StartedUtc = m > now ? now : m;
                        found.Add(r);
                    }
                }
            }
            found.Sort((a, b) => b.LastUtc.CompareTo(a.LastUtc));
            if (found.Count > MaxSessions) found.RemoveRange(MaxSessions, found.Count - MaxSessions);
            return found;
        }

        // cwd from the newest whole line in the last few KB; null when the file is not a session
        public static SessionRecord FromTranscript(string file, string folder)
        {
            string cwd = null;
            bool any = false;
            foreach (int size in new[] { TailBytes, TailMax })
            {
                string tail;
                bool whole;
                if (!ReadTail(file, size, out tail, out whole)) return null;
                var lines = tail.Split('\n');
                // First piece is cut unless the whole file was read
                for (int i = lines.Length - 1; i >= (whole ? 0 : 1); i--)
                {
                    string l = lines[i].Trim();
                    if (l.Length < 2 || l[0] != '{') continue;
                    object o;
                    try { o = Json.Parse(l); }
                    catch (Exception) { continue; }
                    if (!(o is Dictionary<string, object>)) continue;
                    any = true;
                    string c = Json.Str(o, "cwd");
                    if (c.Length > 0 && c.Length < 1024) { cwd = c; break; }
                }
                if (cwd != null || whole) break;
            }
            if (!any) return null;
            return new SessionRecord { Agent = "claude", Id = Path.GetFileNameWithoutExtension(file), Cwd = cwd ?? "", Project = ProjectOf(cwd, folder), Profile = AgentPath.ProfileOf(file), Transcript = file };
        }

        static bool ReadTail(string file, int size, out string text, out bool whole)
        {
            text = "";
            whole = false;
            try
            {
                using (var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    long start = Math.Max(0, fs.Length - size);
                    whole = start == 0;
                    fs.Seek(start, SeekOrigin.Begin);
                    var buf = new byte[fs.Length - start];
                    int n = 0;
                    while (n < buf.Length)
                    {
                        int k = fs.Read(buf, n, buf.Length - n);
                        if (k <= 0) break;
                        n += k;
                    }
                    text = Encoding.UTF8.GetString(buf, 0, n);
                    return true;
                }
            }
            catch (Exception) { return false; }
        }

        public enum Life { Same, Newer, Gone }

        // Transcript written since lastUtc (moves it), or deleted; cheap: one stat
        public static Life Check(string transcript, ref DateTime lastUtc)
        {
            if (!LocalFile(transcript)) return Life.Same;
            try
            {
                if (!File.Exists(transcript))
                {
                    // Whole profile gone too (drive away): not a deletion we can trust
                    string dir = Path.GetDirectoryName(transcript);
                    return Directory.Exists(dir) ? Life.Gone : Life.Same;
                }
                var m = File.GetLastWriteTimeUtc(transcript);
                var now = DateTime.UtcNow;
                if (m > now) m = now;
                if (m > lastUtc.AddSeconds(1)) { lastUtc = m; return Life.Newer; }
            }
            catch (Exception) { }
            return Life.Same;
        }
    }

    // Path helpers shared by the store (the hub has its own copies)
    static class AgentPath
    {
        public static string LastPart(string path)
        {
            string p = (path ?? "").TrimEnd('\\', '/');
            return p.Substring(Math.Max(p.LastIndexOf('\\'), p.LastIndexOf('/')) + 1);
        }

        public static string ProfileOf(string transcriptPath)
        {
            string p = (transcriptPath ?? "").Replace('/', '\\').ToLowerInvariant();
            int i = p.IndexOf("\\.claude");
            if (i < 0) return "";
            int end = p.IndexOf('\\', i + 1);
            string dir = end > 0 ? p.Substring(i + 1, end - i - 1) : p.Substring(i + 1);
            if (dir == ".claude") return "";
            return dir.StartsWith(".claude-") ? dir.Substring(8) : dir;
        }
    }
}
