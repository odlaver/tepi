using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tepi
{
    // Timer Windows may hold back by Slack ms to batch wakes
    sealed class SlackTimer : IDisposable
    {
        [DllImport("user32.dll")] static extern IntPtr SetCoalescableTimer(IntPtr h, IntPtr id, uint ms, IntPtr fn, uint slack);
        [DllImport("user32.dll")] static extern IntPtr SetTimer(IntPtr h, IntPtr id, uint ms, IntPtr fn);
        [DllImport("user32.dll")] static extern bool KillTimer(IntPtr h, IntPtr id);

        static Sink sink;
        static int nextId = 1;
        static bool noCoalesce;
        readonly int id = nextId++;
        int interval = 100;
        bool on;

        // -1: a quarter of short polls, none under 90 ms
        public int Slack = -1;
        public event EventHandler Tick;

        public int Interval
        {
            get { return interval; }
            set
            {
                value = Math.Max(1, value);
                if (value == interval) return;
                interval = value;
                if (on) Arm();
            }
        }

        public bool Enabled
        {
            get { return on; }
            set { if (value) Start(); else Stop(); }
        }

        public void Start()
        {
            if (on) return;
            on = true;
            Arm();
        }

        public void Stop()
        {
            if (!on) return;
            on = false;
            if (sink != null) { KillTimer(sink.Handle, (IntPtr)id); sink.Live.Remove(id); }
        }

        public void Dispose() { Stop(); }

        int SlackMs()
        {
            if (Slack >= 0) return Slack;
            return interval < 90 ? 0 : Math.Min(30, interval / 4);
        }

        void Arm()
        {
            if (sink == null) sink = new Sink();
            sink.Live[id] = this;
            int slack = SlackMs();
            if (slack > 0 && !noCoalesce)
            {
                try
                {
                    if (SetCoalescableTimer(sink.Handle, (IntPtr)id, (uint)interval, IntPtr.Zero, (uint)slack) != IntPtr.Zero) return;
                }
                catch (EntryPointNotFoundException) { noCoalesce = true; }
            }
            SetTimer(sink.Handle, (IntPtr)id, (uint)interval, IntPtr.Zero);
        }

        // Message-only window for every slack timer
        sealed class Sink : NativeWindow
        {
            public readonly Dictionary<int, SlackTimer> Live = new Dictionary<int, SlackTimer>();

            public Sink() { CreateHandle(new CreateParams { Parent = new IntPtr(-3) }); }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x113)
                {
                    SlackTimer t;
                    if (Live.TryGetValue((int)m.WParam.ToInt64(), out t) && t.on)
                    {
                        var h = t.Tick;
                        if (h != null) h(t, EventArgs.Empty);
                    }
                    return;
                }
                base.WndProc(ref m);
            }
        }
    }

    // Windows efficiency mode, where the OS has it
    static class Eco
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Throttle { public uint Version, Control, State; }

        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentThread();
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] static extern bool SetThreadInformation(IntPtr h, int cls, ref Throttle info, int size);
        [DllImport("kernel32.dll")] static extern bool SetProcessInformation(IntPtr h, int cls, ref Throttle info, int size);

        static bool missing;

        // Background thread: run slow and cool
        public static void ThisThread() { Set(true); }

        // Pool work: throttled while it runs, then back to default
        public static System.Threading.WaitCallback Pool(System.Threading.WaitCallback work)
        {
            return delegate (object state)
            {
                Set(true);
                try { work(state); }
                finally { Set(false); }
            };
        }

        static void Set(bool on)
        {
            if (missing) return;
            var t = new Throttle { Version = 1, Control = on ? 1u : 0u, State = on ? 1u : 0u };
            try { SetThreadInformation(GetCurrentThread(), 3, ref t, Marshal.SizeOf(typeof(Throttle))); }
            catch (EntryPointNotFoundException) { missing = true; }
        }

        // Whole process; off hands control back to Windows
        public static void Process(bool on)
        {
            if (missing) return;
            var t = new Throttle { Version = 1, Control = on ? 1u : 0u, State = on ? 1u : 0u };
            try { SetProcessInformation(GetCurrentProcess(), 4, ref t, Marshal.SizeOf(typeof(Throttle))); }
            catch (EntryPointNotFoundException) { missing = true; }
        }
    }

    // Battery, saver and efficiency mode
    partial class Island
    {
        bool saverOn, powerLow, ecoOn;
        IntPtr powerSaverRg;

        // power.follow: battery or saver slows decoration
        internal bool PowerLow { get { return powerLow; } }

        void FollowPower()
        {
            bool follow = settings.GetBool("power.follow", true);
            if (follow && powerSaverRg == IntPtr.Zero && IsHandleCreated) powerSaverRg = PowerNotice(SaverGuid);
            else if (!follow && powerSaverRg != IntPtr.Zero)
            {
                Native.UnregisterPowerSettingNotification(powerSaverRg);
                powerSaverRg = IntPtr.Zero;
            }
            bool low = follow && ((hasBattery && !onAc) || saverOn);
            if (low == powerLow) return;
            powerLow = low;
            Spectrum.SlowFft = low;
            Kick();
        }

        // Saver notice, seen before glass takes it
        void SaverSeen(Guid setting, IntPtr data)
        {
            if (setting != SaverGuid) return;
            saverOn = Marshal.ReadInt32(data, 20) != 0;
            FollowPower();
        }

        // power.eco: process throttled while locked or screen off
        void EcoDormant()
        {
            bool want = dormant && settings.GetBool("power.eco", false);
            if (want == ecoOn) return;
            ecoOn = want;
            Eco.Process(want);
        }
    }
}
