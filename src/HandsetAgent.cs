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
            if (sessions.TryGetValue(d.SessionId, out s))
            {
                s.PhoneChain = true;
                s.State = AgentState.Working;
                s.TurnStartedUtc = DateTime.UtcNow;
                s.Failed = false;
                s.TurnFiles.Clear();
                s.TurnCommands = s.TurnFailed = 0;
                s.Tool = "";
                s.Activity = Lang.T("Balasan dari HP");
            }
            ShowInfo(IcoPhone, Lang.F("Balasan dari HP ke {0}", d.Agent), Fmt.Visible(Fmt.OneLine(reply, 120)), true);
            PublishPhone();
            AgentKick();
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
            ShowInfo(IcoPhone, title, Lang.T("Disalin · ") + Fmt.Visible(Fmt.OneLine(text, 120)), true);
        }

        // Laptop clipboard to the phone, only when asked
        void SendClipToPhone()
        {
            if (phone == null || !phone.IsPaired) return;
            string text = null;
            try { if (Clipboard.ContainsText()) text = Clipboard.GetText(TextDataFormat.UnicodeText); }
            catch (Exception ex) { Log.Write("clip to phone: " + ex.Message); }
            if (string.IsNullOrEmpty(text)) { ShowWarn(IcoPhone, Lang.T("Clipboard kosong"), Lang.T("Hanya teks yang bisa dikirim ke HP"), true); return; }
            bool cut = Encoding.UTF8.GetByteCount(text) > PhoneLink.ClipMax;
            if (!phone.OfferClip(text)) { ShowFail(IcoPhone, Lang.T("Clipboard tidak bisa dikirim"), "", true); return; }
            if (!phone.Online) ShowWarn(IcoPhone, Lang.T("Menunggu HP"), Lang.T("Clipboard menunggu 2 menit sampai HP tersambung"), true);
            else ShowOk(IcoPhone, Lang.T("Clipboard dikirim ke HP"), cut ? Lang.T("Dipotong jadi 64 KB") : Fmt.Visible(Fmt.OneLine(text, 80)), true);
        }
    }
}
