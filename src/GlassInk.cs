using System;
using System.Collections.Generic;
using System.Drawing;

namespace Tepi
{
    // Ink on glass: guard bounds, per-plate tones
    static class GlassInk
    {
        // Weakest glass text: Sub alpha cap
        const int SubCap = 224;
        // Weakest Dock mark: icons, dots, counts
        const int MarkInk = 204;
        const double TextRatio = 4.6, MarkRatio = 3.1;

        sealed class Bounds { public Tone From; public float Text, Mark; public int TextEnc, MarkEnc; public bool Bright; }
        static volatile Bounds bounds;

        static Bounds Now()
        {
            var b = bounds;
            var t = Ink.Base;
            if (b != null && ReferenceEquals(b.From, t)) return b;
            b = new Bounds { From = t, Bright = AppTint.Lum(t.Text) > AppTint.Lum(t.Bg) };
            b.TextEnc = Furthest(t, b.Bright, Color.FromArgb(SubCap, t.Text), TextRatio);
            b.MarkEnc = Furthest(t, b.Bright, Color.FromArgb(MarkInk, t.Text), MarkRatio);
            b.Text = (float)AppTint.Lum(Gray(b.TextEnc));
            b.Mark = (float)AppTint.Lum(Gray(b.MarkEnc));
            bounds = b;
            return b;
        }

        // Linear luminance bound for the plate guard
        public static float Limit(bool mark) { var b = Now(); return mark ? b.Mark : b.Text; }

        // Guard bound as a grey
        public static int Edge { get { return Now().TextEnc; } }

        // Light ink: worst backdrop is the brightest
        public static bool BrightInk { get { return Now().Bright; } }

        // Least veil keeping ink readable
        public static float Veil(int e)
        {
            var b = Now();
            int bg = Enc(AppTint.Lum(b.From.Bg));
            if (b.Bright) return e <= b.TextEnc ? 0 : Math.Min(1f, (e - b.TextEnc) / (float)Math.Max(1, e - bg));
            return e >= b.TextEnc ? 0 : Math.Min(1f, (b.TextEnc - e) / (float)Math.Max(1, bg - e));
        }

        // Grey e under veil v
        public static int After(int e, float v)
        {
            int bg = Enc(AppTint.Lum(Now().From.Bg));
            return Math.Max(0, Math.Min(255, (int)Math.Round(e + (bg - e) * Math.Max(0, Math.Min(1, v)))));
        }

        // Worst grey of a BGRA capture
        public static int Extreme(byte[] px, int stride, int w, int h)
        {
            bool bright = Now().Bright;
            int best = bright ? 0 : 255;
            for (int y = 0; y < h; y++)
                for (int x = 0, o = y * stride; x < w; x++, o += 4)
                {
                    int l = (19 * px[o] + 183 * px[o + 1] + 54 * px[o + 2]) >> 8;
                    if (bright ? l > best : l < best) best = l;
                }
            return best;
        }

        // Worst grey per cell, long side
        public static int[] ExtremeAlong(byte[] px, int stride, int w, int h)
        {
            bool bright = Now().Bright, rows = h > w;
            var along = new int[rows ? h : w];
            for (int k = 0; k < along.Length; k++) along[k] = bright ? 0 : 255;
            for (int y = 0; y < h; y++)
                for (int x = 0, o = y * stride; x < w; x++, o += 4)
                {
                    int l = (19 * px[o] + 183 * px[o + 1] + 54 * px[o + 2]) >> 8, k = rows ? y : x;
                    if (bright ? l > along[k] : l < along[k]) along[k] = l;
                }
            return along;
        }

        // Linear luminance to sRGB grey
        public static int Enc(double l)
        {
            l = Math.Max(0, Math.Min(1, l));
            return (int)Math.Round(255 * (l <= 0.0031308 ? 12.92 * l : 1.055 * Math.Pow(l, 1 / 2.4) - 0.055));
        }

        static Color Gray(int e) { return Color.FromArgb(255, e, e, e); }

        // Furthest plate grey where ink still reads
        static int Furthest(Tone t, bool bright, Color ink, double need)
        {
            int best = bright ? 0 : 255;
            for (int i = 0; i < 256; i++)
            {
                int g = bright ? i : 255 - i;
                if (!Reads(t, ink, Gray(g), need)) break;
                best = g;
            }
            return best;
        }

        // On plate and hovered module
        static bool Reads(Tone t, Color ink, Color plate, double need)
        {
            if (AppTint.Ratio(Ink.Over(ink, plate), plate) < need) return false;
            var module = Ink.Over(t.FillHover, plate);
            return AppTint.Ratio(Ink.Over(ink, module), module) >= need;
        }

        static readonly Dictionary<int, Tone> tones = new Dictionary<int, Tone>();
        static Tone tonesFrom;

        // Plate grey to tone level; -1 unknown
        static int Level(Bounds b, int worst)
        {
            int q = worst < 0 ? b.TextEnc : b.Bright ? Math.Min(255, (worst + 7) & ~7) : worst & ~7;
            // Guarded plates land on the bound
            if (worst >= 0 && Math.Abs(worst - b.TextEnc) <= 1) q = b.TextEnc;
            else if (worst >= 0 && (b.Bright ? worst < b.TextEnc && q > b.TextEnc : worst > b.TextEnc && q < b.TextEnc)) q = b.TextEnc;
            return q;
        }

        // Tone per plate worst grey
        public static Tone For(Tone from, int worst) { return For(from, worst, null); }

        // Last level one surface drew with
        public sealed class Hold { public int Q = -1, Tick; public Tone From; }

        // Ms a lighter level must last
        const int Release = 2000;

        // Worse at once, better after a pause
        public static Tone For(Tone from, int worst, Hold h)
        {
            var b = Now();
            if (!ReferenceEquals(from, b.From)) return from;
            int q = Level(b, worst);
            if (h != null)
            {
                int now = Environment.TickCount;
                bool better = ReferenceEquals(h.From, from) && h.Q >= 0 && worst >= 0 && (b.Bright ? q < h.Q : q > h.Q);
                if (better && now - h.Tick < Release) q = h.Q;
                else h.Tick = now;
                h.Q = q;
                h.From = from;
            }
            lock (tones)
            {
                if (!ReferenceEquals(tonesFrom, from)) { tones.Clear(); tonesFrom = from; }
                Tone t;
                if (tones.TryGetValue(q, out t)) return t;
                t = Make(from, Gray(q));
                // Same ink: share one tone, caches survive
                foreach (var o in tones.Values) if (SameInk(o, t)) { t = o; break; }
                tones[q] = t;
                return t;
            }
        }

        static bool SameInk(Tone a, Tone b)
        {
            return a.Sub == b.Sub && a.Hint == b.Hint && a.Progress == b.Progress && a.AccentText == b.AccentText;
        }

        // Sub and Hint raised until readable
        static Tone Make(Tone from, Color plate)
        {
            var t = from.Copy();
            int a = Math.Max(Equal(from), 120);
            while (a < 255 && !Reads(from, Color.FromArgb(a, from.Text), plate, TextRatio)) a += 4;
            a = Math.Min(255, a);
            // Own hue kept while it reads
            t.Sub = Hued(from.Sub, from) && Reads(from, from.Sub, plate, TextRatio) ? from.Sub : Color.FromArgb(a, from.Text);
            if (Hued(from.Hint, from) && Reads(from, from.Hint, plate, TextRatio)) t.Hint = from.Hint;
            else
            {
                // Quieter than Sub when room allows
                int h = Math.Min(a, Hued(from.Hint, from) ? 100 : (int)from.Hint.A);
                while (h < a && !Reads(from, Color.FromArgb(h, from.Text), plate, TextRatio)) h += 4;
                t.Hint = Color.FromArgb(Math.Min(a, h), from.Text);
            }
            if (from.Progress == from.Sub) t.Progress = t.Sub;
            t.AccentText = Tone.Legible(from.Accent, from.Text, plate, from.FillHover);
            return t;
        }

        static bool Hued(Color c, Tone t) { return c.R != t.Text.R || c.G != t.Text.G || c.B != t.Text.B; }

        // Text alpha matching Sub on Bg
        static int Equal(Tone t)
        {
            if (t.Sub.A < 255 && t.Sub.R == t.Text.R && t.Sub.G == t.Text.G && t.Sub.B == t.Text.B) return t.Sub.A;
            double want = AppTint.Ratio(Ink.Over(t.Sub, t.Bg), t.Bg);
            int a = 60;
            while (a < 255 && AppTint.Ratio(Ink.Over(Color.FromArgb(a, t.Text), t.Bg), t.Bg) < want) a += 4;
            return Math.Min(255, a);
        }
    }
}
