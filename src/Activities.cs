using System;
using System.Collections.Generic;
using System.Drawing;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Tepi
{
    // Icon names, also read by --mcp
    static class ScriptIcons
    {
        public static readonly string[] Names = { "terminal", "build", "code", "download", "upload", "sync", "video", "music", "image", "cloud", "mail", "chat", "timer", "bell", "globe", "folder", "document", "save", "play", "star", "flag", "check", "warning", "info", "gear" };
    }

    // One activity placed by a script
    class ScriptAct
    {
        public string Id = "", Title = "", Detail = "";
        public char Glyph;
        public int Percent = -1;
        public bool Busy, Asking;
        public string[] Buttons = new string[0];
        public DateTime StartedUtc, ExpiresUtc, AskedUtc;
        public ActWait Wait;
        // Drawing copy: clock area and painter
        public RectangleF ClockAt;
        public Action<DateTime> Clock;

        public ScriptAct Copy()
        {
            var c = (ScriptAct)MemberwiseClone();
            c.Asking = Wait != null && Buttons.Length > 0;
            c.Wait = null;
            c.Clock = null;
            return c;
        }
    }

    // A held --wait request
    class ActWait
    {
        public readonly ManualResetEvent Done = new ManualResetEvent(false);
        public string Result = "", Button = "";
        public int Index;
        int closed;

        public bool Close(string result, string button, int index)
        {
            if (Interlocked.CompareExchange(ref closed, 1, 0) != 0) return false;
            Result = result;
            Button = button;
            Index = index;
            Done.Set();
            return true;
        }
    }

    // Activities from scripts: Tepi.exe --activity, POST /activity
    partial class Island
    {
        const int ActMax = 5, ActTitleMax = 60, ActDetailMax = 120, ActLabelMax = 24, ActButtonMax = 3, ActRowsMax = 3;
        const int TtlDefault = 600, TtlMin = 5, TtlMax = 86400;
        const float ActRowH = 34, ActPillH = 28;
        const double ActArm = 0.6;

        // Shared with the hub thread, under actLock
        readonly object actLock = new object();
        List<ScriptAct> acts;
        int actPosted;
        // UI thread copy, newest first, asking first
        ScriptAct[] actView = new ScriptAct[0];
        System.Windows.Forms.Timer expireTimer, armTimer;
        DateTime lastActToastUtc;

        bool ActsOn { get { return settings.GetBool("activity.on", false); } }

        // Fixed icon names; nothing else is drawn
        static readonly string[] ScriptIconNames = ScriptIcons.Names;
        static readonly char[] ScriptIconGlyphs = { '\uE756', '\uE90F', '\uE943', '\uE896', '\uE898', '\uE895', '\uE714', '\uE8D6', '\uEB9F', '\uE753', '\uE715', '\uE8BD', '\uE916', '\uEA8F', '\uE774', '\uE8B7', '\uE8A5', '\uE74E', '\uE768', '\uE734', '\uE7C1', '\uE73E', '\uE7BA', '\uE946', '\uE713' };

        static char ScriptGlyph(string name)
        {
            int i = Array.IndexOf(ScriptIconNames, (name ?? "").Trim().ToLowerInvariant());
            return ScriptIconGlyphs[i < 0 ? 0 : i];
        }

        // Letters, digits, dot, dash, underscore
        static string ScriptId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 32) return null;
            foreach (char c in id)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '.' || c == '-' || c == '_')) return null;
            return id;
        }

        static string ScriptFail(string error)
        {
            return Json.Encode(new Dictionary<string, object> { { "ok", false }, { "error", error } });
        }

        const string ScriptOk = "{\"ok\":true}";

        static bool ScriptFlag(Dictionary<string, object> d, string key)
        {
            object v;
            return d.TryGetValue(key, out v) && v is bool && (bool)v;
        }

        // Missing: fallback; not a number: NaN
        static double ScriptNum(Dictionary<string, object> d, string key, double fallback)
        {
            object v;
            if (!d.TryGetValue(key, out v) || v == null) return fallback;
            if (v is string || v is bool || v is System.Collections.ICollection) return double.NaN;
            try { return Convert.ToDouble(v, System.Globalization.CultureInfo.InvariantCulture); }
            catch (Exception) { return double.NaN; }
        }

        static int ScriptTtl(Dictionary<string, object> d, int fallback)
        {
            double t = ScriptNum(d, "ttl", fallback);
            if (double.IsNaN(t)) return -1;
            return (int)Math.Max(TtlMin, Math.Min(TtlMax, t));
        }

        // Hub thread; never runs anything
        string OnScript(string path, Dictionary<string, object> d, Socket peer)
        {
            try
            {
                if (path == "/item") return ItemRequest(d);
                if (path == "/mcp") return McpRequest(d, peer);
                if (!ActsOn) return ScriptFail("off");
                return ActRequest(d, peer);
            }
            catch (Exception ex)
            {
                Log.Write("script " + path + ": " + ex.Message);
                return ScriptFail("error");
            }
        }

        string ActRequest(Dictionary<string, object> d, Socket peer)
        {
            string id = ScriptId(Json.Str(d, "id"));
            if (id == null) return ScriptFail("id");
            string state = Json.Str(d, "state");
            if (state == "done" || state == "fail" || state == "remove") return EndAct(id, state, d);
            if (state.Length > 0 && state != "set") return ScriptFail("state");

            string title = CleanText(Json.Str(d, "title"), ActTitleMax), detail = CleanText(Json.Str(d, "detail"), ActDetailMax);
            bool wait = ScriptFlag(d, "wait"), busy = ScriptFlag(d, "busy");
            double pct = ScriptNum(d, "progress", -1);
            if (double.IsNaN(pct)) return ScriptFail("progress");
            if (pct >= 0 && busy) return ScriptFail("progress");
            int ttl = ScriptTtl(d, TtlDefault);
            if (ttl < 0) return ScriptFail("ttl");
            var labels = new List<string>();
            foreach (var b in Json.Arr(d, "buttons"))
            {
                string label = CleanText(b as string, ActLabelMax);
                if (label.Length > 0) labels.Add(label);
            }
            if (labels.Count > ActButtonMax) return ScriptFail("buttons");

            var now = DateTime.UtcNow;
            ActWait w = null, replaced = null;
            lock (actLock)
            {
                if (acts == null) acts = new List<ScriptAct>();
                var a = acts.Find(x => x.Id == id);
                if (a == null)
                {
                    if (title.Length == 0) return ScriptFail("title");
                    if (acts.Count >= ActMax) return ScriptFail("limit");
                    a = new ScriptAct { Id = id, StartedUtc = now, Glyph = ScriptGlyph(null) };
                    acts.Add(a);
                }
                if (title.Length > 0) a.Title = title;
                if (d.ContainsKey("detail")) a.Detail = detail;
                if (d.ContainsKey("icon")) a.Glyph = ScriptGlyph(Json.Str(d, "icon"));
                if (pct >= 0) { a.Percent = (int)Math.Min(100, Math.Round(pct)); a.Busy = false; }
                else if (busy) { a.Percent = -1; a.Busy = true; }
                // A question is not busy work
                else if (wait && labels.Count > 0) { a.Percent = -1; a.Busy = false; }
                a.ExpiresUtc = now.AddSeconds(ttl);
                // Buttons only while someone waits for them
                if (wait)
                {
                    replaced = a.Wait;
                    w = new ActWait();
                    a.Wait = w;
                    a.Buttons = labels.ToArray();
                    a.AskedUtc = now;
                }
            }
            if (replaced != null) replaced.Close("replaced", "", 0);
            PostActs();
            return w == null ? ScriptOk : HoldAct(id, w, peer);
        }

        // done, fail: a toast; remove: silent
        string EndAct(string id, string state, Dictionary<string, object> d)
        {
            ScriptAct gone = null;
            lock (actLock)
            {
                if (acts != null)
                {
                    gone = acts.Find(x => x.Id == id);
                    if (gone != null) acts.Remove(gone);
                }
            }
            if (gone != null && gone.Wait != null) gone.Wait.Close(state == "done" ? "done" : state == "fail" ? "failed" : "removed", "", 0);
            PostActs();
            if (state != "remove")
            {
                string title = CleanText(Json.Str(d, "title"), ActTitleMax), detail = CleanText(Json.Str(d, "detail"), ActDetailMax);
                if (title.Length == 0 && gone != null) title = gone.Title;
                bool failed = state == "fail";
                if (title.Length > 0) Post(() => ActEndToast(title, detail, failed));
            }
            return ScriptOk;
        }

        // Half a second apart, like --notify
        void ActEndToast(string title, string detail, bool failed)
        {
            if ((DateTime.UtcNow - lastActToastUtc).TotalSeconds < 0.5) return;
            lastActToastUtc = DateTime.UtcNow;
            if (failed) ShowFail('\0', title, detail.Length > 0 ? detail : Lang.T("gagal"), true);
            else ShowOk('\0', title, detail.Length > 0 ? detail : Lang.T("selesai"), true);
        }

        // Answer when pressed, ended, or the caller left
        string HoldAct(string id, ActWait w, Socket peer)
        {
            IAsyncResult gone = null;
            try { gone = peer.BeginReceive(new byte[1], 0, 1, SocketFlags.None, null, null); }
            catch (Exception) { }
            int hit = 0;
            if (gone != null) hit = WaitHandle.WaitAny(new[] { w.Done, gone.AsyncWaitHandle });
            else w.Done.WaitOne();
            if (hit != 0)
            {
                if (w.Close("gone", "", 0))
                {
                    // Caller is gone: its buttons go too
                    lock (actLock)
                    {
                        var a = acts != null ? acts.Find(x => x.Id == id) : null;
                        if (a != null && a.Wait == w) { a.Wait = null; a.Buttons = new string[0]; }
                    }
                    PostActs();
                }
                else w.Done.WaitOne();
            }
            var r = new Dictionary<string, object> { { "ok", true }, { "result", w.Result } };
            if (w.Result == "button") { r["button"] = w.Button; r["index"] = w.Index; }
            return Json.Encode(r);
        }

        // UI thread: button pressed
        void AnswerAct(string id, int index)
        {
            ScriptAct a;
            lock (actLock)
            {
                a = acts != null ? acts.Find(x => x.Id == id) : null;
                if (a == null || a.Wait == null || index < 0 || index >= a.Buttons.Length) return;
                acts.Remove(a);
            }
            a.Wait.Close("button", a.Buttons[index], index + 1);
            ActsChanged();
        }

        // Switched off: every activity ends
        void ClearActs()
        {
            List<ScriptAct> old;
            lock (actLock) { old = acts; acts = null; }
            if (old != null) foreach (var a in old) if (a.Wait != null) a.Wait.Close("removed", "", 0);
            ActsChanged();
        }

        void PostActs()
        {
            if (Interlocked.Exchange(ref actPosted, 1) == 0) Post(ActsChanged);
        }

        // Fresh drawing copy, expiry, redraw
        void ActsChanged()
        {
            Interlocked.Exchange(ref actPosted, 0);
            var list = new List<ScriptAct>();
            lock (actLock) if (acts != null) foreach (var a in acts) list.Add(a.Copy());
            list.Sort((x, y) => x.Asking != y.Asking ? (x.Asking ? -1 : 1) : y.StartedUtc.CompareTo(x.StartedUtc));
            foreach (var c in list)
            {
                var cc = c;
                cc.Clock = t => TextEnd(Elapsed(DateTime.UtcNow - cc.StartedUtc), Ink.Semi(12f), p.T.Sub, cc.ClockAt.Right - 2, cc.ClockAt.Y + cc.ClockAt.Height / 2, 2000);
            }
            actView = list.ToArray();
            // Buttons wake once armed
            if (actView.Length > 0 && actView[0].Asking)
            {
                if (armTimer == null)
                {
                    armTimer = new System.Windows.Forms.Timer { Interval = (int)(ActArm * 1000) + 40 };
                    armTimer.Tick += delegate { armTimer.Stop(); Kick(); };
                }
                armTimer.Stop();
                armTimer.Start();
            }
            ArmExpiry();
            Kick();
        }

        // One-shot timer at the nearest expiry; none when empty
        void ArmExpiry()
        {
            var next = DateTime.MaxValue;
            lock (actLock)
            {
                if (acts != null) foreach (var a in acts) if (a.ExpiresUtc < next) next = a.ExpiresUtc;
                if (items != null) foreach (var it in items) if (it.ExpiresUtc < next) next = it.ExpiresUtc;
            }
            if (next == DateTime.MaxValue)
            {
                if (expireTimer != null) { expireTimer.Stop(); expireTimer.Dispose(); expireTimer = null; }
                return;
            }
            if (expireTimer == null)
            {
                expireTimer = new System.Windows.Forms.Timer();
                expireTimer.Tick += delegate { ExpireScripts(); };
            }
            expireTimer.Stop();
            expireTimer.Interval = (int)Math.Max(50, Math.Min(int.MaxValue, (next - DateTime.UtcNow).TotalMilliseconds + 20));
            expireTimer.Start();
        }

        void ExpireScripts()
        {
            var now = DateTime.UtcNow;
            var ended = new List<ActWait>();
            bool itemsGone = false;
            lock (actLock)
            {
                if (acts != null)
                    for (int i = acts.Count - 1; i >= 0; i--)
                        if (acts[i].ExpiresUtc <= now)
                        {
                            if (acts[i].Wait != null) ended.Add(acts[i].Wait);
                            acts.RemoveAt(i);
                        }
                if (items != null) itemsGone = items.RemoveAll(x => x.ExpiresUtc <= now) > 0;
            }
            foreach (var w in ended) w.Close("expired", "", 0);
            if (itemsGone) ItemsChanged();
            ActsChanged();
        }

        // Island view

        bool ActAsking { get { return actView.Length > 0 && actView[0].Asking; } }

        int ActRows { get { return Math.Min(ActRowsMax, actView.Length); } }

        bool ActSingle { get { return actView.Length == 1 && !actView[0].Asking; } }

        float ActHeight()
        {
            if (actView.Length == 0 || ActSingle) return 38;
            return 6 + ActRows * ActRowH + (ActAsking ? ActPillH + 12 : 0) + 4;
        }

        float ActWidth()
        {
            if (actView.Length == 0 || p.G == null) return 300;
            return Clamp(ActNeed(), 260, 480);
        }

        // Rows share one icon axis
        float ActIconHalf()
        {
            float half = 0;
            for (int i = 0; i < ActRows; i++) half = Math.Max(half, Ink.IconHalf(actView[i].Glyph, 13f));
            return half;
        }

        float ActTextX() { return PillEnd + ActIconHalf() * 2 + LeadGap; }

        // Widest row or the buttons
        float ActNeed()
        {
            float w = 0, x = ActTextX();
            for (int i = 0; i < ActRows; i++)
            {
                var a = actView[i];
                float row = InkEnd(a.Title, Ink.Semi(12.5f)) + ActRight(a);
                if (a.Detail.Length > 0) row = p.Measure(a.Title, Ink.Semi(12.5f)) + 8 + InkEnd(a.Detail, Ink.Text(12f)) + ActRight(a);
                w = Math.Max(w, x + row + PillEnd);
            }
            if (ActAsking)
            {
                float bx = x;
                foreach (var label in actView[0].Buttons) bx += ActPillW(label) + 8;
                w = Math.Max(w, bx - 8 + PillEnd);
            }
            return w;
        }

        // Nothing pinned right: rows sit centred
        float ActShift(float w)
        {
            if (actView.Length > ActRows) return 0;
            for (int i = 0; i < ActRows; i++) if (actView[i].Percent >= 0 || actView[i].Busy) return 0;
            return Spare(w, ActNeed());
        }

        float ActRight(ScriptAct a)
        {
            return a.Percent >= 0 ? p.Measure("100%", Ink.Semi(12f)) + 12 : a.Busy ? 56 : 0;
        }

        float ActPillW(string label) { return Math.Max(72, p.Measure(label, Ink.Semi(13f)) + 32); }

        void DrawActs(float w, float h)
        {
            int rows = ActRows;
            if (rows == 0) return;
            bool single = ActSingle;
            float top = single ? 0 : ActAsking ? 2.7f : 5, rh = single ? h : ActRowH, shift = ActShift(w), tx = shift + ActTextX();
            for (int i = 0; i < rows; i++)
                DrawActRow(actView[i], w, top + i * rh, rh, single, i == rows - 1 ? actView.Length - rows : 0, tx);
            if (ActAsking) DrawActButtons(actView[0], tx, top + rows * rh + 4);
        }

        void DrawActRow(ScriptAct a, float w, float y, float rh, bool single, int more, float tx)
        {
            float cy = y + rh / 2, right = w - PillEnd;
            p.Icon(a.Glyph, 13f, p.T.Text, tx - LeadGap - ActIconHalf(), cy);
            if (more > 0)
            {
                string m = "+" + more;
                TextEnd(m, Ink.Small(11.5f), p.T.Sub, right, cy, 2000);
                right -= p.Measure(m, Ink.Small(11.5f)) + 10;
            }
            if (a.Percent >= 0)
            {
                string pc = Ink.Percent(a.Percent);
                TextEnd(pc, Ink.Semi(12f), p.T.Sub, right, cy, 2000);
                right -= p.Measure(pc, Ink.Semi(12f)) + 12;
                // Edge light traces a lone bar
                if (!(single && EdgeOn))
                {
                    var bar = new RectangleF(tx, y + rh - (single ? 7 : 5), w - tx - PillEnd, 2);
                    p.FillRound(bar, 1, p.T.Line);
                    p.FillRound(new RectangleF(bar.X, bar.Y, Math.Max(2, bar.Width * a.Percent / 100f), 2), 1, p.T.Accent);
                }
            }
            else if (a.Busy)
            {
                // Elapsed ticks once a second
                a.ClockAt = new RectangleF(right - 50, cy - 10, 52, 20);
                LiveRect(a.ClockAt, TickFps, a.Clock);
                right -= 56;
            }
            float x = tx;
            var semi = Ink.Semi(12.5f);
            p.Text(a.Title, semi, p.T.Text, x, cy, right - x + 1, StringAlignment.Near);
            x += Math.Min(right - x, p.Measure(a.Title, semi)) + 8;
            if (a.Detail.Length > 0 && right - x > 24) p.Text(a.Detail, Ink.Text(12f), p.T.Sub, x, cy, right - x + 1, StringAlignment.Near);
        }

        // First button leads; disarmed briefly against stray clicks
        void DrawActButtons(ScriptAct a, float x, float y)
        {
            bool armed = (DateTime.UtcNow - a.AskedUtc).TotalSeconds >= ActArm;
            for (int i = 0; i < a.Buttons.Length; i++)
            {
                string id = a.Id, label = a.Buttons[i];
                int idx = i;
                float bw = ActPillW(label);
                Pill(new RectangleF(x, y, bw, ActPillH), "act:" + i, label, i == 0 ? PillKind.Primary : PillKind.Secondary, delegate { AnswerAct(id, idx); }, armed);
                x += bw + 8;
            }
        }

        // Beside music: icon or ring
        void PaintActBubble(float bx, float cy)
        {
            if (actView.Length == 0) return;
            var a = actView[0];
            if (a.Percent >= 0) Ring(bx, cy, 7f, a.Percent / 100f, p.T.Accent, 2f);
            else p.Icon(a.Glyph, 12f, p.T.Text, bx, cy);
        }

        void SideAct(float w, float h)
        {
            if (actView.Length == 0) return;
            var a = actView[0];
            SideGlyph(w, h, a.Glyph, a.Percent >= 0 ? Ink.Percent(a.Percent) : actView.Length > 1 ? "+" + (actView.Length - 1) : "");
        }

        float ActFraction()
        {
            return actView.Length > 0 && actView[0].Percent >= 0 ? actView[0].Percent / 100f : -1;
        }

        string DescribeAct()
        {
            if (actView.Length == 0) return "";
            var a = actView[0];
            string s = a.Detail.Length > 0 ? a.Title + ". " + a.Detail : a.Title;
            if (a.Percent >= 0) s += ". " + Ink.Percent(a.Percent);
            if (a.Asking) s += ". " + string.Join(", ", a.Buttons);
            return s;
        }

        void SetScriptActs(bool on)
        {
            settings.Set("activity.on", on);
            settings.Save();
            if (!on) ClearActs();
        }
    }

    // Tepi.exe --activity and --item
    static class ScriptCommand
    {
        [DllImport("kernel32.dll")] static extern bool AttachConsole(int pid);

        // --activity <id> --title <t> [--detail <t>] [--progress N | --busy] [--icon <name>] [--button <label>]... [--ttl S] [--wait]
        public static int Activity(string[] args)
        {
            if (args.Length < 2 || args[1].StartsWith("--")) return 2;
            var o = new Dictionary<string, object> { { "id", args[1] } };
            var buttons = new List<object>();
            bool wait = false;
            for (int i = 2; i < args.Length; i++)
            {
                string a = args[i];
                bool more = i + 1 < args.Length;
                int n;
                if (a == "--title" && more) o["title"] = args[++i];
                else if (a == "--detail" && more) o["detail"] = args[++i];
                else if (a == "--icon" && more) o["icon"] = args[++i];
                else if (a == "--button" && more) buttons.Add(args[++i]);
                else if (a == "--progress" && more && int.TryParse(args[++i], out n)) o["progress"] = n;
                else if (a == "--ttl" && more && int.TryParse(args[++i], out n)) o["ttl"] = n;
                else if (a == "--busy") o["busy"] = true;
                else if (a == "--wait") wait = true;
                else if (a == "--done" && !o.ContainsKey("state")) o["state"] = "done";
                else if (a == "--fail" && !o.ContainsKey("state")) o["state"] = "fail";
                else if (a == "--remove" && !o.ContainsKey("state")) o["state"] = "remove";
                else return 2;
            }
            if ((o.ContainsKey("progress") && o.ContainsKey("busy")) || (wait && o.ContainsKey("state"))) return 2;
            if (wait)
            {
                o["wait"] = true;
                if (buttons.Count > 0) o["buttons"] = buttons;
            }
            return Send("/activity", o, wait);
        }

        // --item <id> --text <t> [--icon <name>] [--where bar|dock] [--ttl S]
        public static int Item(string[] args)
        {
            if (args.Length < 2 || args[1].StartsWith("--")) return 2;
            var o = new Dictionary<string, object> { { "id", args[1] } };
            for (int i = 2; i < args.Length; i++)
            {
                string a = args[i];
                bool more = i + 1 < args.Length;
                int n;
                if (a == "--text" && more) o["text"] = args[++i];
                else if (a == "--icon" && more) o["icon"] = args[++i];
                else if (a == "--where" && more) o["where"] = args[++i];
                else if (a == "--ttl" && more && int.TryParse(args[++i], out n)) o["ttl"] = n;
                else if (a == "--remove") o["state"] = "remove";
                else return 2;
            }
            return Send("/item", o, false);
        }

        // Exit codes: see docs/protokol.md
        static int Send(string path, Dictionary<string, object> o, bool wait)
        {
            if (!Relay.Running()) return 1;
            string answer = Relay.Post(path, Encoding.UTF8.GetBytes(Json.Encode(o)), wait ? 0 : 3000);
            Dictionary<string, object> r = null;
            try { r = Json.Parse(answer) as Dictionary<string, object>; }
            catch (ArgumentException) { }
            if (r == null) return 1;
            object ok;
            if (!r.TryGetValue("ok", out ok) || !(ok is bool) || !(bool)ok)
            {
                Write(true, Json.Str(r, "error"));
                return 3;
            }
            switch (Json.Str(r, "result"))
            {
                case "button":
                    Write(false, Json.Str(r, "button"));
                    return 10 + (int)Json.Num(r, "index", 0);
                case "expired": return 4;
                case "removed":
                case "replaced": return 5;
                case "failed": return 6;
            }
            return 0;
        }

        static void Write(bool error, string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            try
            {
                // Plain terminal: borrow the caller's console
                if (!(error ? Console.IsErrorRedirected : Console.IsOutputRedirected)) AttachConsole(-1);
                var b = Encoding.UTF8.GetBytes(line + "\n");
                using (var s = error ? Console.OpenStandardError() : Console.OpenStandardOutput()) s.Write(b, 0, b.Length);
            }
            catch (Exception) { }
        }
    }
}
