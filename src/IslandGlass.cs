using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Tepi
{
    // Island glass outlines, for the compositor
    partial class Island
    {
        // Alpha 1 keeps clicks, hides shadow
        static readonly Color GlassHold = Color.FromArgb(1, 0, 0, 0);
        GlassPane pane;
        // Why glass is unavailable, else null
        string paneWhy = "not checked";
        // This frame's surfaces sit on live glass
        bool paneFrame;
        // Bubble outline inset, for the edge ring
        readonly GraphicsPath dropIn = new GraphicsPath();
        bool dropOn;
        float dropAlpha;
        // Body outline of this frame
        GraphicsPath shellInner;

        public bool PaneOn { get { return paneWhy == null && !GlassHost.Broke && MaterialName != "solid"; } }
        public GlassLook PaneLook { get { return GlassLook.For(Ink.Base, LiquidLook.Island, MaterialName == "liquid", 0); } }
        // Dock, its cards, top bar
        public GlassLook DockLook { get { return GlassLook.For(Ink.Base, LiquidLook.Dock, MaterialName == "liquid", 1); } }

        void CheckPane()
        {
            string why = GlassHost.Unusable();
            if (why == paneWhy) return;
            if (why != null) Log.Write("glass off: " + why);
            paneWhy = why;
        }

        bool EnsurePane()
        {
            if (!PaneOn || islandOff) { DropPane(); return false; }
            if (pane != null && !pane.Stale) return true;
            DropPane();
            try
            {
                pane = new GlassPane(Handle, PaneBox(), PaneLook, scale);
                CaptureGuard.Exclude(pane.Handle, excluded);
                pane.Show(onScreen);
                return true;
            }
            catch (Exception ex)
            {
                DropPane();
                GlassHost.Fail(ex);
                return false;
            }
        }

        void DropPane()
        {
            if (pane == null) return;
            pane.Dispose();
            pane = null;
        }

        // Fixed box: moving windows trail glass
        Rectangle PaneBox()
        {
            var mon = monitorPx;
            int w = (int)Math.Ceiling(2 * (Math.Max(canvasHalf, BaseHalf) + Pad) * scale) + 4, h = TallPx();
            Rectangle r;
            if (!placeGlide.Settled) r = new Rectangle(mon.Left, mon.Top, mon.Width, h);
            else
                switch (PlaceNow)
                {
                    case PlaceTopLeft: r = new Rectangle(mon.Left, mon.Top, w + (int)(placeInset * scale), h); break;
                    case PlaceTopRight: r = new Rectangle(mon.Right - w - (int)(placeInset * scale), mon.Top, w + (int)(placeInset * scale), h); break;
                    case PlaceLeft: r = new Rectangle(mon.Left, mon.Top, w, mon.Height); break;
                    case PlaceRight: r = new Rectangle(mon.Right - w, mon.Top, w, mon.Height); break;
                    default: r = new Rectangle(WindowLeft(w), mon.Top, w, h); break;
                }
            return Rectangle.Intersect(r, mon);
        }

        // Ring width; thinner on slivers
        static float RingInset(float w, float h) { return Math.Min(4, Math.Min(w, h) * 0.2f); }

        // Bottom lines avoid the clear edge
        float LineFoot(float solid) { return paneFrame && PaneLook.Ring ? 7.5f : solid; }

        // Shell inset, screen edges kept
        GraphicsPath ShellInner(RectangleF r, float radius, float d)
        {
            float q = Math.Max(0, radius - d);
            if (!Docked) return Ink.Round(RectangleF.Inflate(r, -d, -d), q);
            int at = PlaceNow;
            if (at == PlaceLeft || at == PlaceRight) return Ink.SideNotch(new RectangleF(at == PlaceLeft ? r.X : r.X + d, r.Y + d, r.Width - d, r.Height - 2 * d), q, 10 + d, at == PlaceRight);
            return Ink.Notch(new RectangleF(r.X + d, r.Y, r.Width - 2 * d, r.Height - d), q, 10 + d);
        }

        // Outlines, committed with the content
        void SetPane(GraphicsPath path, float R)
        {
            pane.Place(PaneBox());
            pane.Relook(PaneLook);
            float dx = frameLeft - pane.Bounds.X, dy = frameTop - pane.Bounds.Y, a = Ease.Clamp01(opacity.Value);
            if (shellInner != null) { shellInner.Dispose(); shellInner = null; }
            pane.Front = expanded;
            pane.Begin();
            if (current != View.Prompter)
            {
                float depth = Ease.Clamp01((Math.Min(shell.Width, shell.Height) - 64) / 180);
                bool joined = dropOn && bridgeOn;
                shellInner = ShellInner(shell, R, MaterialName == "liquid" ? RingInset(shell.Width, shell.Height) : 0);
                pane.Add(path, shellInner, joined ? bridge : null, joined ? dropIn : null, scale, dx, dy, a, depth, PaneToward());
                if (dropOn && !joined) pane.Add(bridge, dropIn, null, null, scale, dx, dy, a * dropAlpha, 0);
            }
            pane.End();
        }

        // Where the outline ends up, pane pixels
        RectangleF PaneToward()
        {
            float w = Math.Max(sw.Value, sw.Target), h = Math.Max(sh.Value, sh.Target);
            var at = CanvasAt(snapPxW, w, h);
            float cx = snapPxW / scale / 2f, more = dropOn ? BubbleGap + BubbleR * 2 : 0;
            // Springs overshoot a little
            var r = RectangleF.Inflate(new RectangleF(cx - w / 2, shell.Y, w, h), more + 6 + w * 0.02f, 6 + h * 0.03f);
            return new RectangleF(r.X * scale + at.X - pane.Bounds.X, r.Y * scale + at.Y - pane.Bounds.Y, r.Width * scale, r.Height * scale);
        }

        // Clear hole over the glass, still clickable
        void HoldGlass(GraphicsPath path)
        {
            var was = g.CompositingMode;
            g.CompositingMode = CompositingMode.SourceCopy;
            g.FillPath(p.B(GlassHold), path);
            g.CompositingMode = was;
        }

        // Words fade at the moving edge
        int[] footRow = new int[0];
        const float FootBand = 18f;

        void SoftFoot(float radius)
        {
            float go = Math.Abs(sh.Target - sh.Value);
            if (sh.Settled || go < 2 || current == View.Prompter) return;
            float band = Math.Min(FootBand, 0.5f * Math.Min(go, shell.Height - 34));
            if (band < 1) return;
            double t0 = Prof.T();
            if (paneFrame) FadeRows(radius * scale, (int)Math.Round(band * scale));
            else CoverRows(band);
            Prof.Add("foot", t0);
        }

        // Glass: content alone is on the canvas
        void FadeRows(float r, int rows)
        {
            g.Flush(FlushIntention.Sync);
            int stride = surface.Width, foot = Math.Min(surface.Height, (int)Math.Ceiling(shell.Bottom * scale));
            if (footRow.Length < stride) footRow = new int[stride];
            for (int i = 0; i < rows && foot - 1 - i >= 0; i++)
            {
                // Round corners: the shadow outside stays
                float d = r - i - 0.5f, cut = d > 0 ? r - (float)Math.Sqrt(Math.Max(0, r * r - d * d)) : 0;
                int x0 = Math.Max(0, (int)Math.Ceiling(shell.X * scale + cut) + 1), n = Math.Min(stride, (int)Math.Floor(shell.Right * scale - cut) - 1) - x0;
                if (n <= 0) continue;
                float t = (i + 0.5f) / rows;
                uint k = (uint)(256 * t * t * (3 - 2 * t));
                var at = new IntPtr(surface.Bits.ToInt64() + ((long)(foot - 1 - i) * stride + x0) * 4);
                Marshal.Copy(at, footRow, 0, n);
                for (int x = 0; x < n; x++)
                {
                    uint c = (uint)footRow[x];
                    // Click-catching film stays
                    if (c >> 24 < 3) continue;
                    footRow[x] = (int)Dimmed(c, k);
                }
                Marshal.Copy(footRow, 0, at, n);
            }
        }

        // Cover colour, faster row by row
        const int WashSub = 4;
        float[] washL = new float[0], washR = new float[0];
        int[] washRow = new int[0];

        void WashRows(Bitmap wash, int left, int top, float a)
        {
            int k = (int)Math.Round(256 * Math.Min(1, a)), first = Math.Max(0, top), last = Math.Min(surface.Height, top + wash.Height), subs = (last - first) * WashSub;
            if (k <= 0 || subs <= 0) return;
            WashSpans(first, subs);
            int from = Math.Max(0, left), to = Math.Min(surface.Width, left + wash.Width);
            if (to <= from) return;
            if (washRow.Length < to - from) washRow = new int[to - from];
            g.Flush(FlushIntention.Sync);
            var bits = wash.LockBits(new Rectangle(0, 0, wash.Width, wash.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try
            {
                for (int y = first; y < last; y++)
                {
                    int sub = (y - first) * WashSub;
                    float l = float.MaxValue, r = float.MinValue, inL = 0, inR = float.MaxValue;
                    for (int i = sub; i < sub + WashSub; i++)
                    {
                        l = Math.Min(l, washL[i]);
                        r = Math.Max(r, washR[i]);
                        inL = Math.Max(inL, washL[i]);
                        inR = Math.Min(inR, washR[i]);
                    }
                    if (r <= l) continue;
                    int x0 = Math.Max(from, (int)Math.Floor(l)), x1 = Math.Min(to, (int)Math.Ceiling(r)), n = x1 - x0;
                    if (n <= 0) continue;
                    // m0 to m1 is fully covered
                    int m0 = inL >= x1 ? x1 : Math.Max(x0, (int)Math.Ceiling(inL)), m1 = inR <= m0 ? m0 : Math.Max(m0, (int)Math.Floor(Math.Min(inR, x1)));
                    var at = new IntPtr(surface.Bits.ToInt64() + ((long)y * surface.Width + x0) * 4);
                    Marshal.Copy(new IntPtr(bits.Scan0.ToInt64() + (long)(y - top) * bits.Stride + (x0 - left) * 4), washRow, 0, n);
                    for (int x = x0; x < m0; x++) washRow[x - x0] = WashEdge(washRow[x - x0], at, x, x0, sub, k);
                    for (int x = m1; x < x1; x++) washRow[x - x0] = WashEdge(washRow[x - x0], at, x, x0, sub, k);
                    if (k < 256) for (int x = m0 - x0; x < m1 - x0; x++) washRow[x] = Hold(Dimmed((uint)washRow[x], (uint)k));
                    Marshal.Copy(washRow, 0, at, n);
                }
            }
            finally { wash.UnlockBits(bits); }
        }

        // Body outline per quarter row, in pixels
        void WashSpans(int first, int subs)
        {
            if (washL.Length < subs) { washL = new float[subs]; washR = new float[subs]; }
            for (int i = 0; i < subs; i++) { washL[i] = float.MaxValue; washR[i] = float.MinValue; }
            PointF[] pts;
            using (var flat = (GraphicsPath)shellInner.Clone())
            using (var m = new Matrix(scale, 0, 0, scale, 0, 0))
            {
                flat.Flatten(m, 0.1f);
                pts = flat.PathPoints;
            }
            for (int i = 0; i < pts.Length; i++)
            {
                PointF a = pts[i], b = pts[(i + 1) % pts.Length];
                if (a.Y > b.Y) { var t = a; a = b; b = t; }
                int s0 = Math.Max(0, (int)Math.Ceiling((a.Y - first) * WashSub - 0.5f)), s1 = Math.Min(subs, (int)Math.Ceiling((b.Y - first) * WashSub - 0.5f));
                float slope = s1 > s0 ? (b.X - a.X) / (b.Y - a.Y) : 0;
                for (int s = s0; s < s1; s++)
                {
                    float x = a.X + ((s + 0.5f) / WashSub + first - a.Y) * slope;
                    if (x < washL[s]) washL[s] = x;
                    if (x > washR[s]) washR[s] = x;
                }
            }
        }

        // Partly covered pixel over what is there
        int WashEdge(int src, IntPtr row, int x, int x0, int sub, int k)
        {
            float cover = 0;
            for (int i = sub; i < sub + WashSub; i++) cover += Math.Max(0, Math.Min(x + 1, washR[i]) - Math.Max(x, washL[i]));
            uint c = Dimmed((uint)src, (uint)(k * Math.Min(1, cover / WashSub)));
            return Hold(c + Dimmed((uint)Marshal.ReadInt32(row, (x - x0) * 4), 256 - ((c >> 24) + (c >> 31))));
        }

        // Premultiplied pixel times k/256
        static uint Dimmed(uint c, uint k) { return ((c & 0x00FF00FF) * k >> 8 & 0x00FF00FF) | ((c >> 8 & 0x00FF00FF) * k & 0xFF00FF00); }

        // Never fully clear: clicks stay here
        static int Hold(uint c) { return c >> 24 == 0 ? 0x01000000 : (int)c; }

        // Solid look: its own colour closes over
        void CoverRows(float band)
        {
            var bg = p.T.Bg;
            var r = new RectangleF(shell.X + 1, shell.Bottom - band - 1, shell.Width - 2, band);
            using (var b = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), Color.FromArgb(0, bg), bg, LinearGradientMode.Vertical)) g.FillRectangle(b, r);
        }

        // Inverted card: nearly solid paint
        void FillOver(GraphicsPath path, RectangleF bounds, Tone tone)
        {
            bool light = tone.Bg.R > 128;
            g.FillPath(p.B(Ink.A(tone.Bg, 0.92f)), path);
            InnerLight(bounds, light);
            DrawRim(path, bounds, light, false);
        }

        // Pointer light, no extra frame
        void PaneLight()
        {
            if (pane == null || !LiquidLook.CursorOn || Anim.Reduced) return;
            pane.Light(new PointF(frameLeft + mouse.X * scale - pane.Bounds.X, frameTop + mouse.Y * scale - pane.Bounds.Y));
        }

        // DWM restarted: visuals from before are gone
        void OnDwmBack()
        {
            GlassHost.Renew();
            GlassCameOrWent();
        }

        // Raised mid-frame, so answered after it
        void OnGlassFailed()
        {
            if (IsHandleCreated) BeginInvoke(new Action(GlassCameOrWent));
        }

        // Same answer: nothing is redrawn
        void RecheckGlass() { if (GlassHost.Unusable() != paneWhy) GlassCameOrWent(); }

        // Every surface picks its look again
        void GlassCameOrWent()
        {
            if (IsDisposed) return;
            ApplyGlass();
            if (dockWin != null) dockWin.Changed();
            if (LyricLook == "live" || LyricLook == "kaca") RemakeLyricWin();
        }
    }
}
