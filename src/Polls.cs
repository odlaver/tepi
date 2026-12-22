using System;

namespace Tepi
{
    // One timer behind the short polls
    partial class Island
    {
        const int KeyPollMs = 50, LockPollMs = 120, LockHoldMs = 600;
        SlackTimer polls;
        bool keyPoll, lockPoll;
        int lockTick;

        void PollKey(bool on)
        {
            keyPoll = on;
            SyncPolls();
        }

        void PollLocks(bool on)
        {
            lockPoll = on;
            SyncPolls();
        }

        // Runs only while one needs it
        void SyncPolls()
        {
            if (!keyPoll && !lockPoll) { if (polls != null) polls.Stop(); return; }
            if (polls == null)
            {
                polls = new SlackTimer();
                polls.Tick += delegate { Poll(); };
            }
            polls.Slack = keyPoll ? 0 : 40;
            polls.Interval = keyPoll ? KeyPollMs : LockPollMs;
            polls.Start();
        }

        void Poll()
        {
            if (keyPoll) WatchKey();
            if (!lockPoll) return;
            int since = Environment.TickCount - lockTick;
            // Waits out motion, but not for long
            if (since < LockPollMs - 20 || (DrawGate.Moving && since < LockHoldMs)) return;
            lockTick = Environment.TickCount;
            ReadLocks();
        }
    }
}
