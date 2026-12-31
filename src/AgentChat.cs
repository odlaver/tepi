using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Tepi
{
    // One line of a session's conversation, for the phone
    class ChatItem
    {
        // Byte offset of its transcript line, plus the block index: stable, rising
        public long Seq;
        // user, assistant, tool, phone
        public string Role = "", Text = "";
        public long At;
    }

    class ChatRead
    {
        public readonly List<ChatItem> Items = new List<ChatItem>();
        // Older items left out
        public bool More;
        // after was past the end: the transcript is new, start over
        public bool Reset;
    }

    // Phone protocol 5: a Claude Code transcript (jsonl) as chat items. Read-only, tail only,
    // never the whole file; thinking, tool results, subagents and system lines stay out.
    static class AgentChat
    {
        public const int TailBytes = 256 * 1024, MaxItems = 40, TextMax = 4000, CommandMax = 60;
        // Blocks per line read; seq = line offset + block index stays inside the line
        const int Blocks = 64;
        // Fewer items than this in the tail on a first read: one read of the last WideBytes instead
        const int WideBelow = 20, WideBytes = 1024 * 1024;
        // Claude Code writes a Stop hook's block reason as an isMeta user line with this lead
        public const string StopFeedback = "Stop hook feedback:";
        // User lines Claude Code makes itself: slash commands, their output, notices
        static readonly string[] Made = {
            "<command-name>", "<command-message>", "<command-args>", "<local-command-stdout>", "<local-command-stderr>", "<local-command-caveat>",
            "<task-notification>", "<system-reminder>", "<bash-input>", "<bash-stdout>", "<bash-stderr>", "<user-prompt-submit-hook>",
            "[Request interrupted", "Caveat: The messages below were generated" };

        // Items with Seq > after, the last max of them; after < 0: the tail
        public static ChatRead Read(string path, long after, int max)
        {
            var r = new ChatRead();
            if (!SessionStore.LocalFile(path)) return r;
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    long len = fs.Length;
                    if (after >= len) { r.Reset = true; after = -1; }
                    long tail = Math.Max(0, len - TailBytes);
                    // Incremental: from the line holding after (its start is at most Blocks bytes back), the rest filtered by seq
                    bool fromAfter = after >= 0 && after - Blocks > tail;
                    var all = new List<ChatItem>();
                    Window(fs, len, fromAfter ? after - Blocks : tail, after, all);
                    // First look, few messages among many other lines: a wider tail once
                    if (!fromAfter && tail > 0 && all.Count < WideBelow)
                    {
                        tail = Math.Max(0, len - WideBytes);
                        all.Clear();
                        Window(fs, len, tail, after, all);
                    }
                    if (all.Count > max)
                    {
                        all.RemoveRange(0, all.Count - max);
                        r.More = true;
                    }
                    if (!fromAfter && tail > 0) r.More = true;
                    r.Items.AddRange(all);
                }
            }
            catch (Exception ex) { Log.Write("agent chat: " + ex.Message); }
            return r;
        }

        static void Window(FileStream fs, long len, long start, long after, List<ChatItem> into)
        {
            int n = (int)(len - start);
            if (n <= 0) return;
            var buf = new byte[n];
            fs.Seek(start, SeekOrigin.Begin);
            int got = 0;
            while (got < n)
            {
                int k = fs.Read(buf, got, n - got);
                if (k <= 0) break;
                got += k;
            }
            Lines(buf, got, start, start > 0, after, into);
        }

        // Whole lines only: the first one when cut, and an unfinished last one, wait
        static void Lines(byte[] buf, int n, long start, bool cut, long after, List<ChatItem> into)
        {
            int i = 0;
            if (cut)
            {
                while (i < n && buf[i] != (byte)'\n') i++;
                i++;
            }
            while (i < n)
            {
                int end = Array.IndexOf(buf, (byte)'\n', i, n - i);
                if (end < 0) break;
                int len = end - i;
                if (len > 1 && buf[end - 1] == (byte)'\r') len--;
                if (len > 0)
                {
                    long seq = start + i;
                    string line = Encoding.UTF8.GetString(buf, i, len);
                    // Cheap check before parsing
                    if (line.IndexOf("\"user\"", StringComparison.Ordinal) >= 0 || line.IndexOf("\"assistant\"", StringComparison.Ordinal) >= 0)
                    {
                        Dictionary<string, object> o = null;
                        try { o = Json.Parse(line) as Dictionary<string, object>; }
                        catch (Exception) { }
                        if (o != null)
                        {
                            var found = new List<ChatItem>();
                            Map(o, seq, found);
                            foreach (var it in found) if (it.Seq > after) into.Add(it);
                        }
                    }
                }
                i = end + 1;
            }
        }

        static bool Flag(Dictionary<string, object> o, string key)
        {
            object v;
            return o.TryGetValue(key, out v) && v is bool && (bool)v;
        }

        static long Ms(DateTime utc)
        {
            if (utc == DateTime.MinValue) return 0;
            return (long)(utc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
        }

        // One transcript line to zero or more items
        public static void Map(Dictionary<string, object> o, long seq, List<ChatItem> into)
        {
            string type = Json.Str(o, "type");
            if (type != "user" && type != "assistant") return;
            if (Flag(o, "isSidechain") || Flag(o, "isCompactSummary") || Flag(o, "isVisibleInTranscriptOnly")) return;
            var msg = Json.Obj(o, "message");
            if (msg == null) return;
            long at = Ms(Json.Time(o, "timestamp"));
            object content;
            msg.TryGetValue("content", out content);
            if (type == "user")
            {
                string text = content as string;
                if (text == null)
                {
                    var sb = new StringBuilder();
                    foreach (var b in Json.Arr(msg, "content"))
                    {
                        string bt = Json.Str(b, "type");
                        // Tool output: never sent
                        if (bt == "tool_result") return;
                        if (bt == "text")
                        {
                            if (sb.Length > 0) sb.Append('\n');
                            sb.Append(Json.Str(b, "text"));
                        }
                    }
                    text = sb.ToString();
                }
                text = (text ?? "").Trim();
                if (text.StartsWith(StopFeedback, StringComparison.Ordinal))
                {
                    string said = Cap(text.Substring(StopFeedback.Length));
                    if (said.Length > 0) into.Add(new ChatItem { Seq = seq, Role = "phone", Text = said, At = at });
                    return;
                }
                if (Flag(o, "isMeta")) return;
                // Newer Claude Code marks what a person typed; others are notices and hand-backs
                var origin = Json.Obj(o, "origin");
                if (origin != null && Json.Str(origin, "kind") != "human") return;
                foreach (var m in Made) if (text.StartsWith(m, StringComparison.Ordinal)) return;
                string t = Cap(text);
                if (t.Length > 0) into.Add(new ChatItem { Seq = seq, Role = "user", Text = t, At = at });
                return;
            }
            var blocks = Json.Arr(msg, "content");
            if (blocks.Length == 0 && content is string)
            {
                string t = Cap((string)content);
                if (t.Length > 0) into.Add(new ChatItem { Seq = seq, Role = "assistant", Text = t, At = at });
                return;
            }
            for (int k = 0; k < blocks.Length && k < Blocks; k++)
            {
                var b = blocks[k];
                string bt = Json.Str(b, "type");
                if (bt == "text")
                {
                    string t = Cap(Json.Str(b, "text"));
                    if (t.Length > 0 && t != "(no content)") into.Add(new ChatItem { Seq = seq + k, Role = "assistant", Text = t, At = at });
                }
                else if (bt == "tool_use")
                {
                    string t = ToolLine(Json.Str(b, "name"), Json.Obj(b, "input"));
                    if (t.Length > 0) into.Add(new ChatItem { Seq = seq + k, Role = "tool", Text = t, At = at });
                }
                // thinking, redacted_thinking, images: never
            }
        }

        // "Bash · git status": a short line, never a whole long command
        public static string ToolLine(string name, Dictionary<string, object> input)
        {
            name = Fmt.OneLine(Fmt.StripHidden(name ?? ""), 60);
            if (name.Length == 0) return "";
            string label = name, what = "";
            if (name.StartsWith("mcp__"))
            {
                var bits = name.Split(new[] { "__" }, StringSplitOptions.None);
                if (bits.Length >= 3) label = bits[1] + " · " + bits[2];
            }
            else if (input != null)
            {
                switch (name)
                {
                    case "Bash":
                    case "PowerShell": what = Short(Json.Str(input, "command")); break;
                    case "Read":
                    case "Write":
                    case "Edit":
                    case "MultiEdit":
                    case "NotebookEdit":
                        string f = Json.Str(input, "file_path");
                        if (f.Length == 0) f = Json.Str(input, "notebook_path");
                        what = Short(AgentPath.LastPart(f));
                        break;
                    case "Grep":
                    case "Glob": what = Short(Json.Str(input, "pattern")); break;
                    case "WebFetch":
                        Uri u;
                        what = Uri.TryCreate(Json.Str(input, "url"), UriKind.Absolute, out u) ? u.Host : "";
                        break;
                    case "WebSearch": what = Short(Json.Str(input, "query")); break;
                    case "Agent":
                    case "Task": what = Short(Json.Str(input, "description")); break;
                    case "Skill": what = Short(Json.Str(input, "skill")); break;
                }
            }
            return what.Length > 0 ? label + " · " + what : label;
        }

        // One line, CommandMax characters, an ellipsis when cut
        static string Short(string s)
        {
            string one = Fmt.OneLine(Fmt.StripHidden(s ?? ""), int.MaxValue);
            if (one.Length <= CommandMax) return one;
            int cut = CommandMax;
            if (char.IsHighSurrogate(one[cut - 1])) cut--;
            return one.Substring(0, cut) + "…";
        }

        // Lines kept, hidden characters out, TextMax with an ellipsis
        static string Cap(string s)
        {
            var sb = new StringBuilder();
            foreach (char ch in Fmt.StripHidden((s ?? "").Replace("\r\n", "\n")))
                sb.Append(ch == '\n' || ch == '\t' ? ch : char.IsControl(ch) ? ' ' : ch);
            string t = sb.ToString().Trim();
            if (t.Length <= TextMax) return t;
            int cut = TextMax - 1;
            if (char.IsHighSurrogate(t[cut - 1])) cut--;
            return t.Substring(0, cut) + "…";
        }

        public static List<object> ToJson(ChatRead r)
        {
            var list = new List<object>();
            foreach (var it in r.Items)
                list.Add(new Dictionary<string, object> { { "seq", it.Seq }, { "role", it.Role }, { "text", it.Text }, { "at", it.At } });
            return list;
        }
    }
}
