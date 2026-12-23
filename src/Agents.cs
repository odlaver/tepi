using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Tepi
{
    enum AgentState { Ready, Working, Waiting, Done, Ended }

    class AgentSession
    {
        public string Id = "", Project = "", Cwd = "", Profile = "";
        public AgentState State;
        public string Tool = "", Activity = "", LastMessage = "";
        // Latest TodoWrite / update_plan / write_todos
        public List<PlanStep> Plan;
        public bool Failed;
        public IntPtr Window;
        public int Pid;
        public readonly HashSet<string> Files = new HashSet<string>();
        // Requests the user chose to always allow, this session only
        public readonly HashSet<string> Trusted = new HashSet<string>();
        public int Commands;
        // This turn only, for the finish recap
        public readonly HashSet<string> TurnFiles = new HashSet<string>();
        public int TurnCommands, TurnFailed;
        public DateTime StartedUtc, LastUtc, TurnStartedUtc;
    }

    // Permission prompt held until answered
    class Approval
    {
        public string SessionId = "", Project = "", Profile = "", Tool = "", Detail = "", Note = "", Key = "", Agent = "Claude";
        // Whole request in one line, for the phone
        public string Line = "";
        // Hash of the full request, for "Always"
        public string Trust = "";
        public int Lines, Scroll;
        // Truncated: never allowed from the island
        public bool ReadAll, Truncated;
        // Risky: never "Always", never auto-allowed
        public string Risk;
        public readonly List<string> Flags = new List<string>();
        // Coloured change for edit requests
        public List<DiffLine> Diff;
        public List<KeyValuePair<DiffLine, string>> DiffRows;
        public DateTime CreatedUtc = DateTime.UtcNow, ShownUtc;
        // Stable handle for the phone link
        static int nextId;
        public readonly int Id = Interlocked.Increment(ref nextId);
        public readonly ManualResetEvent Answered = new ManualResetEvent(false);
        public string Decision; // allow, deny, or null = terminal
        int closed;

        public bool Closed { get { return closed != 0; } }

        // First answer wins across threads
        public bool Answer(string decision)
        {
            if (Interlocked.CompareExchange(ref closed, 1, 0) != 0) return false;
            Decision = decision;
            Answered.Set();
            return true;
        }
    }

    class HookEvent
    {
        public string Agent = "claude", Name = "", SessionId = "";
        public Dictionary<string, object> Data;
        public Approval Approval;
        public IntPtr Window;
        public int Pid;
    }

    // Hook server; approvals wait for clicks
    class AgentHub
    {
        public event Action<HookEvent> Received;
        public event Action<Approval> Expired;
        // /activity, /item, /mcp, answered on the hub thread
        public Func<string, Dictionary<string, object>, Socket, string> Scripts;

        readonly int port;
        readonly string token;
        readonly int waitSeconds;
        TcpListener listener;
        public string Error;

        public AgentHub(int port, string token, int waitSeconds)
        {
            this.port = port;
            this.token = token;
            this.waitSeconds = waitSeconds;
        }

        public int Port { get { return port; } }

        // Free port; pending approvals go to terminal
        public void Stop()
        {
            try { if (listener != null) listener.Stop(); }
            catch (Exception ex) { Log.Write("hook stop: " + ex.Message); }
        }

        // Random free loopback port, 20000-59999
        public static int FreePort()
        {
            var bytes = new byte[4];
            using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
                for (int i = 0; i < 24; i++)
                {
                    rng.GetBytes(bytes);
                    int p = 20000 + (int)(BitConverter.ToUInt32(bytes, 0) % 40000);
                    try
                    {
                        var probe = new TcpListener(IPAddress.Loopback, p) { ExclusiveAddressUse = true };
                        probe.Start();
                        probe.Stop();
                        return p;
                    }
                    catch (SocketException) { }
                }
            return 47821;
        }

        public void Start()
        {
            try
            {
                listener = new TcpListener(IPAddress.Loopback, port);
                // No other socket may share the port
                listener.ExclusiveAddressUse = true;
                listener.Start();
            }
            catch (Exception ex)
            {
                Error = Lang.T("Port ") + port + Lang.T(" sudah dipakai aplikasi lain");
                Log.Write("hook server: " + ex.Message);
                return;
            }
            var t = new Thread(Prof.Wrap(Accept)) { IsBackground = true, Name = "hooks" };
            t.Start();
        }

        // Open connections; each approval holds one
        readonly Semaphore slots = new Semaphore(32, 32);

        void Accept()
        {
            // Own listener; a restart makes another
            var own = listener;
            while (true)
            {
                TcpClient c;
                try { c = own.AcceptTcpClient(); }
                // Stopped: end here, no retry spin
                catch (InvalidOperationException) { return; }
                catch (Exception ex)
                {
                    var se = ex as SocketException;
                    if (se != null && se.SocketErrorCode == SocketError.Interrupted) return;
                    Log.Write("hook accept: " + ex.Message);
                    Thread.Sleep(500);
                    continue;
                }
                if (!slots.WaitOne(0)) { c.Close(); continue; }
                // Own thread: approvals wait up to agent.wait
                var t = new Thread(delegate () { try { Serve(c); } finally { slots.Release(); } }) { IsBackground = true, Name = "hook" };
                t.Start();
            }
        }

        void Serve(TcpClient client)
        {
            using (client)
            {
                try
                {
                    client.ReceiveTimeout = 5000;
                    var stream = client.GetStream();
                    int started = Environment.TickCount;
                    string head;
                    byte[] early;
                    if (!ReadHead(stream, started, out head, out early)) { Reply(stream, 400, ""); return; }
                    var lines = head.Split(new[] { "\r\n" }, StringSplitOptions.None);
                    var parts = lines[0].Split(' ');
                    var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 1; i < lines.Length; i++)
                    {
                        int colon = lines[i].IndexOf(':');
                        if (colon > 0) headers[lines[i].Substring(0, colon).Trim()] = lines[i].Substring(colon + 1).Trim();
                    }
                    string got, path = parts.Length >= 2 ? parts[1] : "";
                    // "/hook": Claude; "/hook/<agent>": relay
                    string agent = path == "/hook" ? "claude" : path == "/notify" ? "plugin" : path == "/usage" ? "usage" : path == "/activity" || path == "/item" || path == "/mcp" ? "script" :
                                   path.StartsWith("/hook/") ? Uri.UnescapeDataString(path.Substring(6)).ToLowerInvariant() : null;
                    // Scripts only through /notify, usage through /usage
                    if ((agent == "plugin" && path != "/notify") || (agent == "usage" && path != "/usage") || (agent == "script" && path != "/activity" && path != "/item" && path != "/mcp")) agent = null;
                    // Token before body; reject browser Origin
                    if (parts[0] != "POST" || agent == null || agent.Length == 0 || agent.Length > 32 || headers.ContainsKey("Origin") ||
                        !headers.TryGetValue("X-Tepi-Token", out got) || !SameToken(got, token))
                    {
                        Reply(stream, 403, "");
                        return;
                    }
                    byte[] body;
                    if (!ReadBody(stream, head, early, started, agent == "usage" || agent == "script" ? 16 * 1024 : 8 * 1024 * 1024, out body)) { Reply(stream, 400, ""); return; }
                    Dictionary<string, object> data;
                    try { data = Json.Parse(Encoding.UTF8.GetString(body)) as Dictionary<string, object>; }
                    catch (ArgumentException) { data = null; }
                    if (data == null) { Reply(stream, 400, ""); return; }
                    // Activities and items answer here; --wait holds the line
                    if (agent == "script")
                    {
                        var scripts = Scripts;
                        Reply(stream, 200, scripts == null ? "{\"ok\":false,\"error\":\"off\"}" : scripts(path, data, client.Client));
                        return;
                    }
                    var ev = new HookEvent { Agent = agent, Name = Json.Str(data, "hook_event_name"), SessionId = Json.Str(data, "session_id"), Data = data };
                    // Remember where the agent runs, for click-to-focus
                    if (agent != "usage")
                        try { ev.Window = TerminalFinder.ForConnection((IPEndPoint)client.Client.RemoteEndPoint, port, out ev.Pid); }
                        catch (Exception ex) { Log.Write("terminal lookup: " + ex.Message); }

                    if (ev.Name != "PermissionRequest" || agent == "plugin" || agent == "usage")
                    {
                        Reply(stream, 200, "");
                        Raise(ev);
                        return;
                    }

                    ev.Approval = new Approval { SessionId = ev.SessionId };
                    try
                    {
                        Raise(ev);
                        var deadline = DateTime.UtcNow.AddSeconds(waitSeconds);
                        while (!ev.Approval.Answered.WaitOne(250))
                        {
                            if (DateTime.UtcNow > deadline || Gone(client))
                            {
                                if (ev.Approval.Answer(null)) Expire(ev.Approval);
                                break;
                            }
                        }
                        Reply(stream, 200, Decision(ev.Approval));
                    }
                    finally
                    {
                        if (ev.Approval.Answer(null)) Expire(ev.Approval);
                        ev.Approval.Answered.Close();
                    }
                }
                catch (Exception ex) { Log.Write("hook serve: " + ex.Message); }
            }
        }

        static string Decision(Approval a)
        {
            if (a.Decision == "allow")
                return "{\"hookSpecificOutput\":{\"hookEventName\":\"PermissionRequest\",\"decision\":{\"behavior\":\"allow\"}}}";
            if (a.Decision == "deny")
                return "{\"hookSpecificOutput\":{\"hookEventName\":\"PermissionRequest\",\"decision\":{\"behavior\":\"deny\",\"message\":" + Json.Encode(Lang.T("Ditolak dari Tepi.")) + "}}}";
            return "";
        }

        // Constant time: no byte-by-byte guessing
        static bool SameToken(string a, string b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        // Claude Code dropped the hook request
        static bool Gone(TcpClient c)
        {
            try { return c.Client.Poll(0, SelectMode.SelectRead) && c.Client.Available == 0; }
            catch (Exception) { return true; }
        }

        void Raise(HookEvent ev)
        {
            var h = Received;
            if (h != null) h(ev);
        }

        void Expire(Approval a)
        {
            var h = Expired;
            if (h != null) h(a);
        }

        // Whole request must arrive within this
        const int RequestMs = 10000;

        internal static bool ReadHead(NetworkStream s, int started, out string head, out byte[] early)
        {
            head = null;
            early = null;
            var buf = new MemoryStream();
            var one = new byte[4096];
            int headEnd = -1;
            while (headEnd < 0)
            {
                if (Environment.TickCount - started > RequestMs) return false;
                int n = s.Read(one, 0, one.Length);
                if (n <= 0) return false;
                buf.Write(one, 0, n);
                if (buf.Length > 64 * 1024) return false;
                headEnd = IndexOf(buf.GetBuffer(), (int)buf.Length);
            }
            var all = buf.ToArray();
            head = Encoding.ASCII.GetString(all, 0, headEnd);
            early = new byte[all.Length - headEnd - 4];
            Array.Copy(all, headEnd + 4, early, 0, early.Length);
            return true;
        }

        internal static bool ReadBody(NetworkStream s, string head, byte[] early, int started, int cap, out byte[] body)
        {
            body = null;
            int length = 0;
            bool expect = false;
            foreach (var l in head.Split(new[] { "\r\n" }, StringSplitOptions.None))
            {
                if (l.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase)) int.TryParse(l.Substring(15).Trim(), out length);
                if (l.StartsWith("Expect:", StringComparison.OrdinalIgnoreCase) && l.IndexOf("100-continue", StringComparison.OrdinalIgnoreCase) > 0) expect = true;
            }
            if (length < 0 || length > cap) return false;
            var rest = new MemoryStream();
            rest.Write(early, 0, early.Length);
            if (expect && rest.Length < length)
            {
                var go = Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n");
                s.Write(go, 0, go.Length);
            }
            var one = new byte[8192];
            while (rest.Length < length)
            {
                if (Environment.TickCount - started > RequestMs) return false;
                int n = s.Read(one, 0, one.Length);
                if (n <= 0) return false;
                rest.Write(one, 0, n);
            }
            body = rest.ToArray();
            return true;
        }

        static int IndexOf(byte[] b, int len)
        {
            for (int i = 0; i + 3 < len; i++)
                if (b[i] == 13 && b[i + 1] == 10 && b[i + 2] == 13 && b[i + 3] == 10) return i;
            return -1;
        }

        internal static void Reply(NetworkStream s, int status, string body)
        {
            var payload = Encoding.UTF8.GetBytes(body);
            string reason = status == 200 ? "OK" : status == 403 ? "Forbidden" : "Bad Request";
            var head = "HTTP/1.1 " + status + " " + reason + "\r\nContent-Type: application/json\r\nContent-Length: " + payload.Length + "\r\nConnection: close\r\n\r\n";
            var h = Encoding.ASCII.GetBytes(head);
            s.Write(h, 0, h.Length);
            s.Write(payload, 0, payload.Length);
            s.Flush();
        }

        // Short line describing a tool call
        public static string Describe(string tool, Dictionary<string, object> input)
        {
            if (input == null) return tool;
            switch (tool)
            {
                case "Bash":
                case "PowerShell": return Fmt.OneLine(Json.Str(input, "command"), 400);
                case "Read":
                case "Write":
                case "Edit":
                case "NotebookEdit": return LastPart(Json.Str(input, "file_path"));
                case "Grep": return Json.Str(input, "pattern");
                case "Glob": return Json.Str(input, "pattern");
                case "WebFetch":
                    Uri u;
                    return Uri.TryCreate(Json.Str(input, "url"), UriKind.Absolute, out u) ? u.Host + u.AbsolutePath : Json.Str(input, "url");
                case "WebSearch": return Json.Str(input, "query");
                case "Agent":
                case "Task": return Fmt.OneLine(Json.Str(input, "description"), 120);
                case "Skill": return Json.Str(input, "skill");
            }
            if (tool.StartsWith("mcp__"))
            {
                var bits = tool.Split(new[] { "__" }, StringSplitOptions.None);
                return bits.Length >= 3 ? bits[1] + " · " + bits[2] : tool;
            }
            return "";
        }

        // Last path segment; never throws on odd characters
        public static string LastPart(string path)
        {
            string p = (path ?? "").TrimEnd('\\', '/');
            return p.Substring(Math.Max(p.LastIndexOf('\\'), p.LastIndexOf('/')) + 1);
        }

        public static string ToolLabel(string tool)
        {
            switch (tool)
            {
                case "Bash": return "Bash";
                case "PowerShell": return "PowerShell";
                case "Read": return Lang.T("Baca");
                case "Write": return Lang.T("Tulis");
                case "Edit": return "Edit";
                case "Grep": return Lang.T("Cari");
                case "Glob": return Lang.T("Cari berkas");
                case "WebFetch": return Lang.T("Buka web");
                case "WebSearch": return Lang.T("Cari web");
                case "Agent":
                case "Task": return "Subagent";
                case "TodoWrite": return "Todo";
            }
            return tool.StartsWith("mcp__") ? "MCP" : tool;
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
