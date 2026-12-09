using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Tepi
{
    // Glass outline in plate px, chained pieces
    sealed class GlassShape
    {
        public RectangleF Box;
        public float Radius;
        // Attached edge: 0 none, 1-4 top/left/right/bottom
        public int Neck;
        public float Shoulder;
        public GlassShape Next;

        // No edge inside any plate: plain glass body
        public static readonly GlassShape Flat = new GlassShape { Box = RectangleF.FromLTRB(-30000, -30000, 60000, 60000) };

        public static GlassShape Round(RectangleF box, float radius) { return new GlassShape { Box = box, Radius = Math.Max(0, radius) }; }

        public static GlassShape Pill(RectangleF box) { return Round(box, Math.Min(box.Width, box.Height) / 2); }

        public static GlassShape Notch(RectangleF box, float radius, float shoulder, int edge)
        {
            return new GlassShape { Box = box, Radius = Math.Max(0, radius), Neck = edge, Shoulder = shoulder };
        }

        // Another piece, same plate
        public GlassShape Join(GlassShape more)
        {
            var s = this;
            while (s.Next != null) s = s.Next;
            s.Next = more;
            return this;
        }

        public GlassShape Moved(float dx, float dy)
        {
            var c = new GlassShape { Box = new RectangleF(Box.X + dx, Box.Y + dy, Box.Width, Box.Height), Radius = Radius, Neck = Neck, Shoulder = Shoulder };
            if (Next != null) c.Next = Next.Moved(dx, dy);
            return c;
        }

        public GlassShape Scaled(float k)
        {
            var c = new GlassShape { Box = new RectangleF(Box.X * k, Box.Y * k, Box.Width * k, Box.Height * k), Radius = Radius * k, Neck = Neck, Shoulder = Shoulder * k };
            if (Next != null) c.Next = Next.Scaled(k);
            return c;
        }

        public static bool Same(GlassShape a, GlassShape b)
        {
            for (; a != null && b != null; a = a.Next, b = b.Next)
                if (a.Neck != b.Neck || Near(a.Box.X, b.Box.X) || Near(a.Box.Y, b.Box.Y) || Near(a.Box.Width, b.Box.Width) || Near(a.Box.Height, b.Box.Height) ||
                    Near(a.Radius, b.Radius) || Near(a.Shoulder, b.Shoulder)) return false;
            return a == null && b == null;
        }

        static bool Near(float a, float b) { return Math.Abs(a - b) > 0.3f; }
    }

    // Liquid glass: lens, rim light, veil
    static class LiquidLook
    {
        // 0 clear, 1 balanced, 2 dense
        public static volatile int Clarity = 1;
        // Bumped on look change: plates redo
        public static volatile int Gen;
        // Rim light follows the pointer
        public static bool CursorOn;

        public static void SetClarity(string name)
        {
            int c = name == "bening" ? 0 : name == "pekat" ? 2 : 1;
            if (c == Clarity) return;
            Clarity = c;
            Gen++;
        }

        [ThreadStatic] static PathGradientBrush glow;
        [ThreadStatic] static Pen glowPen;

        // Pointer light on the rim
        public static void CursorGlow(Graphics g, GraphicsPath path, PointF at, float reach, bool light)
        {
            if (glow == null)
            {
                using (var e = new GraphicsPath())
                {
                    e.AddEllipse(-1, -1, 2, 2);
                    glow = new PathGradientBrush(e) { SurroundColors = new[] { Color.FromArgb(0, 255, 255, 255) } };
                }
                glowPen = new Pen(Color.White, 2f);
            }
            var st = g.Save();
            g.SetClip(path, CombineMode.Intersect);
            glow.ResetTransform();
            glow.TranslateTransform(at.X, at.Y);
            glow.ScaleTransform(reach, reach);
            // Faint sheen inside, then the lit rim
            glow.CenterColor = Color.FromArgb(light ? 40 : 26, 255, 255, 255);
            g.FillEllipse(glow, at.X - reach, at.Y - reach, reach * 2, reach * 2);
            glow.CenterColor = Color.FromArgb(light ? 230 : 200, 255, 255, 255);
            glowPen.Brush = glow;
            g.DrawPath(glowPen, path);
            g.Restore(st);
        }

        [ThreadStatic] static byte[] soft, tmp, shade, shadeTmp, seen, seenShade;
        [ThreadStatic] static int seenKey;
        [ThreadStatic] static float seenMean;

        static bool Same(byte[] a, byte[] b, int len)
        {
            for (int i = 0; i < len; i++) if (a[i] != b[i]) return false;
            return true;
        }
        [ThreadStatic] static int[] row, vrow;

        // Bevel cap; pills: 45% half height
        const float Bevel = 28f;

        // Capture margin for edge blur
        public static int Reach(float scale) { return (int)Math.Ceiling(4 * scale) + 2; }

        // Capture divisor: small control glass reads finer
        public static int CaptureDiv(int usual, int w, int h, float scale)
        {
            int c = Clarity;
            if (c == 2) return usual;
            bool control = Math.Min(w, h) < 80 * scale && Math.Max(w, h) < 600 * scale;
            return c == 0 || control ? 2 : 3;
        }

        static int busyTick;

        // Something on screen is moving now
        public static void Busy() { busyTick = Environment.TickCount; }

        // Ms to put off a capture; 0: go
        public static int Hold(int sinceCapture)
        {
            int quiet = Environment.TickCount - busyTick;
            return quiet >= 220 || quiet < 0 || sinceCapture > 1000 ? 0 : 220 - quiet;
        }

        // Steady motion behind: look less often
        public static int MoveWait(int moving, bool slow)
        {
            int ms = moving < 4 ? 250 : moving < 12 ? 500 : 1000;
            return slow ? ms * 2 : ms;
        }

        // Same backdrop, at 5 px blocks
        public static bool Similar(byte[] a, byte[] b, int stride, int tw, int th, int div)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int k = Math.Max(1, (int)Math.Round(5f / Math.Max(1, div)));
            long sum = 0;
            int n = 0;
            for (int by = 0; by < th; by += k)
                for (int bx = 0; bx < tw; bx += k)
                {
                    int ye = Math.Min(th, by + k), xe = Math.Min(tw, bx + k), cnt = (ye - by) * (xe - bx);
                    for (int ch = 0; ch < 3; ch++)
                    {
                        int da = 0;
                        for (int y = by; y < ye; y++)
                            for (int x = bx, i = y * stride + bx * 4 + ch; x < xe; x++, i += 4) da += a[i] - b[i];
                        int d = Math.Abs(da) / cnt;
                        if (d > 64) return false;
                        sum += d;
                        n++;
                    }
                }
            return sum <= n;
        }

        // Surface tint: dense only
        public static float Wash(float usual) { return Clarity == 2 ? usual : 0; }

        // Last render's worst grey, per thread
        [ThreadStatic] public static int LastWorst;
        // Same, per cell along the long side
        [ThreadStatic] public static int[] LastAlong;

        // Plate at (cx, cy) inside the capture
        public static float Render(byte[] raw, int stride, int tw, int th, int w, int h, int cx, int cy, int cw, int ch, Color bg, bool light, float strength, GlassShape shape, float scale, bool cut, Bitmap into)
        {
            var data = into.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            try { return Run(raw, stride, tw, th, w, h, cx, cy, cw, ch, bg, light, strength, shape, scale, cut, null, data.Scan0, data.Stride); }
            finally { into.UnlockBits(data); }
        }

        public static float Render(byte[] raw, int stride, int tw, int th, int w, int h, int cx, int cy, int cw, int ch, Color bg, bool light, float strength, GlassShape shape, float scale, bool cut, int[] into)
        {
            return Run(raw, stride, tw, th, w, h, cx, cy, cw, ch, bg, light, strength, shape, scale, cut, into, IntPtr.Zero, 0);
        }

        // sRGB to linear, and back
        static readonly float[] Lin = MakeLin();
        static readonly byte[] Enc = MakeEnc();

        static float[] MakeLin()
        {
            var t = new float[256];
            for (int i = 0; i < 256; i++) { double v = i / 255.0; t[i] = (float)(v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4)); }
            return t;
        }

        static byte[] MakeEnc()
        {
            var t = new byte[4097];
            for (int i = 0; i <= 4096; i++) { double l = i / 4096.0; t[i] = (byte)Math.Round(255 * (l <= 0.0031308 ? 12.92 * l : 1.055 * Math.Pow(l, 1 / 2.4) - 0.055)); }
            return t;
        }

        static int EncOf(Color c) { return Enc[(int)(4096 * (0.2126f * Lin[c.R] + 0.7152f * Lin[c.G] + 0.0722f * Lin[c.B]))]; }

        static float Run(byte[] raw, int stride, int tw, int th, int w, int h, int cx, int cy, int cw, int ch, Color bg, bool light, float strength, GlassShape shape, float scale, bool cut,
                         int[] dst, IntPtr scan, int outStride)
        {
            int len = stride * th, cells = tw * th, cl = Clarity;
            if (soft == null || soft.Length < len) { soft = new byte[len]; tmp = new byte[len]; }
            if (shade == null || shade.Length < cells) { shade = new byte[cells]; shadeTmp = new byte[cells]; }
            int div = Math.Max(1, (int)Math.Round(cw / (float)tw));
            // Same capture twice: reuse it
            int key = ((len * 31 + tw) * 31 + cl) * 31 + div;
            bool again = seen != null && seenKey == key && Same(raw, seen, len);
            float mean;
            if (again)
            {
                Buffer.BlockCopy(seenShade, 0, shade, 0, cells);
                mean = seenMean;
            }
            else
            {
                Buffer.BlockCopy(raw, 0, soft, 0, len);
                // Dense: frost; else light blur
                if (cl == 2)
                {
                    int r2 = tw * 3 >= cw ? 2 : 1;
                    Blur(soft, tmp, stride, tw, th, r2, 3);
                    Blur(soft, tmp, stride, tw, th, r2, 3);
                }
                else
                {
                    Blur(soft, tmp, stride, tw, th, 1, 3);
                    if (cl == 1) Blur(soft, tmp, stride, tw, th, 1, 3);
                }
                // Colour lift, luminance per cell
                int sat = cl == 2 ? 307 : cl == 1 ? 333 : 346, lift = cl == 2 ? 0 : cl == 1 ? 9 : 13;
                float sum = 0;
                for (int y = 0, i = 0; y < th; y++)
                {
                    int o = y * stride;
                    for (int x = 0; x < tw; x++, o += 4, i++)
                    {
                        int b = soft[o], g = soft[o + 1], rr = soft[o + 2];
                        int l = (19 * b + 183 * g + 54 * rr) >> 8;
                        b = Lift(Sat(l, b, sat), lift);
                        g = Lift(Sat(l, g, sat), lift);
                        rr = Lift(Sat(l, rr, sat), lift);
                        soft[o] = (byte)b;
                        soft[o + 1] = (byte)g;
                        soft[o + 2] = (byte)rr;
                        float lin = 0.2126f * Lin[rr] + 0.7152f * Lin[g] + 0.0722f * Lin[b];
                        shade[i] = Enc[(int)(lin * 4096)];
                        sum += lin;
                    }
                }
                mean = sum / Math.Max(1, cells);
                if (seen == null || seen.Length < len) seen = new byte[len];
                if (seenShade == null || seenShade.Length < cells) seenShade = new byte[cells];
                Buffer.BlockCopy(raw, 0, seen, 0, len);
                Buffer.BlockCopy(shade, 0, seenShade, 0, cells);
                seenKey = key;
                seenMean = mean;
            }

            // Least veil keeping the weakest ink readable
            var tc = Ink.Base.Text;
            int eBg = EncOf(bg), eText = EncOf(tc);
            bool brightText = eText > eBg;
            // Text plates 4.5:1, icon plates 3:1
            float lim = GlassInk.Limit(strength < 1);
            int eLim = Enc[(int)(4096 * Math.Max(0, Math.Min(1, lim)))];
            int reach = Math.Max(1, (int)Math.Round(7 * scale / div)) + 2;
            float floor = cl == 0 ? 0 : cl == 1 ? 0.05f : Math.Min(0.92f, OldVeil(shade, tw, th, eBg, light) * strength);
            Extreme(shade, shadeTmp, tw, th, reach, brightText);
            int worst = brightText ? 0 : 255;
            bool rows = th > tw;
            var along = new int[rows ? th : tw];
            for (int k = 0; k < along.Length; k++) along[k] = worst;
            for (int i = 0; i < cells; i++)
            {
                int e = shade[i];
                float v = 0;
                if (brightText && e > eLim) v = (e - eLim) / (float)Math.Max(1, e - eBg);
                else if (!brightText && e < eLim) v = (eLim - e) / (float)Math.Max(1, eBg - e);
                if (v < floor) v = floor;
                int vb = (int)(255 * Math.Min(0.92f, v));
                shade[i] = (byte)vb;
                // Plate grey after the veil
                int o = e + (eBg - e) * vb / 255, k = rows ? i / tw : i % tw;
                if (brightText ? o > along[k] : o < along[k]) along[k] = o;
            }
            for (int k = 0; k < along.Length; k++) if (brightText ? along[k] > worst : along[k] < worst) worst = along[k];
            LastWorst = worst;
            LastAlong = along;
            BlurOne(shade, shadeTmp, tw, th, 2);
            for (int y = 0; y < th; y++)
                for (int x = 0, o = y * stride + 3, i = y * tw; x < tw; x++, o += 4, i++) soft[o] = shade[i];
            // Rim light: plainer over bright backdrops
            int spec = (int)(256 * (cl == 2 ? 0.7f : 1f) * (light ? 0.9f : 1f));
            int rimVeil = cl == 2 ? 230 : cl == 1 ? 140 : 90;
            int bgB = bg.B, bgG = bg.G, bgR = bg.R;

            var map = LensMap.For(w, h, tw, th, cx, cy, cw, ch, shape, scale, cut);
            int[] x0 = map.X0, fx = map.FX, y0 = map.Y0, fy = map.FY, runs = map.Runs, at = map.RowAt, pos = map.Pos, extra = map.Extra;
            if (row == null || row.Length < w) row = new int[w];
            if (vrow == null || vrow.Length < tw * 4 + 4) vrow = new int[tw * 4 + 4];
            var px = soft;
            for (int y = 0; y < h; y++)
            {
                // Plain cells: source rows blended once
                int ra = y0[y] * stride, rb = ra + stride, wy = fy[y], wa = 256 - wy;
                for (int x = 0, o = 0, i = ra, j = rb; x < tw; x++, o += 4, i += 4, j += 4)
                {
                    vrow[o] = px[i] * wa + px[j] * wy;
                    vrow[o + 1] = px[i + 1] * wa + px[j + 1] * wy;
                    vrow[o + 2] = px[i + 2] * wa + px[j + 2] * wy;
                    vrow[o + 3] = px[i + 3] * wa + px[j + 3] * wy;
                }
                int xs = 0;
                for (int k = at[y], kEnd = at[y + 1]; k < kEnd; k += 2)
                {
                    int xe = runs[k], kind = runs[k + 1];
                    if (kind == -1 || (kind == -2 && !cut))
                    {
                        for (int x = xs; x < xe; x++)
                        {
                            int o = x0[x] * 4, f = fx[x], fa = 256 - f;
                            int cb = (vrow[o] * fa + vrow[o + 4] * f) >> 16;
                            int cg = (vrow[o + 1] * fa + vrow[o + 5] * f) >> 16;
                            int cr = (vrow[o + 2] * fa + vrow[o + 6] * f) >> 16;
                            int v = (vrow[o + 3] * fa + vrow[o + 7] * f) >> 16, keep = 256 - v;
                            row[x] = unchecked((int)0xFF000000) | (((cr * keep + bgR * v) >> 8) << 16) | (((cg * keep + bgG * v) >> 8) << 8) | ((cb * keep + bgB * v) >> 8);
                        }
                    }
                    else if (kind == -2)
                    {
                        for (int x = xs; x < xe; x++) row[x] = 0;
                    }
                    else
                    {
                        for (int x = xs, e = kind; x < xe; x++, e++)
                        {
                            // Lens cell: own source, veil, light
                            int p = pos[e], q = extra[e];
                            int sx = (p & 0xFFFF) >> 4, ax = p & 15, sy = (int)((uint)p >> 20), ay = (p >> 16) & 15;
                            int a = sy * stride + sx * 4, b = a + 4, c = a + stride, d = c + 4;
                            int w00 = (16 - ax) * (16 - ay), w10 = ax * (16 - ay), w01 = (16 - ax) * ay, w11 = ax * ay;
                            int cb = (px[a] * w00 + px[b] * w10 + px[c] * w01 + px[d] * w11) >> 8;
                            int cg = (px[a + 1] * w00 + px[b + 1] * w10 + px[c + 1] * w01 + px[d + 1] * w11) >> 8;
                            int cr = (px[a + 2] * w00 + px[b + 2] * w10 + px[c + 2] * w01 + px[d + 2] * w11) >> 8;
                            int v = (px[a + 3] * w00 + px[b + 3] * w10 + px[c + 3] * w01 + px[d + 3] * w11) >> 8;
                            int t = q & 255;
                            v = (v * (rimVeil + (((256 - rimVeil) * t) >> 8))) >> 8;
                            int keep = 256 - v;
                            cb = (cb * keep + bgB * v) >> 8;
                            cg = (cg * keep + bgG * v) >> 8;
                            cr = (cr * keep + bgR * v) >> 8;
                            // Rim light, softer over bright
                            int s = (((q >> 8) & 255) * spec) >> 8;
                            if (s > 0)
                            {
                                s = (s * (480 - ((54 * cr + 183 * cg + 19 * cb) * 3 >> 11))) >> 9;
                                cb += ((255 - cb) * s) >> 8;
                                cg += ((255 - cg) * s) >> 8;
                                cr += ((255 - cr) * s) >> 8;
                            }
                            int al = (q >> 16) & 255;
                            if (al < 255)
                            {
                                cb = cb * al / 255;
                                cg = cg * al / 255;
                                cr = cr * al / 255;
                            }
                            row[x] = (al << 24) | (cr << 16) | (cg << 8) | cb;
                        }
                    }
                    xs = xe;
                }
                if (dst != null) Buffer.BlockCopy(row, 0, dst, y * w * 4, w * 4);
                else Marshal.Copy(row, 0, scan + y * outStride, w);
            }
            return (float)Enc[(int)(Math.Min(1, mean) * 4096)] / 255f;
        }

        // Saturation around the pixel's own luma, k/256
        static int Sat(int l, int c, int k)
        {
            int v = l + (((c - l) * k) >> 8);
            return v < 0 ? 0 : v > 255 ? 255 : v;
        }

        static int Lift(int c, int k) { return c + (((255 - c) * k) >> 8); }

        // Today's uniform veil, for the dense level
        static float OldVeil(byte[] e, int tw, int th, int eBg, bool light)
        {
            float lo = 1, hi = 0;
            for (int i = 0; i < tw * th; i += 2)
            {
                float l = e[i] / 255f;
                if (l < lo) lo = l;
                if (l > hi) hi = l;
            }
            float bgL = eBg / 255f, v;
            if (light)
            {
                float lout = (lo + 0.54f * (bgL - lo)) / (1 + 0.4f * (bgL - lo));
                v = 0.14f + 0.4f * (1 - lout);
            }
            else
            {
                float hout = (hi + 0.08f * (bgL - hi)) / (1 - 0.42f * (bgL - hi));
                v = 0.08f + 0.42f * hout;
            }
            return v < 0 ? 0 : v > 0.6f ? 0.6f : v;
        }

        [ThreadStatic] static byte[] runA, runB;

        // Local max or min, van Herk
        static void Extreme(byte[] e, byte[] t, int w, int h, int r, bool max)
        {
            int n = Math.Max(w, h), span = 2 * r + 1;
            if (runA == null || runA.Length < n) { runA = new byte[n]; runB = new byte[n]; }
            for (int y = 0; y < h; y++) Line(e, t, y * w, 1, w, r, span, max);
            for (int x = 0; x < w; x++) Line(t, e, x, w, h, r, span, max);
        }

        // One row or column
        static void Line(byte[] src, byte[] dst, int start, int step, int n, int r, int span, bool max)
        {
            byte[] f = runA, g = runB;
            for (int i = 0; i < n; i++)
            {
                byte v = src[start + i * step];
                f[i] = i % span == 0 ? v : Pick(f[i - 1], v, max);
            }
            for (int i = n - 1; i >= 0; i--)
            {
                byte v = src[start + i * step];
                g[i] = i == n - 1 || (i + 1) % span == 0 ? v : Pick(g[i + 1], v, max);
            }
            for (int i = 0; i < n; i++)
            {
                int lo = Math.Max(0, i - r), hi = Math.Min(n - 1, i + r);
                dst[start + i * step] = Pick(g[lo], f[hi], max);
            }
        }

        static byte Pick(byte a, byte b, bool max) { return max ? (a > b ? a : b) : (a < b ? a : b); }

        // Box blur of a one-byte map
        static void BlurOne(byte[] e, byte[] t, int w, int h, int r)
        {
            int span = 2 * r + 1;
            for (int y = 0; y < h; y++)
            {
                int o = y * w, sum = 0;
                for (int k = -r; k <= r; k++) sum += e[o + Clamp(k, w)];
                for (int x = 0; x < w; x++)
                {
                    t[o + x] = (byte)(sum / span);
                    sum += e[o + Clamp(x + r + 1, w)] - e[o + Clamp(x - r, w)];
                }
            }
            for (int x = 0; x < w; x++)
            {
                int sum = 0;
                for (int k = -r; k <= r; k++) sum += t[Clamp(k, h) * w + x];
                for (int y = 0; y < h; y++)
                {
                    e[y * w + x] = (byte)(sum / span);
                    sum += t[Clamp(y + r + 1, h) * w + x] - t[Clamp(y - r, h) * w + x];
                }
            }
        }

        // Running-sum box blur, rows then columns
        [ThreadStatic] static int[] colSum;

        // Rows, then columns, row by row
        static void Blur(byte[] px, byte[] t, int stride, int w, int h, int r, int chans)
        {
            int span = 2 * r + 1, mul = 65536 / span;
            for (int y = 0; y < h; y++)
            {
                int o = y * stride;
                for (int ch = 0; ch < chans; ch++)
                {
                    int sum = 0;
                    for (int k = -r; k <= r; k++) sum += px[o + Clamp(k, w) * 4 + ch];
                    for (int x = 0; x < w; x++)
                    {
                        t[o + x * 4 + ch] = (byte)((sum * mul) >> 16);
                        int add = x + r + 1, sub = x - r;
                        sum += px[o + (add < w ? add : w - 1) * 4 + ch] - px[o + (sub > 0 ? sub : 0) * 4 + ch];
                    }
                }
            }
            int n = w * 4;
            if (colSum == null || colSum.Length < n) colSum = new int[n];
            var cs = colSum;
            for (int i = 0; i < n; i++) cs[i] = 0;
            for (int k = -r; k <= r; k++)
            {
                int o = Clamp(k, h) * stride;
                for (int i = 0; i < n; i++) cs[i] += t[o + i];
            }
            for (int y = 0; y < h; y++)
            {
                int o = y * stride, add = y + r + 1, sub = y - r;
                int oa = (add < h ? add : h - 1) * stride, os = (sub > 0 ? sub : 0) * stride;
                for (int x = 0; x < w; x++)
                    for (int ch = 0, i = x * 4; ch < chans; ch++, i++)
                    {
                        px[o + i] = (byte)((cs[i] * mul) >> 16);
                        cs[i] += t[oa + i] - t[os + i];
                    }
            }
        }

        static int Clamp(int i, int n) { return i < 0 ? 0 : i >= n ? n - 1 : i; }

        // Per-pixel source table, cached per shape
        sealed class LensMap
        {
            public int W, H, TW, TH, CX, CY, CW, CH;
            public float Scale;
            public bool Cut;
            public GlassShape Shape;
            public int[] X0, FX, Y0, FY, RowAt, Runs, Pos, Extra;
            public long Bytes;

            static readonly List<LensMap> cache = new List<LensMap>();
            static long cached;
            const long CacheBytes = 3 << 20;
            const int CacheCount = 6;

            public static LensMap For(int w, int h, int tw, int th, int cx, int cy, int cw, int ch, GlassShape shape, float scale, bool cut)
            {
                lock (cache)
                    for (int i = 0; i < cache.Count; i++)
                    {
                        var m = cache[i];
                        if (m.W == w && m.H == h && m.TW == tw && m.TH == th && m.CX == cx && m.CY == cy && m.CW == cw && m.CH == ch && m.Scale == scale && m.Cut == cut && GlassShape.Same(m.Shape, shape))
                        {
                            cache.RemoveAt(i);
                            cache.Add(m);
                            return m;
                        }
                    }
                var made = Build(w, h, tw, th, cx, cy, cw, ch, shape, scale, cut);
                lock (cache)
                {
                    cache.Add(made);
                    cached += made.Bytes;
                    while (cache.Count > 1 && (cache.Count > CacheCount || cached > CacheBytes))
                    {
                        cached -= cache[0].Bytes;
                        cache.RemoveAt(0);
                    }
                }
                return made;
            }

            // Inward pull by depth, in bevels
            static readonly float[] Pulls = MakePulls();

            static float[] MakePulls()
            {
                const int N = 256;
                var p = new float[N + 1];
                // Rim compresses 3x, smooth body
                for (int i = 0; i <= N; i++)
                {
                    float t = i / (float)N, u = 1 - t;
                    p[i] = 2f * t * u * u + 0.1f * u * u * (1 + 2 * t);
                }
                return p;
            }

            sealed class Piece { public float Cx, Cy, Hw, Hh, E, P, Line, K, Band; public int Neck; }

            static Piece Prep(GlassShape s, float bevel)
            {
                var b = s.Box;
                float w = b.Width, h = b.Height, budget = Math.Min(w, h) / 2, sh = 0;
                if (s.Neck == 1 || s.Neck == 4) { sh = Math.Max(0.5f, Math.Min(s.Shoulder, h / 3)); budget = Math.Min(w / 2, h - sh); }
                else if (s.Neck == 2 || s.Neck == 3) { sh = Math.Max(0.5f, Math.Min(s.Shoulder, w / 3)); budget = Math.Min(h / 2, w - sh); }
                float r = Math.Max(0, Math.Min(s.Radius, budget));
                float sm = r > 0.5f ? Math.Max(0, Math.Min(Ink.Smoothing, budget / r - 1)) : 0, e = (1 + sm) * r;
                // Corner apex where the plain circle's is
                float pw = e > 0.5f ? (float)(-Math.Log(2) / Math.Log(1 - 0.29289 * r / e)) : 2;
                float left = b.Left, top = b.Top, right = b.Right, bottom = b.Bottom, far = 4 * Math.Max(w, h) + 2000, line = 0;
                if (s.Neck == 1) { line = top; top -= far; }
                else if (s.Neck == 2) { line = left; left -= far; }
                else if (s.Neck == 3) { line = right; right += far; }
                else if (s.Neck == 4) { line = bottom; bottom += far; }
                float band = Math.Min(bevel, 0.45f * Math.Min(w, h) / 2);
                if (r > 0.5f) band = Math.Min(band, r);
                return new Piece { Cx = (left + right) / 2, Cy = (top + bottom) / 2, Hw = (right - left) / 2, Hh = (bottom - top) / 2, E = e, P = pw, Neck = s.Neck, Line = line, K = 1.6f * sh, Band = Math.Max(1, band) };
            }

            // Signed distance, negative inside; outward normal
            static float Dist(Piece q, float x, float y, out float nx, out float ny)
            {
                float dx = x - q.Cx, dy = y - q.Cy, sx = dx < 0 ? -1 : 1, sy = dy < 0 ? -1 : 1;
                float ax = Math.Abs(dx) - (q.Hw - q.E), ay = Math.Abs(dy) - (q.Hh - q.E), d;
                if (ax > 0 && ay > 0)
                {
                    double pa = Math.Pow(ax, q.P), pb = Math.Pow(ay, q.P), l = Math.Pow(pa + pb, 1 / q.P);
                    double gx = Math.Pow(ax / l, q.P - 1), gy = Math.Pow(ay / l, q.P - 1), gl = Math.Sqrt(gx * gx + gy * gy);
                    d = (float)((l - q.E) / gl);
                    nx = (float)(gx / gl) * sx;
                    ny = (float)(gy / gl) * sy;
                }
                else if (ax > ay) { d = ax - q.E; nx = sx; ny = 0; }
                else { d = ay - q.E; nx = 0; ny = sy; }
                if (q.Neck == 0) return d;
                // Neck: smooth union with screen edge
                float dp, px = 0, py = 0;
                if (q.Neck == 1) { dp = y - q.Line; py = 1; }
                else if (q.Neck == 2) { dp = x - q.Line; px = 1; }
                else if (q.Neck == 3) { dp = q.Line - x; px = -1; }
                else { dp = q.Line - y; py = -1; }
                float k = Math.Max(0.5f, q.K), hh = 0.5f + 0.5f * (dp - d) / k;
                hh = hh < 0 ? 0 : hh > 1 ? 1 : hh;
                d = dp + (d - dp) * hh - k * hh * (1 - hh);
                float mx = px + (nx - px) * hh, my = py + (ny - py) * hh, ml = (float)Math.Sqrt(mx * mx + my * my);
                if (ml > 1e-4f) { nx = mx / ml; ny = my / ml; }
                return d;
            }

            static LensMap Build(int w, int h, int tw, int th, int cx, int cy, int cw, int ch, GlassShape shape, float scale, bool cut)
            {
                var m = new LensMap { W = w, H = h, TW = tw, TH = th, CX = cx, CY = cy, CW = cw, CH = ch, Scale = scale, Cut = cut, Shape = shape };
                float kx = tw / (float)cw, ky = th / (float)ch;
                m.X0 = new int[w];
                m.FX = new int[w];
                m.Y0 = new int[h];
                m.FY = new int[h];
                Grid(w, cx, kx, tw, m.X0, m.FX);
                Grid(h, cy, ky, th, m.Y0, m.FY);
                var pieces = new List<Piece>();
                for (var s = shape; s != null; s = s.Next) pieces.Add(Prep(s, Bevel * scale));
                var runs = new List<int>();
                var pos = new List<int>();
                var extra = new List<int>();
                m.RowAt = new int[h + 1];
                float line = Math.Max(0.6f, 0.7f * scale);
                const float Lx = -0.45f, Ly = -0.893f;
                for (int y = 0; y < h; y++)
                {
                    m.RowAt[y] = runs.Count;
                    int kind = int.MinValue;
                    for (int x = 0; x < w; x++)
                    {
                        float fxp = x + 0.5f, fyp = y + 0.5f, d = float.MaxValue, nx = 0, ny = 0, band = 1;
                        foreach (var q in pieces)
                        {
                            float ux, uy, dq = Dist(q, fxp, fyp, out ux, out uy);
                            if (dq < d) { d = dq; nx = ux; ny = uy; band = q.Band; }
                        }
                        int k;
                        if (d <= -band) k = -1;
                        else if (d >= 1) k = -2;
                        else
                        {
                            k = pos.Count;
                            float depth = Math.Max(0, -d), t = Math.Min(1, depth / band);
                            float pull = Pulls[(int)(t * 256)] * band;
                            float sxp = (fxp - nx * pull + cx) * kx - 0.5f, syp = (fyp - ny * pull + cy) * ky - 0.5f;
                            sxp = Math.Max(0, Math.Min(tw - 1 - 1 / 16f, sxp));
                            syp = Math.Max(0, Math.Min(th - 1 - 1 / 16f, syp));
                            int fxi = (int)(sxp * 16), fyi = (int)(syp * 16);
                            pos.Add((fyi << 16) | fxi);
                            // Rim line, counter-light, inner glow
                            float face = nx * Lx + ny * Ly;
                            float wgt = face >= 0 ? 0.35f + 0.65f * (float)Math.Pow(face, 1.3) : 0.35f + 0.1f * face;
                            float lit = (depth - 0.6f) / line, edge = d >= 0 ? 1 : (float)Math.Exp(-lit * lit);
                            float soft2 = depth / (3.5f * scale), glow = (0.1f + 0.08f * Math.Abs(face)) * (float)Math.Exp(-soft2 * soft2);
                            int sp = (int)(255 * Math.Min(1, edge * wgt + glow));
                            float tm = Math.Min(1, 2 * t), mix = tm * tm * (3 - 2 * tm);
                            int al = cut ? (int)(255 * Math.Max(0, Math.Min(1, 0.5f - d))) : 255;
                            extra.Add((al << 16) | (sp << 8) | (int)(255 * mix));
                        }
                        // Runs: lens cells, plain, outside
                        bool join = k >= 0 ? kind >= 0 : k == kind;
                        if (x > 0 && join) runs[runs.Count - 2] = x + 1;
                        else { runs.Add(x + 1); runs.Add(k); }
                        kind = k;
                    }
                }
                m.RowAt[h] = runs.Count;
                m.Runs = runs.ToArray();
                m.Pos = pos.ToArray();
                m.Extra = extra.ToArray();
                m.Bytes = 4L * (2 * w + 2 * h + h + m.Runs.Length + 2 * m.Pos.Length) + 200;
                return m;
            }

            // Plain cell source and weight
            static void Grid(int n, int off, float k, int tn, int[] i0, int[] f)
            {
                for (int i = 0; i < n; i++)
                {
                    float p = (i + off + 0.5f) * k - 0.5f;
                    if (p < 0) p = 0;
                    int s = (int)p;
                    if (s > tn - 2) s = Math.Max(0, tn - 2);
                    i0[i] = s;
                    f[i] = (int)(Math.Min(1, p - s) * 256);
                }
            }
        }
    }
}
