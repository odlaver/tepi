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
    }

    // Commands from the phone, per Claude Code session, memory only (phone protocol 4).
    // Never typed into a terminal: the session's next Stop hook answers {"decision":"block","reason":<text>}.
    // Hub thread takes, UI thread adds and reads: everything under one lock.
    class AgentQueue
    {
        public const int Max = 5;
        public const int Minutes = 30;

        static int nextId;
        readonly object sync = new object();
        readonly Dictionary<string, List<QueuedCommand>> bySession = new Dictionary<string, List<QueuedCommand>>();

        // Setting agent.queue; off: nothing is added or delivered
        public volatile bool On = true;
        // Clock, replaced in tests
        public Func<DateTime> Now = () => DateTime.UtcNow;

        // Drops expired items of one session; caller holds the lock
        List<QueuedCommand> Live(string sessionId)
        {
            List<QueuedCommand> list;
            if (sessionId == null || !bySession.TryGetValue(sessionId, out list)) return null;
            var cut = Now().AddMinutes(-Minutes);
            list.RemoveAll(x => x.AtUtc <= cut);
            if (list.Count == 0) { bySession.Remove(sessionId); return null; }
            return list;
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
                if (list.Count >= Max) return 0;
                var q = new QueuedCommand { Id = Interlocked.Increment(ref nextId), Text = t, AtUtc = Now() };
                list.Add(q);
                return q.Id;
            }
        }

        // Any session; false when the id is unknown or already sent
        public bool Cancel(int id)
        {
            lock (sync)
                foreach (var kv in bySession)
                    if (kv.Value.RemoveAll(x => x.Id == id) > 0)
                    {
                        if (kv.Value.Count == 0) bySession.Remove(kv.Key);
                        return true;
                    }
            return false;
        }

        // Hub thread, at Stop: the oldest live item, removed; null when none or off
        public string Take(string sessionId)
        {
            if (!On) return null;
            lock (sync)
            {
                var list = Live(sessionId);
                if (list == null) return null;
                var q = list[0];
                list.RemoveAt(0);
                if (list.Count == 0) bySession.Remove(sessionId);
                return q.Text;
            }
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

        // Live copy, oldest first
        public List<QueuedCommand> Items(string sessionId)
        {
            lock (sync)
            {
                var list = Live(sessionId);
                return list == null ? new List<QueuedCommand>() : new List<QueuedCommand>(list);
            }
        }

        public int Count(string sessionId)
        {
            lock (sync)
            {
                var list = Live(sessionId);
                return list == null ? 0 : list.Count;
            }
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
