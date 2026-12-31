using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace Tepi
{
    // Claude Code Stop hook held while the phone may reply
    class StopHold
    {
        static int nextId;
        public readonly int Id = Interlocked.Increment(ref nextId);
        public string SessionId = "";
        // stop_hook_active: Claude is already continuing because of a Stop hook
        public bool Active;
        public DateTime CreatedUtc = DateTime.UtcNow, UntilUtc;
        public readonly ManualResetEvent Answered = new ManualResetEvent(false);
        // Text Claude continues with; null = a normal stop
        public string Reply;
        int closed;

        public bool Closed { get { return closed != 0; } }

        // First answer wins across threads
        public bool Answer(string reply)
        {
            if (Interlocked.CompareExchange(ref closed, 1, 0) != 0) return false;
            Reply = reply;
            Answered.Set();
            return true;
        }
    }

    // Agent finished: phone card, optional reply through the Stop hook
    static class AgentReply
    {
        // Turns shorter than this stay quiet on the phone
        public const int ShortTurn = 20;
        // Hold limit, seconds; the Stop hook timeout covers WaitMax
        public const int WaitDefault = 600, WaitMin = 60, WaitMax = 600;
        // curl -m and the hook timeout, a little over WaitMax
        public const int CurlMax = WaitMax + 30, HookTimeout = WaitMax + 40;
        public const int ReplyMax = 4000;
        public const int SummaryMax = 300;

        public static int Wait(int setting) { return Math.Max(WaitMin, Math.Min(WaitMax, setting)); }

        // Hold only for a human: never for a short turn, never on a Stop-hook chain we did not start
        public static bool ShouldHold(bool on, bool online, bool active, bool chained, int seconds)
        {
            if (!on || !online) return false;
            if (active) return chained;
            return seconds >= ShortTurn || chained;
        }

        // Phone card: long turns, or a conversation from the phone
        public static bool ShouldNotify(int seconds, bool chained) { return chained || seconds >= ShortTurn; }

        // Stop hook stdout: block makes Claude continue with the text; "" = stop
        public static string Output(string reply)
        {
            if (string.IsNullOrEmpty(reply)) return "";
            return Json.Encode(new Dictionary<string, object> { { "decision", "block" }, { "reason", reply } });
        }

        // Keeps lines, no hidden characters, capped
        public static string Clean(string s)
        {
            var sb = new StringBuilder();
            foreach (char ch in Fmt.StripHidden((s ?? "").Replace("\r\n", "\n")))
                sb.Append(ch == '\n' ? '\n' : char.IsControl(ch) ? ' ' : ch);
            string t = sb.ToString().Trim();
            return t.Length > ReplyMax ? t.Substring(0, ReplyMax) : t;
        }
    }

    // "Allow similar for 10 minutes": same tool and pattern, one session, memory only
    static class Similar
    {
        public const int Minutes = 10;

        static readonly string[] Shell = { ";", "&", "|", "`", "$(", "${", ">", "<", "\n", "\r", "\t" };

        // Pattern for a request, null when none is safe
        public static string Pattern(string tool, Dictionary<string, object> input)
        {
            if (string.IsNullOrEmpty(tool) || AgentAsk.Rich(tool) || input == null) return null;
            switch (tool)
            {
                case "Bash":
                case "PowerShell":
                    string prefix = Prefix(Json.Str(input, "command"));
                    if (prefix == null) return null;
                    // Same options: background, sandbox, and the rest
                    var rest = new Dictionary<string, object>(input);
                    rest.Remove("command");
                    rest.Remove("description");
                    rest.Remove("timeout");
                    return tool + "\n" + prefix + "\n" + Json.Canonical(rest);
                case "Edit":
                case "Write":
                case "MultiEdit":
                case "NotebookEdit":
                case "Read":
                    string f = Json.Str(input, "file_path");
                    if (f.Length == 0) f = Json.Str(input, "notebook_path");
                    string dir = Folder(f);
                    return dir == null ? null : tool + "\n" + dir;
                case "WebFetch":
                    Uri u;
                    if (!Uri.TryCreate(Json.Str(input, "url"), UriKind.Absolute, out u) || (u.Scheme != Uri.UriSchemeHttps && u.Scheme != Uri.UriSchemeHttp)) return null;
                    return tool + "\n" + u.Scheme + "://" + u.Host.ToLowerInvariant();
            }
            return tool;
        }

        // First word, plus the second when it is not an option; null for chains, redirects, env
        public static string Prefix(string command)
        {
            string c = (command ?? "").Trim();
            if (c.Length == 0 || c.Length > 2000) return null;
            foreach (var s in Shell) if (c.Contains(s)) return null;
            if (Fmt.StripHidden(c) != c) return null;
            var words = c.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words[0].Contains("=") || words[0].Contains("\"") || words[0].Contains("'")) return null;
            if (words.Length == 1 || words[1].StartsWith("-")) return words[0];
            return words[0] + " " + words[1];
        }

        // Exact parent folder, case-insensitive on Windows paths
        static string Folder(string path)
        {
            string p = (path ?? "").Trim();
            if (p.Length == 0 || p.Contains("..")) return null;
            int cut = Math.Max(p.LastIndexOf('\\'), p.LastIndexOf('/'));
            if (cut <= 0) return null;
            string dir = p.Substring(0, cut);
            return dir.Contains(":") || dir.Contains("\\") ? dir.ToLowerInvariant() : dir;
        }

        public static bool Matches(string pattern, string tool, Dictionary<string, object> input)
        {
            return pattern != null && pattern == Pattern(tool, input);
        }

        // Short text for the island and the phone
        public static string Label(string pattern)
        {
            if (string.IsNullOrEmpty(pattern)) return "";
            var parts = pattern.Split('\n');
            string tool = AgentHub.ToolLabel(parts[0]);
            if (parts.Length < 2) return tool;
            string what = parts[1];
            if (parts[0] == "Bash" || parts[0] == "PowerShell") return tool + ": " + Fmt.OneLine(what, 60) + " …";
            if (parts[0] == "WebFetch") return tool + ": " + Fmt.OneLine(what, 60);
            return tool + ": " + Fmt.OneLine(AgentHub.LastPart(what), 60) + "\\…";
        }

        // Live rules: drop the old ones, true when this one still runs
        public static bool Live(Dictionary<string, DateTime> rules, string pattern, DateTime now)
        {
            if (rules == null || pattern == null) return false;
            var old = new List<string>();
            foreach (var kv in rules) if (kv.Value <= now) old.Add(kv.Key);
            foreach (var k in old) rules.Remove(k);
            DateTime until;
            return rules.TryGetValue(pattern, out until) && until > now;
        }
    }
}
