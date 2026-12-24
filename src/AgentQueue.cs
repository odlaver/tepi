using System;
using System.Collections.Generic;
using System.Threading;

namespace Tepi
{
    // One command typed on the phone for a Claude Code session
    class QueuedCommand
    {
        public int Id;
        public string Text = "";
        public DateTime AtUtc;
        // Protocol 5: went back at a Stop; kept Minutes after SentUtc so the phone shows "terkirim"
        public bool Sent;
        public DateTime SentUtc;
    }

    // Commands from the phone, per Claude Code session, memory only (phone protocol 4, sent state 5).
    // Never typed into a terminal: the session's next Stop hook answers {"decision":"block","reason":<text>}.
    // Hub thread takes, UI thread adds and reads: everything under one lock.
    class AgentQueue
    {
        // Waiting items per session; sent ones do not count
        public const int Max = 5;
        public const int Minutes = 30;
        // Sent items kept per session
        public const int SentMax = 10;

        static int nextId;
        readonly object sync = new object();
        readonly Dictionary<string, List<QueuedCommand>> bySession = new Dictionary<string, List<QueuedCommand>>();

        // Setting agent.queue; off: nothing is added or delivered
        public volatile bool On = true;
        // Clock, replaced in tests
        public Func<DateTime> Now = () => DateTime.UtcNow;

        // Drops expired items of one session (waiting: 30 min after queued, sent: 30 min after sent); caller holds the lock
        List<QueuedCommand> Live(string sessionId)
        {
            List<QueuedCommand> list;
            if (sessionId == null || !bySession.TryGetValue(sessionId, out list)) return null;
            var cut = Now().AddMinutes(-Minutes);
            list.RemoveAll(x => x.Sent ? x.SentUtc <= cut : x.AtUtc <= cut);
            if (list.Count == 0) { bySession.Remove(sessionId); return null; }
            return list;
        }

        static int Waiting(List<QueuedCommand> list)
        {
            int n = 0;
            if (list != null) foreach (var x in list) if (!x.Sent) n++;
            return n;
        }

        // Cleaned like a phone reply; 0 when empty, off, or full
        public int Add(string sessionId, string text)
        {
            if (!On || string.IsNullOrEmpty(sessionId)) return 0;
            string t = AgentReply.Clean(text);
            if (t.Length == 0) return 0;
            lock (sync)
            {
                var list = Live(sessionId);
                if (list == null) bySession[sessionId] = list = new List<QueuedCommand>();
                if (Waiting(list) >= Max) return 0;
                var q = new QueuedCommand { Id = Interlocked.Increment(ref nextId), Text = t, AtUtc = Now() };
                list.Add(q);
                return q.Id;
            }
        }

        // Taken by a held Stop at once: only a sent record, so the phone sees "terkirim"
        public int AddSent(string sessionId, string text)
        {
            if (string.IsNullOrEmpty(sessionId)) return 0;
            string t = AgentReply.Clean(text);
            if (t.Length == 0) return 0;
            lock (sync)
            {
                var list = Live(sessionId);
                if (list == null) bySession[sessionId] = list = new List<QueuedCommand>();
                var now = Now();
                var q = new QueuedCommand { Id = Interlocked.Increment(ref nextId), Text = t, AtUtc = now, Sent = true, SentUtc = now };
                list.Add(q);
                TrimSent(list);
                return q.Id;
            }
        }

        static void TrimSent(List<QueuedCommand> list)
        {
            int sent = list.Count - Waiting(list);
            for (int i = 0; i < list.Count && sent > SentMax; )
                if (list[i].Sent) { list.RemoveAt(i); sent--; } else i++;
        }

        // Any session; false when the id is unknown or already sent
        public bool Cancel(int id)
        {
            lock (sync)
                foreach (var kv in bySession)
                    if (kv.Value.RemoveAll(x => x.Id == id && !x.Sent) > 0)
                    {
                        if (kv.Value.Count == 0) bySession.Remove(kv.Key);
                        return true;
                    }
            return false;
        }

        // At Stop: the oldest waiting item, marked sent (it stays listed); null when none or off
        public QueuedCommand Next(string sessionId)
        {
            if (!On) return null;
            lock (sync)
            {
                var list = Live(sessionId);
                if (list == null) return null;
                foreach (var q in list)
                    if (!q.Sent)
                    {
                        q.Sent = true;
                        q.SentUtc = Now();
                        TrimSent(list);
                        return q;
                    }
                return null;
            }
        }

        // Hub thread, at Stop: text of Next
        public string Take(string sessionId)
        {
            var q = Next(sessionId);
            return q == null ? null : q.Text;
        }

        // Taken but it never reached the agent (the hold closed first): waiting again
        public void Unsend(int id)
        {
            lock (sync)
                foreach (var list in bySession.Values)
                    foreach (var q in list)
                        if (q.Id == id) { q.Sent = false; q.SentUtc = DateTime.MinValue; return; }
        }

        // SessionEnd, or the setting turned off
        public void Clear(string sessionId)
        {
            lock (sync)
            {
                if (sessionId == null) bySession.Clear();
                else bySession.Remove(sessionId);
            }
        }

        // Live copies, waiting and sent, oldest first
        public List<QueuedCommand> Items(string sessionId)
        {
            lock (sync)
            {
                var list = Live(sessionId);
                var copy = new List<QueuedCommand>();
                if (list != null)
                    foreach (var q in list) copy.Add(new QueuedCommand { Id = q.Id, Text = q.Text, AtUtc = q.AtUtc, Sent = q.Sent, SentUtc = q.SentUtc });
                return copy;
            }
        }

        // Waiting items only
        public int Count(string sessionId)
        {
            lock (sync) return Waiting(Live(sessionId));
        }

        // Expired items and gone sessions; true when something went
        public bool Sweep(ICollection<string> alive)
        {
            lock (sync)
            {
                int before = Total();
                foreach (var id in new List<string>(bySession.Keys))
                    if (alive != null && !alive.Contains(id)) bySession.Remove(id);
                    else Live(id);
                return Total() != before;
            }
        }

        int Total()
        {
            int n = 0;
            foreach (var list in bySession.Values) n += list.Count;
            return n;
        }

        public enum Routed { Dropped, Held, Queued }

        // Phone command (UI thread): a Stop held for the phone takes it at once and its card goes,
        // else it waits for the session's next Stop
        public Routed Route(List<AgentDone> finished, string sessionId, string text, out string clean)
        {
            clean = AgentReply.Clean(text);
            if (!On || clean.Length == 0 || string.IsNullOrEmpty(sessionId)) return Routed.Dropped;
            var d = HeldFor(finished, sessionId);
            if (d != null && d.Hold.Answer(clean))
            {
                finished.Remove(d);
                AddSent(sessionId, clean);
                return Routed.Held;
            }
            return Add(sessionId, clean) > 0 ? Routed.Queued : Routed.Dropped;
        }

        // A Stop of this session held for the phone, if any
        public static AgentDone HeldFor(List<AgentDone> finished, string sessionId)
        {
            if (finished == null) return null;
            foreach (var d in finished)
                if (d.SessionId == sessionId && d.Holding) return d;
            return null;
        }
    }
}
