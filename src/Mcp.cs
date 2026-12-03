using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Sockets;
using System.Threading;
using System.Windows.Forms;

namespace Tepi
{
    // Island side of Tepi.exe --mcp: POST /mcp
    partial class Island
    {
        const int McpRemindMax = 10;
        // Under actLock; null until used
        HashSet<string> mcpActs;
        // UI thread; null until used
        List<OneShot> mcpShots;
        long mcpToastTicks;

        bool McpOn { get { return settings.GetBool("mcp.on", false); } }

        // Hub thread; ids get a per-client prefix
        string McpRequest(Dictionary<string, object> d, Socket peer)
        {
            if (!McpOn) return ScriptFail("off");
            string session = Json.Str(d, "session");
            if (session.Length != 4) return ScriptFail("session");
            foreach (char c in session) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return ScriptFail("session");
            string prefix = "mcp" + session;
            switch (Json.Str(d, "op"))
            {
                case "notify": return McpNotify(d);
                case "progress": return McpProgress(prefix + ".", d);
                case "ask": return McpAsk(prefix + "-", d, peer);
                case "end":
                    string ask = ScriptId(Json.Str(d, "ask"));
                    if (ask == null || ask.Length > 8) return ScriptFail("id");
                    McpEnd(prefix + "-" + ask);
                    return ScriptOk;
                case "clear":
                    McpClear(prefix);
                    return ScriptOk;
                case "timer": return McpTimer(d);
                case "remind": return McpRemind(d);
            }
            return ScriptFail("op");
        }

        string McpNotify(Dictionary<string, object> d)
        {
            string title = CleanText(Json.Str(d, "title"), 80), detail = CleanText(Json.Str(d, "detail"), 160);
            if (title.Length == 0) return ScriptFail("title");
            // Half a second apart across clients
            long now = DateTime.UtcNow.Ticks, last = Interlocked.Read(ref mcpToastTicks);
            if (now - last < TimeSpan.TicksPerSecond / 2 || Interlocked.CompareExchange(ref mcpToastTicks, now, last) != last) return ScriptFail("rate");
            Post(() => ShowInfo('\0', title, detail, true));
            return ScriptOk;
        }

        string McpProgress(string prefix, Dictionary<string, object> d)
        {
            string id = ScriptId(Json.Str(d, "id"));
            if (id == null || id.Length > 24) return ScriptFail("id");
            string full = prefix + id, state = Json.Str(d, "state");
            var a = new Dictionary<string, object> { { "id", full } };
            if (d.ContainsKey("title")) a["title"] = Json.Str(d, "title");
            if (d.ContainsKey("detail")) a["detail"] = Json.Str(d, "detail");
            if (state == "done" || state == "failed" || state == "remove")
            {
                McpEnd(full, state == "failed" ? "fail" : state, a);
                return ScriptOk;
            }
            if (state.Length > 0 && state != "running") return ScriptFail("state");
            object v;
            if (d.TryGetValue("percent", out v)) a["progress"] = v;
            if (ScriptFlag(d, "busy")) a["busy"] = true;
            if (d.ContainsKey("icon"))
            {
                string icon = Json.Str(d, "icon");
                if (Array.IndexOf(ScriptIconNames, icon) < 0) return ScriptFail("icon");
                a["icon"] = icon;
            }
            a["ttl"] = d.TryGetValue("ttl_seconds", out v) ? v : 600;
            McpTrack(full);
            string r = ActRequest(a, null);
            McpTrack(null);
            return r;
        }

        string McpAsk(string prefix, Dictionary<string, object> d, Socket peer)
        {
            string ask = ScriptId(Json.Str(d, "ask"));
            if (ask == null || ask.Length > 8) return ScriptFail("id");
            string full = prefix + ask;
            var labels = new List<object>();
            foreach (var b in Json.Arr(d, "options"))
            {
                string label = CleanText(b as string, ActLabelMax);
                if (label.Length == 0 || labels.Contains(label)) return ScriptFail("buttons");
                labels.Add(label);
            }
            if (labels.Count == 0 || labels.Count > ActButtonMax) return ScriptFail("buttons");
            double wait = ScriptNum(d, "timeout_seconds", 300);
            if (double.IsNaN(wait)) return ScriptFail("ttl");
            var a = new Dictionary<string, object>
            {
                { "id", full }, { "title", Json.Str(d, "question") }, { "detail", Json.Str(d, "detail") }, { "icon", "chat" },
                { "buttons", labels.ToArray() }, { "wait", true }, { "ttl", Math.Max(5, Math.Min(3600, wait)) },
            };
            McpTrack(full);
            string r = ActRequest(a, peer);
            // Caller gone: the question goes too
            if (r.Contains("\"result\":\"gone\"")) McpEnd(full);
            McpTrack(null);
            return r;
        }

        // Remember an id; prune ended ones
        void McpTrack(string id)
        {
            lock (actLock)
            {
                if (mcpActs == null) mcpActs = new HashSet<string>();
                mcpActs.RemoveWhere(x => x != id && (acts == null || acts.Find(y => y.Id == x) == null));
                if (id != null) mcpActs.Add(id);
            }
        }

        void McpEnd(string id) { McpEnd(id, "remove", new Dictionary<string, object>()); }

        void McpEnd(string id, string state, Dictionary<string, object> d)
        {
            lock (actLock) if (mcpActs != null) mcpActs.Remove(id);
            EndAct(id, state, d);
        }

        // One client's, or every MCP activity
        void McpClear(string prefix)
        {
            var gone = new List<string>();
            lock (actLock) if (mcpActs != null) foreach (var id in mcpActs) if (id.StartsWith(prefix, StringComparison.Ordinal)) gone.Add(id);
            foreach (var id in gone) McpEnd(id);
        }

        string McpTimer(Dictionary<string, object> d)
        {
            double s = ScriptNum(d, "seconds", double.NaN);
            if (double.IsNaN(s) || s != Math.Floor(s) || s < 10 || s > 36000) return ScriptFail("seconds");
            string label = CleanText(Json.Str(d, "label"), 40);
            return McpOnUi(delegate
            {
                // Never replaces the user's timer
                if (TimerOn) return ScriptFail("busy");
                StartTimer(TimerKind.Countdown, TimeSpan.FromSeconds(s), label.Length > 0 ? label : null);
                return Json.Encode(new Dictionary<string, object> { { "ok", true }, { "ends", timerEndUtc.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture) } });
            });
        }

        string McpRemind(Dictionary<string, object> d)
        {
            string text = CleanText(Json.Str(d, "text"), 80);
            if (text.Length == 0) return ScriptFail("text");
            if (d.ContainsKey("time") == d.ContainsKey("in_minutes")) return ScriptFail("time");
            var now = DateTime.Now;
            DateTime at;
            if (d.ContainsKey("in_minutes"))
            {
                double m = ScriptNum(d, "in_minutes", double.NaN);
                if (double.IsNaN(m) || m != Math.Floor(m) || m < 1 || m > 10080) return ScriptFail("time");
                var raw = now.AddMinutes(m);
                // Whole minutes, like the saved file
                at = new DateTime(raw.Year, raw.Month, raw.Day, raw.Hour, raw.Minute, 0).AddMinutes(raw.Second > 0 || raw.Millisecond > 0 ? 1 : 0);
            }
            else
            {
                string t = Json.Str(d, "time");
                DateTime hm;
                if (t.Length == 5 && DateTime.TryParseExact(t, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out hm))
                {
                    at = now.Date + hm.TimeOfDay;
                    if (at <= now) at = at.AddDays(1);
                }
                else if (t.Length != 16 || !DateTime.TryParseExact(t, "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out at)) return ScriptFail("time");
            }
            if (at <= now || at > now.AddDays(7).AddMinutes(1)) return ScriptFail("time");
            return McpOnUi(delegate
            {
                if (mcpShots == null) mcpShots = new List<OneShot>();
                mcpShots.RemoveAll(o => !oneShots.Contains(o));
                if (mcpShots.Count >= McpRemindMax) return ScriptFail("reminders");
                mcpShots.Add(AddOneShot(at, text));
                return Json.Encode(new Dictionary<string, object> { { "ok", true }, { "at", at.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) } });
            });
        }

        // Timers and reminders live on the UI thread
        string McpOnUi(Func<string> f)
        {
            try
            {
                if (!IsHandleCreated || IsDisposed) return ScriptFail("error");
                return (string)Invoke(f);
            }
            catch (Exception ex)
            {
                Log.Write("mcp: " + ex.Message);
                return ScriptFail("error");
            }
        }

        void SetMcp(bool on)
        {
            settings.Set("mcp.on", on);
            settings.Save();
            if (!on) McpClear("mcp");
        }

        // Generic client entry: command and args
        internal static string McpConfig()
        {
            return "{\r\n  \"mcpServers\": {\r\n    \"tepi\": {\r\n      \"command\": " + Json.Encode(Application.ExecutablePath) + ",\r\n      \"args\": [\"--mcp\"]\r\n    }\r\n  }\r\n}\r\n";
        }

        void CopyMcpConfig()
        {
            try
            {
                Clipboard.SetText(McpConfig());
                ShowOk('\0', Lang.T("Konfigurasi MCP disalin"), "", true);
            }
            catch (Exception ex) { Log.Write("mcp config: " + ex.Message); }
        }
    }
}
