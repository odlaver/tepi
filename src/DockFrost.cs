using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;

namespace Tepi
{
    partial class Island
    {
        // Timer look-alike on the vsync pacer
        sealed class PacedTimer
        {
            static readonly int Msg = Taskbar.RegisterWindowMessage("TepiPacedTick");
            static Sink sink;
            static readonly System.Collections.Generic.List<PacedTimer> live = new System.Collections.Generic.List<PacedTimer>();

            public event EventHandler Tick;
            public bool Enabled { get; private set; }

            public void Start()
            {
                Enabled = true;
                if (!live.Contains(this)) live.Add(this);
                if (sink == null) sink = new Sink();
                sink.Pacer.Want();
            }

            public void Stop() { Enabled = false; }

            public void Dispose() { Stop(); }

            static void Fire()
            {
                try
                {
                    foreach (var t in live.ToArray())
                    {
                        var h = t.Tick;
                        if (t.Enabled && h != null) h(t, EventArgs.Empty);
                    }
                }
                finally
                {
                    live.RemoveAll(t => !t.Enabled);
                    sink.Pacer.Done(live.Count > 0);
                }
            }

            // Message-only window the pacer posts to
            sealed class Sink : System.Windows.Forms.NativeWindow
            {
                public readonly DockPacer Pacer;

                public Sink()
                {
                    CreateHandle(new System.Windows.Forms.CreateParams { Parent = new IntPtr(-3) });
                    Pacer = new DockPacer(Handle, Msg);
                }

                protected override void WndProc(ref System.Windows.Forms.Message m)
                {
                    if (m.Msg == Msg) { Fire(); return; }
                    base.WndProc(ref m);
                }
            }
        }

        // One frame per vsync, at most ~60 a second, only while asked
        sealed class DockPacer
        {
            [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

            readonly IntPtr hwnd;
            readonly int msg;
            readonly AutoResetEvent wake = new AutoResetEvent(false);
            volatile bool run = true, want;
            int posted;

            public DockPacer(IntPtr hwnd, int msg)
            {
                this.hwnd = hwnd;
                this.msg = msg;
                new Thread(Prof.Wrap(Loop)) { IsBackground = true, Name = "dock frames" }.Start();
            }

            // True when frames were idle until now
            public bool Want()
            {
                bool idle = !want;
                want = true;
                wake.Set();
                return idle;
            }

            public void Done(bool more)
            {
                if (!more) want = false;
                Interlocked.Exchange(ref posted, 0);
            }

            public void Stop()
            {
                run = false;
                wake.Set();
            }

            void Loop()
            {
                var sw = Stopwatch.StartNew();
                double last = -100;
                while (run)
                {
                    if (!want) { wake.WaitOne(); continue; }
                    if (Native.DwmFlush() != 0) Thread.Sleep(15);
                    double now = sw.Elapsed.TotalMilliseconds;
                    if (now - last < 12) continue;
                    if (Interlocked.CompareExchange(ref posted, 1, 0) != 0) continue;
                    last = now;
                    if (!PostMessage(hwnd, msg, IntPtr.Zero, IntPtr.Zero)) Interlocked.Exchange(ref posted, 0);
                }
            }
        }
    }
}
