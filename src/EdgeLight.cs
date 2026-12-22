using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Tepi
{
    // Progress traced along the island's edge
    partial class Island
    {
        PointF[] edgePts;
        float[] edgeLen;
        // Distance from the middle to the screen edge
        float edgeReach;
        int edgeStart;
        string edgeKey;
        int edgeSig = -1;
        DateTime celebrateUtc = DateTime.MinValue;

        bool EdgeOn { get { return settings.GetBool("edge.light", true); } }

        // 0..1 for timer, download, plan, charge; else -1
        float EdgeFraction(DateTime now)
        {
            if (!EdgeOn || expanded) return -1;
            switch (current)
            {
                case View.Timer:
                    if (!Counting) return -1;
                    double total = (timerEndUtc - timerStartUtc).TotalSeconds;
                    return total <= 0 ? -1 : Ease.Clamp01((float)(1 - Remaining().TotalSeconds / total));
                case View.Download:
                    var d = ActiveDownload();
                    return d != null && d.Percent >= 0 ? d.Percent / 100f : -1;
                case View.Activity: return ActSingle ? ActFraction() : -1;
                case View.Agent:
                    var s = BusySession();
                    return s != null && s.Plan != null && s.Plan.Count > 0 ? (float)PlanDone(s) / s.Plan.Count : -1;
                case View.Idle:
                    return hasBattery && !onAc ? -1 : hasBattery && battery < 100 ? battery / 100f : -1;
            }
            return -1;
        }

        // Clock tick: redraw once the line has moved a pixel
        bool EdgeTick()
        {
            float f = EdgeFraction(DateTime.UtcNow);
            int sig = f < 0 ? -1 : (int)(f * (edgeLen != null && edgeLen.Length > 0 ? edgeLen[edgeLen.Length - 1] : 600) * scale);
            if (sig == edgeSig) return false;
            edgeSig = sig;
            return true;
        }

        // Outline flattened once per shape
        void EdgeShape(RectangleF r, float radius, float inset)
        {
            int at = PlaceNow;
            string key = r.Width.ToString("0") + "x" + r.Height.ToString("0") + (Docked ? "d" : "f") + at + inset;
            if (key == edgeKey) return;
            edgeKey = key;
            using (var flat = ShellInner(r, radius, inset))
            {
                flat.Flatten(null, 0.3f);
                edgePts = flat.PathPoints;
            }
            if (edgePts.Length < 3) { edgePts = null; return; }
            // Far edge is one long segment: split it at the middle
            bool side = at == PlaceLeft || at == PlaceRight;
            // Top: lowest crossing; sides: the one farthest from the edge
            float sign = at == PlaceRight ? -1 : 1;
            float mid = side ? r.Y + r.Height / 2 : r.X + r.Width / 2, far = float.MinValue;
            int seg = -1;
            for (int i = 0; i < edgePts.Length; i++)
            {
                PointF a = edgePts[i], b = edgePts[(i + 1) % edgePts.Length];
                float au = side ? a.Y : a.X, bu = side ? b.Y : b.X;
                if ((au - mid) * (bu - mid) > 0 || au == bu) continue;
                float av = side ? a.X : a.Y, bv = side ? b.X : b.Y;
                float v = (av + (bv - av) * (mid - au) / (bu - au)) * (side ? sign : 1);
                if (v > far) { far = v; seg = i; }
            }
            if (seg < 0) { edgePts = null; return; }
            var list = new List<PointF>(edgePts);
            float farV = side ? far * sign : far;
            list.Insert(seg + 1, side ? new PointF(farV, mid) : new PointF(mid, farV));
            edgePts = list.ToArray();
            edgeStart = seg + 1;
            edgeLen = new float[edgePts.Length + 1];
            for (int i = 1; i <= edgePts.Length; i++)
            {
                var a = edgePts[(edgeStart + i - 1) % edgePts.Length];
                var b = edgePts[(edgeStart + i) % edgePts.Length];
                edgeLen[i] = edgeLen[i - 1] + (float)Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));
            }
            edgeReach = edgeLen[edgePts.Length] / 2;
            // Docked: light stops where the outline meets the screen edge
            for (int i = 1; Docked && i <= edgePts.Length; i++)
            {
                var q = edgePts[(edgeStart + i) % edgePts.Length];
                if (at == PlaceLeft ? q.X > r.X + 0.6f : at == PlaceRight ? q.X < r.Right - 0.6f : q.Y > r.Y + 0.6f) continue;
                edgeReach = Math.Min(edgeReach, edgeLen[i]);
                break;
            }
        }

        // Point at a distance along the loop
        PointF EdgeAt(float d, bool forward)
        {
            int n = edgePts.Length;
            float total = edgeLen[n];
            float along = forward ? d : total - d;
            int i = Array.BinarySearch(edgeLen, along);
            if (i < 0) i = ~i;
            i = Math.Max(1, Math.Min(n, i));
            float span = edgeLen[i] - edgeLen[i - 1], k = span <= 0 ? 0 : (along - edgeLen[i - 1]) / span;
            PointF a = edgePts[(edgeStart + i - 1) % n], b = edgePts[(edgeStart + i) % n];
            return new PointF(a.X + (b.X - a.X) * k, a.Y + (b.Y - a.Y) * k);
        }

        // Exact ends, corners between
        List<PointF> EdgeRun(float from, float to, bool forward)
        {
            var pts = new List<PointF>();
            if (to <= from) return pts;
            int n = edgePts.Length;
            float total = edgeLen[n];
            pts.Add(EdgeAt(from, forward));
            for (int i = 0; i <= n; i++)
            {
                float d = forward ? edgeLen[i] : total - edgeLen[n - i];
                if (d <= from) continue;
                if (d >= to) break;
                pts.Add(edgePts[(edgeStart + (forward ? i : n - i)) % n]);
            }
            pts.Add(EdgeAt(to, forward));
            return pts;
        }

        void Stroke(List<PointF> pts, Color c, float width)
        {
            if (pts.Count < 2) return;
            using (var pen = new Pen(c, width) { StartCap = LineCap.Flat, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(pen, pts.ToArray());
        }

        // Both ways from the middle
        void Glow(float from, float to, Color c, float width)
        {
            for (int way = 0; way < 2; way++) Stroke(EdgeRun(from, to, way == 0), Ink.A(c, p.Alpha), width);
        }

        // Inside the shell clip, after content
        void DrawEdgeLight(DateTime now, RectangleF r, float radius)
        {
            if (!EdgeOn) return;
            float f = EdgeFraction(now);
            double since = toast != null && toast.View == View.Notif ? (now - toast.ShownUtc).TotalSeconds / 0.9 : 9;
            bool sweep = since < 1 && !Anim.Reduced;
            if (f >= 0 || sweep)
            {
                // Glass: along the body, where it reads on any backdrop.
                // Solid: a little inside, clear of the hard clip
                bool ring = paneFrame && PaneLook.Ring && shellInner != null;
                EdgeShape(r, radius, ring ? RingInset(r.Width, r.Height) : 1.6f);
                if (edgePts != null && f >= 0)
                {
                    float to = edgeReach * f;
                    Glow(0, to, Ink.A(p.T.Accent, 0.16f), 7);
                    Glow(0, to, Ink.A(p.T.Accent, 0.9f), 2.2f);
                }
                if (edgePts != null && sweep) DrawComet((float)since);
            }
            if (!sweep && paneFrame) pane.Flare(PointF.Empty, PointF.Empty, Color.Empty, 0, System.Windows.Forms.Padding.Empty);
            DrawConfetti(now, r);
        }

        // New message: light in its app's colour runs up both sides
        void DrawComet(float t)
        {
            var brand = BrandInk(toast.Data as NotifItem);
            Color c = brand.IsEmpty ? p.T.Accent : brand;
            float head = edgeReach * Ease.OutCubic(t), strength = Math.Min(1, t / 0.1f) * (1 - t * t * t);
            if (paneFrame && GlassHost.CanLight)
            {
                float dx = frameLeft - pane.Bounds.X, dy = frameTop - pane.Bounds.Y;
                PointF a = EdgeAt(head, true), b = EdgeAt(head, false);
                int off = Docked ? (int)Math.Ceiling(5 * scale) : 0, at = PlaceNow;
                var dark = new System.Windows.Forms.Padding(at == PlaceLeft ? off : 0, OnSide ? 0 : off, at == PlaceRight ? off : 0, 0);
                pane.Flare(new PointF(a.X * scale + dx, a.Y * scale + dy), new PointF(b.X * scale + dx, b.Y * scale + dy), Color.FromArgb(c.R, c.G, c.B), strength, dark);
                return;
            }
            // No live glass: stacked runs fade the tail
            const int Steps = 12;
            for (int i = 0; i < Steps; i++) Glow(Math.Max(0, head - edgeReach * 0.5f * (Steps - i) / Steps), head, Ink.A(c, 0.2f * strength), 2.4f);
        }

        bool EdgeMoving(DateTime now)
        {
            bool sweep = EdgeOn && !Anim.Reduced && toast != null && toast.View == View.Notif && (now - toast.ShownUtc).TotalSeconds < 0.9;
            return sweep || (now - celebrateUtc).TotalSeconds < ConfettiSec;
        }

        // Keeps maximized windows below the island
        int reservedPx;

        public void ApplyReserve()
        {
            if (!IsHandleCreated) return;
            // Only a top island takes a strip
            int want = settings.GetBool("reserve.top", false) && !hiddenByUser && !OnSide ? (int)Math.Ceiling((Gap + 38 + 6) * scale) : 0;
            if (want == reservedPx && want == 0) return;
            var abd = new Native.APPBARDATA { cbSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.APPBARDATA)), hWnd = Handle, uEdge = 1 };
            abd.rc = new Native.RECT { Left = monitorPx.Left, Top = monitorPx.Top, Right = monitorPx.Right, Bottom = monitorPx.Top + want };
            // ABM_QUERYPOS then ABM_SETPOS
            Native.SHAppBarMessage(2, ref abd);
            abd.rc.Bottom = abd.rc.Top + want;
            Native.SHAppBarMessage(3, ref abd);
            reservedPx = want;
        }

        // Last task due today: a small party
        const double ConfettiSec = 1.8;

        void TaskFinished(KuliaTask task)
        {
            bool today = task.DeadlineUtc.ToLocalTime().Date == DateTime.Today;
            bool left = tasks != null && tasks.Exists(t => t != task && t.DeadlineUtc.ToLocalTime().Date == DateTime.Today);
            if (!today || left) { ShowOk('\0', Lang.T("Ditandai selesai"), task.Title, true); return; }
            var t2 = ShowToast(View.Info, 4, 3, false, true);
            if (t2 != null)
            {
                t2.Glyph = '';
                t2.Title = Lang.T("Tugas hari ini beres");
                t2.Detail = task.Title;
            }
            EyesReact(EyeMood.Happy, 0);
            if (!Anim.Reduced) celebrateUtc = DateTime.UtcNow;
            Kick();
        }

        void DrawConfetti(DateTime now, RectangleF r)
        {
            double t = (now - celebrateUtc).TotalSeconds;
            if (t >= ConfettiSec || t < 0) return;
            Color[] ink = { p.T.Accent, p.T.Text, p.T.Sub };
            float fade = 1 - Ease.Clamp01((float)((t - 1.2) / 0.6));
            for (int i = 0; i < 22; i++)
            {
                // Fixed seeds: same burst each time
                double a = i * 2.39996, speed = 60 + (i * 37 % 50);
                float x = r.X + r.Width / 2 + (float)(Math.Cos(a) * speed * t * 1.6);
                float y = r.Y + r.Height * 0.35f + (float)(Math.Sin(a) * speed * 0.5 * t - 10 * t + 120 * t * t);
                var st = g.Save();
                g.TranslateTransform(x, y);
                g.RotateTransform((float)(i * 47 + t * 360 * (i % 2 == 0 ? 1 : -1)));
                using (var b = new SolidBrush(Ink.A(ink[i % 3], fade * p.Alpha))) g.FillRectangle(b, -3f, -1.5f, 6f, 3f);
                g.Restore(st);
            }
        }
    }
}
