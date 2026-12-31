using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace Tepi
{
    // Agent sessions across restarts (sessions.json in the Tepi folder) and Claude Code
    // sessions that started before Tepi (agent.discover, read-only, local only).
    // Approvals, held Stops and the phone queue are never stored: after a restart the agent
    // has already gone back to its terminal.
    partial class Island
    {
        readonly Dictionary<string, DateTime> endedIds = new Dictionary<string, DateTime>();
        bool storeDirty;
        DateTime storeDirtyUtc, nextLifeUtc;
        string storedJson;
        int storeSeq;
        readonly object storeLock = new object();

        static string SessionsPath { get { return Path.Combine(Settings.Dir, SessionStore.FileName); } }

        bool DiscoverOn { get { return settings.GetBool("agent.discover", true); } }

        // Before the hub starts: restored sessions keep their phone handles
        void RestoreSessions()
        {
            List<SessionRecord> list;
            try { list = SessionStore.Load(SessionsPath, DateTime.UtcNow, endedIds); }
            catch (Exception ex) { Log.Write("sessions restore: " + ex.Message); list = new List<SessionRecord>(); }
            int max = 0;
            foreach (var r in list) max = Math.Max(max, r.Handle);
            AgentSession.Reserve(max);
            foreach (var r in list) AdoptSession(r, true);
            // Expired entries leave the file at the next write
            storedJson = null;
            MarkSessions();
            if (DiscoverOn && !Settings.TestMode) DiscoverSessions();
        }

        // Off the UI thread: profile folders can hold thousands of transcripts
        void DiscoverSessions()
        {
            var skip = new HashSet<string>(sessions.Keys);
            foreach (var id in endedIds.Keys) skip.Add(id);
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<SessionRecord> found;
                try { found = SessionStore.Discover(HookSetup.Profiles(), DateTime.UtcNow, skip); }
                catch (Exception ex) { Log.Write("discover: " + ex.Message); return; }
                if (found.Count == 0) return;
                Post(() =>
                {
                    int n = 0;
                    foreach (var r in found) if (AdoptSession(r, false)) n++;
                    if (n == 0) return;
                    MarkSessions();
                    PublishPhone();
                    AgentKick();
                });
            });
        }

        // false when the session is already known or ended
        bool AdoptSession(SessionRecord r, bool keepHandle)
        {
            if (sessions.ContainsKey(r.Id) || endedIds.ContainsKey(r.Id)) return false;
            var s = new AgentSession
            {
                Id = r.Id, Agent = r.Agent, Cwd = r.Cwd, Project = r.Project, Profile = r.Profile, Transcript = r.Transcript, Activity = r.Activity,
                StartedUtc = r.StartedUtc, LastUtc = r.LastUtc, State = AgentState.Ready, Dormant = true
            };
            if (keepHandle && r.Handle > 0)
            {
                bool taken = false;
                foreach (var x in sessions.Values) taken |= x.Handle == r.Handle;
                if (!taken) s.Handle = r.Handle;
            }
            sessions[r.Id] = s;
            return true;
        }

        void MarkSessions()
        {
            if (storeDirty) return;
            storeDirty = true;
            storeDirtyUtc = DateTime.UtcNow;
        }

        string SessionsJson(DateTime now)
        {
            var cut = now.AddHours(-SessionStore.KeepHours);
            var ended = new List<string>();
            foreach (var kv in endedIds) if (kv.Value <= cut) ended.Add(kv.Key);
            foreach (var id in ended) endedIds.Remove(id);
            var list = new List<SessionRecord>();
            foreach (var s in SortedByLast())
                if (s.State != AgentState.Ended && s.Id.Length > 0)
                    list.Add(new SessionRecord { Agent = s.Agent, Id = s.Id, Cwd = s.Cwd, Project = s.Project, Profile = s.Profile, Transcript = s.Transcript,
                        Activity = s.Dormant ? s.Activity : SessionStore.SafeActivity(s.Tool, AgentLine(s) ?? ""), LastUtc = s.LastUtc, StartedUtc = s.StartedUtc, Handle = s.Handle });
            return SessionStore.Encode(list, endedIds);
        }

        List<AgentSession> SortedByLast()
        {
            var list = new List<AgentSession>(sessions.Values);
            list.Sort((a, b) => b.LastUtc.CompareTo(a.LastUtc));
            return list;
        }

        // Every second from LifeTick: liveness every 30 s, then the debounced write (~1 s)
        bool KeepTick(DateTime now)
        {
            bool redraw = false;
            // Tour samples are lent in only while drawing; never store them
            if (sampleIn) return false;
            if (now >= nextLifeUtc)
            {
                nextLifeUtc = now.AddSeconds(30);
                List<string> gone = null;
                foreach (var s in sessions.Values)
                {
                    if (!s.Dormant) continue;
                    var last = s.LastUtc;
                    var life = SessionStore.Check(s.Transcript, ref last);
                    if (life == SessionStore.Life.Newer) { s.LastUtc = last; MarkSessions(); }
                    if (life == SessionStore.Life.Gone || (now - s.LastUtc).TotalHours > SessionStore.KeepHours)
                    {
                        if (gone == null) gone = new List<string>();
                        gone.Add(s.Id);
                    }
                }
                if (gone != null)
                {
                    foreach (var id in gone) { sessions.Remove(id); agentQueue.Clear(id); }
                    MarkSessions();
                    PublishPhone();
                    redraw = true;
                }
            }
            if (storeDirty && (now - storeDirtyUtc).TotalSeconds >= 1) WriteSessions(false);
            return redraw;
        }

        void WriteSessions(bool now)
        {
            if (sampleIn) return;
            storeDirty = false;
            string json;
            try { json = SessionsJson(DateTime.UtcNow); }
            catch (Exception ex) { Log.Write("sessions: " + ex.Message); return; }
            if (json == storedJson) return;
            storedJson = json;
            int seq = Interlocked.Increment(ref storeSeq);
            string path = SessionsPath;
            WaitCallback write = delegate
            {
                // A newer snapshot already went out: skip this one
                lock (storeLock) if (seq == Volatile.Read(ref storeSeq)) SessionStore.Save(path, json);
            };
            if (now) write(null);
            else ThreadPool.QueueUserWorkItem(write);
        }

        // At exit
        void SaveSessionsNow()
        {
            try { WriteSessions(true); }
            catch (Exception ex) { Log.Write("sessions exit: " + ex.Message); }
        }

        internal void SetDiscover(bool on)
        {
            settings.Set("agent.discover", on);
            settings.Save();
            if (on && !Settings.TestMode) DiscoverSessions();
        }

        // Phone state: restored sessions read "idle" (both phone apps show "diam")
        static string PhoneState(AgentSession s)
        {
            return s.Dormant && s.State == AgentState.Ready ? "idle" : s.State.ToString().ToLowerInvariant();
        }

        static string PhoneActivity(AgentSession s)
        {
            return s.Dormant && s.State == AgentState.Ready ? Lang.T("diam — dikirim saat sesi dipakai lagi") : Fmt.OneLine(s.Activity, 160);
        }
    }
}
