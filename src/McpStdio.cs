using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Tepi
{
    // Tepi.exe --mcp: MCP over stdio, forwarded to the island
    static class McpStdio
    {
        const int LineMax = 256 * 1024, BatchMax = 32, CallsMax = 8, RemindMax = 5, TimerMax = 5;
        const string KeyVersion = "io.modelcontextprotocol/protocolVersion", KeyCaps = "io.modelcontextprotocol/clientCapabilities", KeyServer = "io.modelcontextprotocol/serverInfo";
        static readonly string[] Modern = { "2026-07-28" };
        static readonly string[] Legacy = { "2025-11-25", "2025-06-18", "2025-03-26", "2024-11-05" };
        const string Instructions = "Tepi shows notifications, progress, short questions with buttons, timers, and reminders in a dynamic island on the user's Windows desktop. All text is shown as plain text; keep it short.";

        static Stream output;
        static readonly object outLock = new object();
        // Negotiated by initialize; null before
        static volatile string legacy;
        static volatile bool closing;
        static string session;
        static int askSeq, reminds, timers;
        static readonly Dictionary<string, Call> calls = new Dictionary<string, Call>();

        class Call
        {
            public string Ask;
            public volatile bool Cancelled;
        }

        public static int Run(string[] args)
        {
            Lang.English = new Settings().Get("lang", "id") == "en";
            var b = new byte[2];
            using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create()) rng.GetBytes(b);
            session = b[0].ToString("x2") + b[1].ToString("x2");
            Stream input;
            try
            {
                output = Console.OpenStandardOutput();
                input = Console.OpenStandardInput();
            }
            catch (Exception) { return 1; }
            ReadLoop(input);
            Shutdown();
            return 0;
        }

        // Newline-delimited UTF-8; oversized lines skipped
        static void ReadLoop(Stream input)
        {
            var line = new MemoryStream();
            var buf = new byte[65536];
            bool skipping = false;
            while (true)
            {
                int n;
                try { n = input.Read(buf, 0, buf.Length); }
                catch (Exception) { return; }
                if (n <= 0 || closing) return;
                int start = 0;
                for (int i = 0; i < n; i++)
                {
                    if (buf[i] != (byte)'\n') continue;
                    if (!skipping && line.Length + i - start > LineMax) Send(Error(null, -32600, "Message too large"));
                    else if (!skipping)
                    {
                        line.Write(buf, start, i - start);
                        Process(line.ToArray());
                    }
                    line.SetLength(0);
                    skipping = false;
                    start = i + 1;
                }
                if (skipping) continue;
                line.Write(buf, start, n - start);
                if (line.Length > LineMax)
                {
                    line.SetLength(0);
                    skipping = true;
                    Send(Error(null, -32600, "Message too large"));
                }
            }
        }

        static void Process(byte[] raw)
        {
            string text = Encoding.UTF8.GetString(raw).Trim().TrimStart('\uFEFF');
            if (text.Length == 0) return;
            object msg;
            try { msg = Json.Parse(text); }
            catch (Exception) { Send(Error(null, -32700, "Parse error")); return; }
            var batch = msg as object[];
            if (batch == null && msg is ArrayList) batch = ((ArrayList)msg).ToArray();
            if (batch == null) { Handle(msg, r => { if (r != null) Send(r); }); return; }
            // Batches only in the version that had them
            if (legacy != "2025-03-26" || batch.Length == 0 || batch.Length > BatchMax) { Send(Error(null, -32600, "Invalid Request")); return; }
            var results = new List<object>();
            int left = batch.Length;
            var gate = new object();
            foreach (var item in batch)
                Handle(item, r =>
                {
                    lock (gate)
                    {
                        if (r != null) results.Add(r);
                        if (--left == 0 && results.Count > 0) Send(results.ToArray());
                    }
                });
        }

        // Calls reply exactly once; null for no response
        static void Handle(object o, Action<Dictionary<string, object>> reply)
        {
            var m = o as Dictionary<string, object>;
            if (m == null) { reply(Error(null, -32600, "Invalid Request")); return; }
            object id = null;
            bool hasId = m.ContainsKey("id");
            if (hasId && !GoodId(m["id"])) { reply(Error(null, -32600, "Invalid Request")); return; }
            if (hasId) id = m["id"];
            object methodObj;
            m.TryGetValue("method", out methodObj);
            var method = methodObj as string;
            if (Json.Str(m, "jsonrpc") != "2.0" || (methodObj != null && method == null))
            {
                reply(hasId || method != null ? Error(id, -32600, "Invalid Request") : null);
                return;
            }
            // A response from the client: nothing to do
            if (method == null) { reply(null); return; }
            object pObj;
            m.TryGetValue("params", out pObj);
            var p = pObj as Dictionary<string, object>;
            if (pObj != null && p == null) { reply(hasId ? Error(id, -32602, "Invalid params") : null); return; }
            if (p == null) p = new Dictionary<string, object>();

            if (!hasId)
            {
                if (method == "notifications/cancelled") Cancel(p);
                reply(null);
                return;
            }

            if (method == "initialize")
            {
                string asked = Json.Str(p, "protocolVersion");
                if (asked.Length == 0) { reply(Error(id, -32602, "Missing protocolVersion")); return; }
                legacy = Array.IndexOf(Legacy, asked) >= 0 ? asked : Legacy[0];
                reply(Result(id, new Dictionary<string, object>
                {
                    { "protocolVersion", legacy },
                    { "capabilities", new Dictionary<string, object> { { "tools", new Dictionary<string, object> { { "listChanged", false } } } } },
                    { "serverInfo", ServerInfo() },
                    { "instructions", Instructions },
                }, false));
                return;
            }

            var meta = Json.Obj(p, "_meta");
            string version = Json.Str(meta, KeyVersion);
            bool modern;
            if (version.Length > 0 && !(legacy != null && Array.IndexOf(Legacy, version) >= 0))
            {
                if (Array.IndexOf(Modern, version) < 0)
                {
                    var all = new List<object>(Modern);
                    all.AddRange(Legacy);
                    var e = Error(id, -32022, "Unsupported protocol version");
                    ((Dictionary<string, object>)e["error"])["data"] = new Dictionary<string, object> { { "supported", all.ToArray() }, { "requested", Fmt.OneLine(version, 40) } };
                    reply(e);
                    return;
                }
                if (Json.Obj(meta, KeyCaps) == null) { reply(Error(id, -32602, "Missing " + KeyCaps)); return; }
                modern = true;
            }
            else if (legacy != null) modern = false;
            else if (method == "ping") { reply(Result(id, new Dictionary<string, object>(), false)); return; }
            else { reply(Error(id, -32602, "Missing " + KeyVersion + "; send initialize or server/discover first")); return; }

            switch (method)
            {
                case "ping":
                    reply(modern ? Error(id, -32601, "Method not found") : Result(id, new Dictionary<string, object>(), false));
                    return;
                case "server/discover":
                    var all = new List<object>(Modern);
                    all.AddRange(Legacy);
                    reply(Result(id, new Dictionary<string, object>
                    {
                        { "supportedVersions", all.ToArray() },
                        { "capabilities", new Dictionary<string, object> { { "tools", new Dictionary<string, object> { { "listChanged", false } } } } },
                        { "instructions", Instructions },
                        { "ttlMs", 3600000 },
                        { "cacheScope", "public" },
                    }, true));
                    return;
                case "tools/list":
                    if (p.ContainsKey("cursor") && p["cursor"] != null) { reply(Error(id, -32602, "Invalid cursor")); return; }
                    var list = new Dictionary<string, object> { { "tools", Tools() } };
                    if (modern) { list["ttlMs"] = 3600000; list["cacheScope"] = "public"; }
                    reply(Result(id, list, modern));
                    return;
                case "tools/call":
                    StartCall(id, p, modern, reply);
                    return;
            }
            reply(Error(id, -32601, "Method not found"));
        }

        // String or integer; never null
        static bool GoodId(object v)
        {
            if (v is string || v is int || v is long) return true;
            return v is decimal && decimal.Truncate((decimal)v) == (decimal)v;
        }

        static string IdKey(object id) { return (id is string ? "s:" : "n:") + Convert.ToString(id, System.Globalization.CultureInfo.InvariantCulture); }

        static Dictionary<string, object> ServerInfo()
        {
            return new Dictionary<string, object> { { "name", "tepi" }, { "title", "Tepi" }, { "version", Island.AppVersion } };
        }

        static Dictionary<string, object> Result(object id, Dictionary<string, object> result, bool modern)
        {
            if (modern)
            {
                result["resultType"] = "complete";
                result["_meta"] = new Dictionary<string, object> { { KeyServer, ServerInfo() } };
            }
            return new Dictionary<string, object> { { "jsonrpc", "2.0" }, { "id", id }, { "result", result } };
        }

        static Dictionary<string, object> Error(object id, int code, string message)
        {
            return new Dictionary<string, object> { { "jsonrpc", "2.0" }, { "id", id }, { "error", new Dictionary<string, object> { { "code", code }, { "message", message } } } };
        }

        // One line per message, never interleaved
        static void Send(object message)
        {
            if (closing) return;
            var bytes = Encoding.UTF8.GetBytes(Json.Encode(message) + "\n");
            lock (outLock)
            {
                try
                {
                    output.Write(bytes, 0, bytes.Length);
                    output.Flush();
                }
                // Client gone: stop like a closed stdin
                catch (Exception) { closing = true; }
            }
        }

        // Tools run on their own thread; ask blocks only itself
        static void StartCall(object id, Dictionary<string, object> p, bool modern, Action<Dictionary<string, object>> reply)
        {
            string name = Json.Str(p, "name");
            Dictionary<string, object> schema;
            if (!ToolSchemas().TryGetValue(name, out schema)) { reply(Error(id, -32602, "Unknown tool: " + Fmt.OneLine(name, 40))); return; }
            object argObj;
            p.TryGetValue("arguments", out argObj);
            var args = argObj as Dictionary<string, object>;
            if (argObj != null && args == null) { reply(Error(id, -32602, "arguments must be an object")); return; }
            if (args == null) args = new Dictionary<string, object>();
            string key = IdKey(id);
            var call = new Call();
            lock (calls)
            {
                if (calls.ContainsKey(key)) { reply(Error(id, -32600, "Duplicate request id")); return; }
                if (calls.Count >= CallsMax) { reply(Result(id, ToolError("Too many tool calls at once."), modern)); return; }
                calls[key] = call;
            }
            var t = new Thread(delegate ()
            {
                Dictionary<string, object> res;
                try { res = RunTool(name, schema, args, call); }
                catch (Exception) { res = ToolError("Tepi MCP could not finish this call."); }
                lock (calls) calls.Remove(key);
                reply(call.Cancelled || closing ? null : Result(id, res, modern));
            }) { IsBackground = true, Name = "mcp call" };
            t.Start();
        }

        static void Cancel(Dictionary<string, object> p)
        {
            object rid;
            if (!p.TryGetValue("requestId", out rid) || !GoodId(rid)) return;
            Call call;
            string ask;
            lock (calls)
            {
                calls.TryGetValue(IdKey(rid), out call);
                if (call == null) return;
                call.Cancelled = true;
                ask = call.Ask;
            }
            if (ask == null) return;
            // The question leaves the island; twice covers a late start
            ThreadPool.QueueUserWorkItem(delegate
            {
                var end = new Dictionary<string, object> { { "op", "end" }, { "ask", ask } };
                Post(end, 3000);
                Thread.Sleep(500);
                Post(end, 3000);
            });
        }

        // Stdin closed: this client's activities go
        static void Shutdown()
        {
            lock (calls) foreach (var c in calls.Values) c.Cancelled = true;
            closing = true;
            if (Relay.Running()) Post(new Dictionary<string, object> { { "op", "clear" } }, 2000);
        }

        static Dictionary<string, object> Post(Dictionary<string, object> o, int timeoutMs)
        {
            o["session"] = session;
            string answer = Relay.Post("/mcp", Encoding.UTF8.GetBytes(Json.Encode(o)), timeoutMs);
            try { return Json.Parse(answer) as Dictionary<string, object>; }
            catch (Exception) { return null; }
        }

        static Dictionary<string, object> RunTool(string name, Dictionary<string, object> schema, Dictionary<string, object> a, Call call)
        {
            string bad = Check(schema, a);
            if (bad != null) return ToolError(bad);
            var o = new Dictionary<string, object> { { "op", name } };
            foreach (var kv in a) o[kv.Key] = kv.Value;
            switch (name)
            {
                case "progress":
                    if (a.ContainsKey("percent") && a.ContainsKey("busy") && (bool)a["busy"]) return ToolError("Use percent or busy, not both.");
                    break;
                case "remind":
                    if (a.ContainsKey("time") == a.ContainsKey("in_minutes")) return ToolError("Give either time or in_minutes.");
                    if (reminds >= RemindMax) return ToolError("This session already set " + RemindMax + " reminders.");
                    break;
                case "timer":
                    if (timers >= TimerMax) return ToolError("This session already started " + TimerMax + " timers.");
                    break;
                case "ask":
                    lock (calls)
                    {
                        if (call.Cancelled) return ToolError("Cancelled.");
                        foreach (var c in calls.Values) if (c.Ask != null) return ToolError("Another question from this session is still open.");
                        call.Ask = (++askSeq).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    }
                    o["ask"] = call.Ask;
                    break;
            }
            if (!Relay.Running()) return ToolError("Tepi is not running. Start Tepi, then try again.");
            var r = Post(o, name == "ask" ? 0 : 5000);
            if (call.Cancelled) return ToolError("Cancelled.");
            if (r == null) return ToolError(name == "ask" ? "Tepi stopped before the question was answered." : "Tepi did not answer. This needs Tepi 2.6.5 or later.");
            object ok;
            if (!r.TryGetValue("ok", out ok) || !(ok is bool) || !(bool)ok) return ToolError(Explain(Json.Str(r, "error")));
            switch (name)
            {
                case "notify": return ToolText("Shown in the Tepi island.", null);
                case "progress":
                    string state = Json.Str(a, "state");
                    return ToolText(state == "done" || state == "failed" ? "Activity ended with a notification." : state == "remove" ? "Activity removed." : "Activity shown in the Tepi island.", null);
                case "timer":
                    Interlocked.Increment(ref timers);
                    return ToolText("Timer started; it ends at " + Json.Str(r, "ends") + " local time.", null);
                case "remind":
                    Interlocked.Increment(ref reminds);
                    return ToolText("Reminder set for " + Json.Str(r, "at") + " local time.", null);
            }
            return AskResult(r);
        }

        static Dictionary<string, object> AskResult(Dictionary<string, object> r)
        {
            string result = Json.Str(r, "result");
            if (result == "button")
            {
                string label = Json.Str(r, "button");
                int index = (int)Json.Num(r, "index", 0);
                return ToolText("Answer: " + label, new Dictionary<string, object> { { "result", "answered" }, { "answer", label }, { "index", index } });
            }
            if (result == "expired") return ToolText("No answer: the question timed out.", new Dictionary<string, object> { { "result", "timeout" } });
            return ToolText("No answer: the question was dismissed.", new Dictionary<string, object> { { "result", "dismissed" } });
        }

        // Server error words to sentences
        static string Explain(string error)
        {
            switch (error)
            {
                case "off": return Lang.T("Server MCP Tepi mati. Nyalakan di Tepi: Pengaturan › Agen coding › Skrip dan MCP › Server MCP.");
                case "limit": return "The island already shows 5 activities. End or remove one first.";
                case "busy": return "A timer is already running in Tepi; it was not replaced.";
                case "reminders": return "Too many pending reminders from MCP clients (10). Wait until some have fired.";
                case "time": return "time must be a local time in the future within 7 days: HH:MM or YYYY-MM-DDTHH:MM.";
                case "rate": return "Notifications are limited to one per half second.";
                case "title": return "A new activity needs a title.";
                case "progress": return "percent must be a number from 0 to 100, without busy.";
            }
            return "Tepi refused the call (" + Fmt.OneLine(error, 24) + ").";
        }

        static Dictionary<string, object> ToolText(string text, Dictionary<string, object> structured)
        {
            var r = new Dictionary<string, object> { { "content", new object[] { new Dictionary<string, object> { { "type", "text" }, { "text", text } } } }, { "isError", false } };
            if (structured != null) r["structuredContent"] = structured;
            return r;
        }

        static Dictionary<string, object> ToolError(string text)
        {
            var r = ToolText(text, null);
            r["isError"] = true;
            return r;
        }

        // Schema subset used here: type, bounds, pattern, enum
        static string Check(Dictionary<string, object> schema, Dictionary<string, object> args)
        {
            var props = (Dictionary<string, object>)schema["properties"];
            foreach (var k in args.Keys) if (!props.ContainsKey(k)) return "Unknown argument: " + Regex.Replace(Fmt.OneLine(k, 40), @"[^A-Za-z0-9_.-]", "?");
            foreach (string req in (object[])schema["required"]) if (!args.ContainsKey(req) || args[req] == null) return "Missing argument: " + req;
            foreach (var kv in args)
            {
                string e = CheckValue(kv.Key, (Dictionary<string, object>)props[kv.Key], kv.Value);
                if (e != null) return e;
            }
            return null;
        }

        static string CheckValue(string name, Dictionary<string, object> s, object v)
        {
            switch ((string)s["type"])
            {
                case "string":
                    var str = v as string;
                    if (str == null) return name + " must be a string.";
                    if (s.ContainsKey("minLength") && str.Length < (int)s["minLength"]) return name + " must not be empty.";
                    if (s.ContainsKey("maxLength") && str.Length > (int)s["maxLength"]) return name + " is longer than " + s["maxLength"] + " characters.";
                    if (s.ContainsKey("pattern") && (str.IndexOf('\n') >= 0 || !Regex.IsMatch(str, (string)s["pattern"]))) return name + " has the wrong format.";
                    if (s.ContainsKey("enum") && Array.IndexOf((object[])s["enum"], str) < 0) return name + " must be one of: " + string.Join(", ", Array.ConvertAll((object[])s["enum"], x => (string)x)) + ".";
                    return null;
                case "integer":
                    long n;
                    if (!Whole(v, out n)) return name + " must be a whole number.";
                    if (s.ContainsKey("minimum") && n < (int)s["minimum"] || s.ContainsKey("maximum") && n > (int)s["maximum"]) return name + " must be from " + s["minimum"] + " to " + s["maximum"] + ".";
                    return null;
                case "boolean":
                    return v is bool ? null : name + " must be true or false.";
                case "array":
                    var arr = v as object[] ?? (v is ArrayList ? ((ArrayList)v).ToArray() : null);
                    if (arr == null) return name + " must be an array.";
                    if (arr.Length < (int)s["minItems"] || arr.Length > (int)s["maxItems"]) return name + " must have " + s["minItems"] + " to " + s["maxItems"] + " items.";
                    var seen = new HashSet<string>();
                    foreach (var item in arr)
                    {
                        string e = CheckValue(name + " item", (Dictionary<string, object>)s["items"], item);
                        if (e != null) return e;
                        if (!seen.Add((string)item)) return name + " must not repeat an item.";
                    }
                    return null;
            }
            return null;
        }

        static bool Whole(object v, out long n)
        {
            n = 0;
            if (v is int) { n = (int)v; return true; }
            if (v is long) { n = (long)v; return true; }
            if (!(v is decimal)) return false;
            var d = (decimal)v;
            if (decimal.Truncate(d) != d || d > long.MaxValue || d < long.MinValue) return false;
            n = (long)d;
            return true;
        }

        // Tool definitions; also the validation rules
        static Dictionary<string, Dictionary<string, object>> schemas;
        static object[] tools;

        static Dictionary<string, object> Str(int min, int max, string about)
        {
            var d = new Dictionary<string, object> { { "type", "string" }, { "maxLength", max }, { "description", about } };
            if (min > 0) d["minLength"] = min;
            return d;
        }

        static Dictionary<string, object> Int(int min, int max, string about)
        {
            return new Dictionary<string, object> { { "type", "integer" }, { "minimum", min }, { "maximum", max }, { "description", about } };
        }

        static Dictionary<string, object> Obj(Dictionary<string, object> props, params object[] required)
        {
            return new Dictionary<string, object> { { "type", "object" }, { "properties", props }, { "required", required }, { "additionalProperties", false } };
        }

        static Dictionary<string, Dictionary<string, object>> ToolSchemas()
        {
            if (schemas != null) return schemas;
            var s = new Dictionary<string, Dictionary<string, object>>();
            s["notify"] = Obj(new Dictionary<string, object>
            {
                { "title", Str(1, 80, "Short title") },
                { "detail", Str(0, 160, "One line of detail") },
            }, "title");
            var icon = new Dictionary<string, object> { { "type", "string" }, { "enum", Array.ConvertAll(ScriptIcons.Names, x => (object)x) }, { "description", "Icon name" } };
            s["progress"] = Obj(new Dictionary<string, object>
            {
                { "id", new Dictionary<string, object> { { "type", "string" }, { "minLength", 1 }, { "maxLength", 24 }, { "pattern", "^[A-Za-z0-9._-]+$" }, { "description", "Your name for this activity; reuse it to update" } } },
                { "title", Str(0, 60, "Title; required the first time an id is used") },
                { "detail", Str(0, 120, "Detail shown after the title; empty clears it") },
                { "percent", Int(0, 100, "Progress percent; not together with busy") },
                { "busy", new Dictionary<string, object> { { "type", "boolean" }, { "description", "Show elapsed time instead of percent" } } },
                { "icon", icon },
                { "state", new Dictionary<string, object> { { "type", "string" }, { "enum", new object[] { "running", "done", "failed", "remove" } }, { "description", "running (default) shows or updates; done or failed end it with a notification; remove ends it silently" } } },
                { "ttl_seconds", Int(30, 86400, "Seconds the activity stays without an update; default 600") },
            }, "id");
            s["ask"] = Obj(new Dictionary<string, object>
            {
                { "question", Str(1, 60, "The question, short") },
                { "detail", Str(0, 120, "Context shown after the question") },
                { "options", new Dictionary<string, object> { { "type", "array" }, { "items", Str(1, 24, "Button label") }, { "minItems", 1 }, { "maxItems", 3 }, { "uniqueItems", true }, { "description", "Button labels; the first is the main choice" } } },
                { "timeout_seconds", Int(5, 3600, "Seconds to wait for an answer; default 300") },
            }, "question", "options");
            s["timer"] = Obj(new Dictionary<string, object>
            {
                { "seconds", Int(10, 36000, "Length in seconds") },
                { "label", Str(0, 40, "What the timer is for") },
            }, "seconds");
            s["remind"] = Obj(new Dictionary<string, object>
            {
                { "text", Str(1, 80, "What to remind the user of") },
                { "time", new Dictionary<string, object> { { "type", "string" }, { "pattern", @"^([0-9]{4}-[0-9]{2}-[0-9]{2}T)?[0-9]{2}:[0-9]{2}$" }, { "description", "Local time: HH:MM (the next such time) or YYYY-MM-DDTHH:MM; not together with in_minutes" } } },
                { "in_minutes", Int(1, 10080, "Minutes from now; not together with time") },
            }, "text");
            schemas = s;
            return s;
        }

        static object[] Tools()
        {
            if (tools != null) return tools;
            var s = ToolSchemas();
            var askOut = new Dictionary<string, object>
            {
                { "type", "object" },
                { "properties", new Dictionary<string, object>
                    {
                        { "result", new Dictionary<string, object> { { "type", "string" }, { "enum", new object[] { "answered", "timeout", "dismissed" } } } },
                        { "answer", new Dictionary<string, object> { { "type", "string" } } },
                        { "index", new Dictionary<string, object> { { "type", "integer" }, { "minimum", 1 }, { "maximum", 3 } } },
                    } },
                { "required", new object[] { "result" } },
            };
            tools = new object[]
            {
                Tool("notify", "Notify", "Show a short notification in the Tepi island on the user's Windows desktop. Plain text. At most one every half second.", s["notify"], null, true),
                Tool("progress", "Progress", "Show or update a lasting activity in the Tepi island, such as a build or a test run. Call again with the same id to update it. The island shows at most 5 activities, shared with other programs. Without updates an activity disappears after ttl_seconds.", s["progress"], null, true),
                Tool("ask", "Ask", "Ask the user a short question in the Tepi island with up to 3 buttons and wait for the click. Returns the chosen label, or timeout or dismissed. The answer is always one of the labels, never free text.", s["ask"], askOut, false),
                Tool("timer", "Timer", "Start a countdown timer in the Tepi island; it chimes and notifies when it ends. Refused while another timer runs. At most 5 per session.", s["timer"], null, false),
                Tool("remind", "Reminder", "Set a one-time reminder in Tepi, up to 7 days ahead. It stays after this session ends and shows in the island until closed. At most 5 per session.", s["remind"], null, false),
            };
            return tools;
        }

        static Dictionary<string, object> Tool(string name, string title, string about, Dictionary<string, object> input, Dictionary<string, object> outSchema, bool idempotent)
        {
            var t = new Dictionary<string, object>
            {
                { "name", name },
                { "title", title },
                { "description", about },
                { "inputSchema", input },
                { "annotations", new Dictionary<string, object> { { "title", title }, { "readOnlyHint", false }, { "destructiveHint", false }, { "idempotentHint", idempotent }, { "openWorldHint", false } } },
            };
            if (outSchema != null) t["outputSchema"] = outSchema;
            return t;
        }
    }
}
