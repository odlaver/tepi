using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Tepi
{
    // A finished agent turn, shown on the phone
    class AgentDone
    {
        static int nextId;
        public readonly int Id = Interlocked.Increment(ref nextId);
        public string SessionId = "", Agent = "", Project = "", Summary = "";
        public int Seconds;
        public bool Failed;
        public DateTime AtUtc = DateTime.UtcNow;
        // Stop hook waiting for a reply; null when it stopped
        public StopHold Hold;

        public bool Holding { get { return Hold != null && !Hold.Closed; } }
    }

    // Phone side of agents: finished cards, replies, clipboard
    partial class Island
    {
        readonly List<AgentDone> finished = new List<AgentDone>();

        // Stop or StopFailure (UI thread); a held hook is always answered
        void AgentFinished(HookEvent ev, AgentSession s)
        {
            var hold = ev.Hold;
            DateTime start = s.TurnStartedUtc > DateTime.MinValue ? s.TurnStartedUtc : s.StartedUtc;
            int secs = Math.Max(0, (int)(DateTime.UtcNow - start).TotalSeconds);
            bool chained = s.PhoneChain;
            s.PhoneChain = false;
            if (phone == null || !phone.IsPaired || !AgentReply.ShouldNotify(secs, chained))
            {
                if (hold != null) hold.Answer(null);
                return;
            }
            var d = new AgentDone { SessionId = s.Id, Agent = AgentAdapters.Label(ev.Agent), Project = s.Project, Seconds = secs, Failed = s.Failed, Summary = DoneSummary(s) };
            if (hold != null && !s.Failed && AgentReply.ShouldHold(settings.GetBool("agent.reply", false), phone.Online, hold.Active, chained, secs))
            {
                d.Hold = hold;
                s.Activity = Lang.T("Menunggu balasan dari HP");
            }
            else if (hold != null) hold.Answer(null);
            // Newest per session
            foreach (var old in finished.FindAll(x => x.SessionId == s.Id)) if (old.Hold != null) old.Hold.Answer(null);
            finished.RemoveAll(x => x.SessionId == s.Id);
            finished.Insert(0, d);
            TrimFinished();
        }

        // Last message, else what changed, else the activity
        string DoneSummary(AgentSession s)
        {
            if (s.LastMessage.Length > 0) return Fmt.OneLine(s.LastMessage, AgentReply.SummaryMax);
            string recap = TurnRecap(s);
            return recap.Length > 0 ? recap : Fmt.OneLine(s.Activity, AgentReply.SummaryMax);
        }

        // Four at most, quarter of an hour, holds kept
        void TrimFinished()
        {
            var cut = DateTime.UtcNow.AddMinutes(-15);
            finished.RemoveAll(x => !x.Holding && x.AtUtc < cut);
            while (finished.Count > 4)
            {
                var last = finished[finished.Count - 1];
                if (last.Hold != null) last.Hold.Answer(null);
                finished.RemoveAt(finished.Count - 1);
            }
        }

        // From /phone/decide {done, reply} or {done, dismiss}
        void PhoneDoneReply(int id, string text)
        {
            var d = finished.Find(x => x.Id == id);
            if (d == null) return;
            if (text == null)
            {
                if (d.Hold != null) d.Hold.Answer(null);
                finished.Remove(d);
                PublishPhone();
                return;
            }
            string reply = AgentReply.Clean(text);
            // Only a held Stop can take it; nothing is ever typed
            if (reply.Length == 0 || d.Hold == null || !d.Hold.Answer(reply)) return;
            finished.Remove(d);
            AgentSession s;
            if (sessions.TryGetValue(d.SessionId, out s)) ContinueFromPhone(s, Lang.T("Balasan dari HP"));
            ShowInfo(IcoPhone, Lang.F("Balasan dari HP ke {0}", d.Agent), Fmt.Visible(Fmt.OneLine(reply, 120)), true);
            PublishPhone();
            AgentKick();
        }

        // A new turn that came from the phone; its Stop may be held again
        static void ContinueFromPhone(AgentSession s, string activity)
        {
            s.PhoneChain = true;
            s.State = AgentState.Working;
            s.TurnStartedUtc = DateTime.UtcNow;
            s.Failed = false;
            s.TurnFiles.Clear();
            s.TurnCommands = s.TurnFailed = 0;
            s.Tool = "";
            s.Activity = activity;
        }

        // Phone commands for Claude Code sessions (agent.queue), protocol 4
        readonly AgentQueue agentQueue = new AgentQueue();

        // Claude Code only: it continues from a Stop hook
        static bool TakesCommands(AgentSession s) { return s != null && s.Agent == "claude" && s.State != AgentState.Ended; }

        // From /phone/decide {queue:{session, text}}: a held Stop takes it now, else the session's next Stop
        void PhoneQueue(int handle, string text)
        {
            if (!agentQueue.On) return;
            AgentSession s = null;
            foreach (var x in sessions.Values) if (x.Handle == handle) s = x;
            if (!TakesCommands(s)) return;
            string t;
            var routed = agentQueue.Route(finished, s.Id, text, out t);
            if (routed == AgentQueue.Routed.Dropped) return;
            if (routed == AgentQueue.Routed.Held)
            {
                ContinueFromPhone(s, Lang.T("Perintah dari HP"));
                ShowInfo(IcoPhone, Lang.T("Perintah dari HP dikirim"), Fmt.Visible(Fmt.OneLine(t, 120)), true);
            }
            else ShowInfo(IcoPhone, Lang.F("Perintah dari HP antre · {0}", s.Project), Fmt.Visible(Fmt.OneLine(t, 120)), true);
            PublishPhone();
            AgentKick();
        }

        // From /phone/decide {queue_cancel:id}
        void PhoneQueueCancel(int id)
        {
            if (!agentQueue.Cancel(id)) return;
            PublishPhone();
            AgentKick();
        }

        // Stop answered with a queued command (hub thread already replied)
        void QueueDelivered(HookEvent ev, AgentSession s)
        {
            ContinueFromPhone(s, Lang.T("Perintah dari HP"));
            ShowInfo(IcoPhone, Lang.T("Perintah dari HP dikirim"), Fmt.Visible(Fmt.OneLine(ev.Delivered, 120)), true);
        }

        internal void SetQueue(bool on)
        {
            settings.Set("agent.queue", on);
            settings.Save();
            agentQueue.On = on;
            if (!on) agentQueue.Clear(null);
            PublishPhone();
        }

        // Queued commands of a session, for the phone, oldest first; protocol 5: state queued or sent (sentAt),
        // sent ones stay 30 minutes
        List<object> QueueJson(AgentSession s)
        {
            var list = new List<object>();
            foreach (var q in agentQueue.Items(s.Id))
            {
                var o = new Dictionary<string, object> { { "id", q.Id }, { "text", q.Text }, { "at", UnixMs(q.AtUtc) }, { "state", q.Sent ? "sent" : "queued" } };
                if (q.Sent) o["sentAt"] = UnixMs(q.SentUtc);
                list.Add(o);
            }
            return list;
        }

        // Protocol 5: held = a Stop waits for the phone now (until waitUntil); idle = nothing holds it, a command
        // goes in when the terminal is used again; absent while working
        void WaitJson(AgentSession s, Dictionary<string, object> o)
        {
            var d = AgentQueue.HeldFor(finished, s.Id);
            if (d != null)
            {
                o["wait"] = "held";
                o["waitUntil"] = UnixMs(d.Hold.UntilUtc);
            }
            else if (s.State == AgentState.Done || s.State == AgentState.Ready) o["wait"] = "idle";
        }

        // Protocol 5 chat: transcript by phone handle, swapped whole on the UI thread, read on the phone thread
        volatile Dictionary<int, string> chatFiles = new Dictionary<int, string>();
        // Setting agent.chat
        volatile bool chatOn = true;

        // Claude Code sessions with a local transcript
        void PublishChatFiles()
        {
            // Also after a settings import
            chatOn = settings.GetBool("agent.chat", true);
            var map = new Dictionary<int, string>();
            foreach (var s in sessions.Values)
                if (s.State != AgentState.Ended && s.Agent == "claude" && SessionStore.LocalFile(s.Transcript)) map[s.Handle] = s.Transcript;
            chatFiles = map;
        }

        // From /phone/decide {chat:{session, after}} (phone thread): the reply itself, sealed by the caller
        string PhoneChat(int handle, long after)
        {
            var chat = new Dictionary<string, object> { { "session", handle }, { "items", new List<object>() }, { "more", false } };
            if (!chatOn) chat["off"] = true;
            else
            {
                string path;
                var map = chatFiles;
                if (map != null && map.TryGetValue(handle, out path))
                {
                    var r = AgentChat.Read(path, after, AgentChat.MaxItems);
                    chat["items"] = AgentChat.ToJson(r);
                    chat["more"] = r.More;
                    if (r.Reset) chat["reset"] = true;
                }
            }
            return Json.Encode(new Dictionary<string, object> { { "ok", true }, { "chat", chat } });
        }

        internal void SetChat(bool on)
        {
            settings.Set("agent.chat", on);
            settings.Save();
            chatOn = on;
            PublishPhone();
        }

        // Island line: "2 perintah HP antre"
        string QueueNote(AgentSession s)
        {
            int n = agentQueue.Count(s.Id);
            if (n == 0) return "";
            // Restored: only a Stop hook takes it, when the terminal is used again
            return s.Dormant ? Lang.F("{0} perintah HP antre · diam — dikirim saat sesi dipakai lagi", n) : Lang.F("{0} perintah HP antre", n);
        }

        // Hub thread said the hold is over
        void HoldOver(StopHold h)
        {
            var d = finished.Find(x => x.Hold == h);
            if (d == null) return;
            d.Hold = null;
            AgentSession s;
            if (h.Reply == null && sessions.TryGetValue(h.SessionId, out s) && s.State == AgentState.Done && s.Activity == Lang.T("Menunggu balasan dari HP")) s.Activity = "";
            PublishPhone();
            Kick();
        }

        // Someone at the laptop: let it stop now
        void ReleaseHolds(string sessionId)
        {
            foreach (var d in finished)
                if (d.Hold != null && (sessionId == null || d.SessionId == sessionId)) d.Hold.Answer(null);
        }

        internal void SetReply(bool on)
        {
            settings.Set("agent.reply", on);
            settings.Save();
            if (hub != null) hub.ReplyOn = on;
            if (!on) ReleaseHolds(null);
            // Protocol 5: the phone's idle hint follows replyOn
            PublishPhone();
        }

        internal void SetReplyWait(int seconds)
        {
            settings.Set("agent.reply.wait", AgentReply.Wait(seconds));
            settings.Save();
            if (hub != null) hub.ReplyWait = AgentReply.Wait(seconds);
        }

        static long UnixMs(DateTime utc) { return (long)(utc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds; }

        // Phone fields: finished turns, newest first
        List<object> FinishedJson()
        {
            TrimFinished();
            var list = new List<object>();
            foreach (var d in finished)
                list.Add(new Dictionary<string, object> {
                    { "id", d.Id }, { "agent", d.Agent }, { "project", d.Project }, { "summary", d.Summary }, { "secs", d.Seconds }, { "failed", d.Failed },
                    { "at", UnixMs(d.AtUtc) }, { "hold", d.Holding }, { "until", d.Holding ? UnixMs(d.Hold.UntilUtc) : 0L } });
            return list;
        }

        // Live "allow similar" rules of a session, for the phone
        static List<object> SimilarJson(AgentSession s)
        {
            var list = new List<object>();
            var now = DateTime.UtcNow;
            foreach (var kv in s.Similar)
                if (kv.Value > now) list.Add(new Dictionary<string, object> { { "label", Similar.Label(kv.Key) }, { "until", UnixMs(kv.Value) } });
            return list;
        }

        // Minutes left on the longest rule, 0 when none
        static int SimilarLeft(AgentSession s)
        {
            var now = DateTime.UtcNow;
            double best = 0;
            foreach (var v in s.Similar.Values) best = Math.Max(best, (v - now).TotalMinutes);
            return best <= 0 ? 0 : Math.Max(1, (int)Math.Ceiling(best));
        }

        // Allow now, then the same tool and pattern for 10 minutes, this session only
        void AllowSimilar(Approval a)
        {
            if (a.Truncated || a.Risk != null || a.Rich || a.Similar == null) return;
            AgentSession s;
            if (!sessions.TryGetValue(a.SessionId, out s)) { Decide(a, "allow"); return; }
            s.Similar[a.Similar] = DateTime.UtcNow.AddMinutes(Similar.Minutes);
            Decide(a, "allow");
            // Same kind already waiting: through as well
            foreach (var b in approvals.FindAll(x => x.SessionId == a.SessionId && x.Similar == a.Similar && !x.Rich && !x.Truncated && x.Risk == null)) Decide(b, "allow");
            ShowInfo(Ink.IcoTerminal, Lang.F("Sejenis diizinkan {0} menit", Similar.Minutes), Similar.Label(a.Similar));
        }

        // Phone to laptop: text into the clipboard, a short toast
        void PhoneClip(Dictionary<string, object> clip)
        {
            if (!settings.GetBool("phone.clip", true)) return;
            string text = Json.Str(clip, "text");
            if (text.Length == 0 || text.Length > PhoneLink.ClipMax) return;
            string win = text.Replace("\r\n", "\n").Replace("\n", "\r\n");
            // Never offered back to the phone
            clipFromPhone = win;
            try { Clipboard.SetText(win, TextDataFormat.UnicodeText); }
            catch (Exception ex)
            {
                Log.Write("phone clip: " + ex.Message);
                ShowFail(IcoPhone, Lang.T("Clipboard sedang dipakai"), Lang.T("coba kirim lagi dari HP"), true);
                return;
            }
            Uri u;
            string t = text.Trim();
            bool link = t.IndexOf(' ') < 0 && Uri.TryCreate(t, UriKind.Absolute, out u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp);
            string title = Json.Str(clip, "from") == "share" ? (link ? Lang.T("Tautan dari HP") : Lang.T("Teks dari HP")) : Lang.T("Clipboard dari HP");
            // Shown, never opened
            ShowArrival(IcoPhone, title, Lang.T("Disalin · ") + Fmt.Visible(Fmt.OneLine(text, 120)));
        }

        // Laptop clipboard to the phone, only when asked
        void SendClipToPhone()
        {
            if (phone == null || !phone.IsPaired) return;
            string text = null;
            try { if (Clipboard.ContainsText()) text = Clipboard.GetText(TextDataFormat.UnicodeText); }
            catch (Exception ex) { Log.Write("clip to phone: " + ex.Message); }
            if (string.IsNullOrEmpty(text)) { ShowWarn(IcoPhone, Lang.T("Clipboard kosong"), Lang.T("Hanya teks yang bisa dikirim ke HP"), true); return; }
            SendClipText(text);
        }
    }
}
