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
        // Baked glass for one screen area: clear for icons, guarded for text
        sealed class DockPlate
        {
            public Bitmap Image, Text;
            public Rectangle Rect;
            // Backdrop brightness, 0 to 1
            public float Lum = -1;
            // Worst grey per plate; -1 unknown
            public int Worst = -1, ImageWorst = -1;
            // Worst grey per cell along the plate
            public int[] Along, ImageAlong;
            public int AlongFrom, AlongPx, AlongPad;

            // Worst grey under a screen span
            public int WorstIn(int from, int to, bool text)
            {
                var a = text ? Along : ImageAlong;
                int whole = text ? Worst : ImageWorst;
                if (a == null || AlongPx <= 0 || whole < 0) return whole;
                int n = a.Length;
                int i0 = (int)((long)(from - AlongPad - AlongFrom) * n / AlongPx) - 1, i1 = (int)((long)(to + AlongPad - AlongFrom) * n / AlongPx) + 1;
                i0 = Math.Max(0, i0);
                i1 = Math.Min(n - 1, i1);
                if (i0 > i1) return whole;
                bool bright = GlassInk.BrightInk;
                int w = a[i0];
                for (int i = i0 + 1; i <= i1; i++) if (bright ? a[i] > w : a[i] < w) w = a[i];
                return w;
            }

            public void Dispose()
            {
                if (Text != null && Text != Image) Text.Dispose();
                if (Image != null) Image.Dispose();
            }
        }

        // Reads the screen behind the dock and its cards off the UI thread
        sealed class DockFrost
        {
            // Pilot: a fixed picture instead of the user's screen
            public static Func<Rectangle, Bitmap> Backdrop { get; set; }

            sealed class Job
            {
                public Rectangle Rect;
                public Color Bg;
                public bool Light, Liquid;
                public int Div, ShapeTick, Gen;
                public GlassShape Shape;
                public float Scale;

                public bool SameLook(Job o) { return o != null && Rect == o.Rect && Bg == o.Bg && Liquid == o.Liquid && Light == o.Light && Gen == o.Gen; }
            }

            readonly Action<DockPlate> deliver;
            readonly AutoResetEvent wake = new AutoResetEvent(false);
            Thread thread;
            volatile bool run;
            Job job;
            int nudged;

            // Liquid: icon veil, text plate, margin, cut
            public float ImageVeil = 0.55f;
            public bool TextPlate = true, Cut;
            public int Pad;
            // Battery saver: capture less often
            public static volatile bool Slow;

            public DockFrost(Action<DockPlate> deliver) { this.deliver = deliver; }

            public void Start()
            {
                if (thread != null) return;
                run = true;
                int mine = ++epoch;
                thread = new Thread(Prof.Wrap(() => Loop(mine))) { IsBackground = true, Name = "dock frost", Priority = ThreadPriority.BelowNormal };
                thread.Start();
            }

            public void Stop()
            {
                run = false;
                epoch++;
                wake.Set();
                thread = null;
            }

            public void Request(Rectangle rect, Color bg, bool light, bool liquid) { Request(rect, bg, light, liquid, null, 1); }

            // Outline in plate px; null: whole plate
            public void Request(Rectangle rect, Color bg, bool light, bool liquid, GlassShape shape, float scale)
            {
                var j = new Job { Rect = rect, Bg = bg, Light = light, Liquid = liquid, Div = liquid ? LiquidLook.CaptureDiv(4, rect.Width, rect.Height, scale) : 5, Shape = liquid ? shape : null, Scale = scale, ShapeTick = Environment.TickCount, Gen = LiquidLook.Gen };
                var last = Volatile.Read(ref job);
                if (last != null && GlassShape.Same(last.Shape, j.Shape)) j.ShapeTick = last.ShapeTick;
                Volatile.Write(ref job, j);
                if (!j.SameLook(last) || j.ShapeTick != last.ShapeTick) wake.Set();
            }

            // Windows moved: look again once they settle
            public void Nudge()
            {
                LiquidLook.Busy();
                Interlocked.Exchange(ref nudged, 1);
                wake.Set();
            }

            // Restart leaves the old loop behind
            int epoch;

            void Loop(int mine)
            {
                Bitmap tiny = null;
                byte[] sig = null, cur = null, work = null;
                Job last = null;
                int wait = 250, still = 0, moving = 0, capTick = 0;
                while (run && mine == Volatile.Read(ref epoch))
                {
                    wake.WaitOne(wait);
                    var j = Volatile.Read(ref job);
                    if (!run || j == null || j.Rect.Width < 8 || j.Rect.Height < 8) { wait = 1000; continue; }
                    if (Interlocked.Exchange(ref nudged, 0) != 0) { still = 0; moving = 0; }
                    bool same = j.SameLook(last), reshaped = same && !GlassShape.Same(last.Shape, j.Shape);
                    // Outline moving: wait to settle
                    int settled = Environment.TickCount - j.ShapeTick;
                    if (reshaped && settled < 180) { wait = 180 - settled; continue; }
                    // Motion on screen: capture once it rests
                    int hold = last == null || (reshaped && sig != null) ? 0 : LiquidLook.Hold(Environment.TickCount - capTick);
                    if (hold > 0) { wait = hold; continue; }
                    try
                    {
                        var cap = j.Liquid ? Room(j.Rect, Pad) : j.Rect;
                        int tw = Math.Max(4, cap.Width / j.Div), th = Math.Max(4, cap.Height / j.Div);
                        if (tiny == null || tiny.Width != tw || tiny.Height != th)
                        {
                            if (tiny != null) tiny.Dispose();
                            tiny = new Bitmap(tw, th, PixelFormat.Format32bppRgb);
                            sig = null;
                        }
                        int stride = tw * 4, len = stride * th;
                        // New outline only: reuse capture
                        if (!reshaped || sig == null)
                        {
                            Capture(tiny, cap);
                            capTick = Environment.TickCount;
                            var data = tiny.LockBits(new Rectangle(0, 0, tw, th), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
                            stride = data.Stride;
                            len = stride * th;
                            if (cur == null || cur.Length != len) cur = new byte[len];
                            Marshal.Copy(data.Scan0, cur, 0, len);
                            tiny.UnlockBits(data);
                            // Same backdrop: keep the glass, look less often
                            if (same && sig != null && (j.Liquid ? LiquidLook.Similar(cur, sig, stride, tw, th, j.Div) : Similar(cur, sig)))
                            {
                                still++;
                                moving = 0;
                                wait = Math.Min(Slow ? 6000 : 3000, (Slow ? 500 : 250) << Math.Min(4, still));
                                continue;
                            }
                            var swap = sig;
                            sig = cur;
                            cur = swap;
                        }
                        still = 0;
                        wait = LiquidLook.MoveWait(moving++, Slow);
                        var pl = new DockPlate { Rect = j.Rect };
                        if (work == null || work.Length != len) work = new byte[len];
                        if (j.Liquid)
                        {
                            int w = j.Rect.Width, h = j.Rect.Height, ox = j.Rect.X - cap.X, oy = j.Rect.Y - cap.Y;
                            var shape = j.Shape ?? GlassShape.Round(new RectangleF(0, 0, w, h), 0);
                            pl.Image = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
                            pl.Lum = LiquidLook.Render(sig, stride, tw, th, w, h, ox, oy, cap.Width, cap.Height, j.Bg, j.Light, ImageVeil, shape, j.Scale, Cut, pl.Image);
                            pl.ImageWorst = pl.Worst = LiquidLook.LastWorst;
                            pl.ImageAlong = pl.Along = LiquidLook.LastAlong;
                            if (TextPlate)
                            {
                                pl.Text = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
                                LiquidLook.Render(sig, stride, tw, th, w, h, ox, oy, cap.Width, cap.Height, j.Bg, j.Light, 1.25f, shape, j.Scale, Cut, pl.Text);
                                pl.Worst = LiquidLook.LastWorst;
                                pl.Along = LiquidLook.LastAlong;
                            }
                            else pl.Text = pl.Image;
                        }
                        else
                        {
                            Buffer.BlockCopy(sig, 0, work, 0, len);
                            var along = GlassInk.ExtremeAlong(sig, stride, tw, th);
                            int ex = along[0];
                            bool bright = GlassInk.BrightInk;
                            foreach (int e in along) if (bright ? e > ex : e < ex) ex = e;
                            float tint = Math.Max(BaseTint, GlassInk.Veil(ex));
                            pl.Worst = pl.ImageWorst = GlassInk.After(ex, tint);
                            for (int k = 0; k < along.Length; k++) along[k] = GlassInk.After(along[k], tint);
                            pl.Along = pl.ImageAlong = along;
                            pl.Image = pl.Text = Upscale(tiny, work, j, tint);
                        }
                        bool tall = th > tw;
                        pl.AlongFrom = tall ? cap.Y : cap.X;
                        pl.AlongPx = tall ? cap.Height : cap.Width;
                        pl.AlongPad = j.Liquid ? Pad : 0;
                        last = j;
                        deliver(pl);
                    }
                    catch (Exception ex) { Log.Write("dock frost: " + ex.Message); wait = 2000; }
                }
                if (tiny != null) tiny.Dispose();
            }

            // Capture margin, inside the screen
            static Rectangle Room(Rectangle r, int pad)
            {
                if (pad <= 0) return r;
                var big = Rectangle.Inflate(r, pad, pad);
                if (Backdrop != null) return big;
                var all = Rectangle.Intersect(big, System.Windows.Forms.SystemInformation.VirtualScreen);
                return all.IsEmpty ? r : Rectangle.Union(all, r);
            }

            static Bitmap Upscale(Bitmap tiny, byte[] px, Job j, float tint)
            {
                var data = tiny.LockBits(new Rectangle(0, 0, tiny.Width, tiny.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
                Marshal.Copy(px, 0, data.Scan0, Math.Min(px.Length, data.Stride * tiny.Height));
                tiny.UnlockBits(data);
                var img = new Bitmap(j.Rect.Width, j.Rect.Height, PixelFormat.Format32bppPArgb);
                using (var pg = Graphics.FromImage(img))
                {
                    pg.CompositingMode = CompositingMode.SourceCopy;
                    pg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    pg.PixelOffsetMode = PixelOffsetMode.Half;
                    float f = j.Div / 2f;
                    pg.DrawImage(tiny, new RectangleF(-f, -f, j.Rect.Width + f * 2, j.Rect.Height + f * 2));
                    pg.CompositingMode = CompositingMode.SourceOver;
                    if (!j.Liquid) using (var tb = new SolidBrush(Ink.A(j.Bg, tint))) pg.FillRectangle(tb, 0, 0, j.Rect.Width, j.Rect.Height);
                }
                return img;
            }

            internal static void Capture(Bitmap tiny, Rectangle r)
            {
                var hook = Backdrop;
                using (var tg = Graphics.FromImage(tiny))
                {
                    if (hook != null)
                    {
                        using (var b = hook(r))
                        {
                            tg.InterpolationMode = InterpolationMode.HighQualityBilinear;
                            tg.DrawImage(b, new Rectangle(0, 0, tiny.Width, tiny.Height));
                        }
                        return;
                    }
                    IntPtr hdc = tg.GetHdc(), screen = Native.GetDC(IntPtr.Zero);
                    Native.SetStretchBltMode(hdc, 4);
                    Native.SetBrushOrgEx(hdc, 0, 0, IntPtr.Zero);
                    Native.StretchBlt(hdc, 0, 0, tiny.Width, tiny.Height, screen, r.X, r.Y, r.Width, r.Height, 0x00CC0020);
                    Native.ReleaseDC(IntPtr.Zero, screen);
                    tg.ReleaseHdc(hdc);
                }
            }
        }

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
