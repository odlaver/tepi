using System;
using System.Collections.Generic;
using System.Drawing;
using Windows.UI.Composition;

namespace Tepi
{
    // One glass recipe, readable over any backdrop
    sealed class GlassLook
    {
        // Colour spread, brightness spread, base lift; per clarity
        static readonly float[] DarkS = { 0.84f, 0.76f, 0.5f }, DarkK = { 0.29f, 0.25f, 0.17f }, DarkLift = { 0.042f, 0.06f, 0.075f };
        static readonly float[] LightS = { 0.72f, 0.62f, 0.45f }, LightK = { 0.36f, 0.29f, 0.18f }, LightBase = { 0.62f, 0.69f, 0.8f };
        static readonly float[] Blurs = { 4.5f, 9, 16 }, Deeps = { 0.26f, 0.36f, 0.3f };
        // Edge ring keeps the backdrop nearly raw
        const float EdgeS = 1.1f, EdgeK = 0.8f;

        public readonly bool Dark, Ring;
        public readonly float Blur;
        // Tall surfaces take on more of this colour
        public readonly float Deep;
        public readonly Color Veil;
        // Alphas: top light, lower bounce, inner line, rim
        public readonly int Sheen, Bounce, Inner, RimTop, RimSide, RimLip, Glow;
        // Drop shadow strength
        public readonly float Shade;
        // Worst grey the text can meet
        public readonly int Worst;
        readonly float[] body, edge, plain;
        CompositionEffectFactory bodyFx, edgeFx;

        static readonly Dictionary<string, GlassLook> made = new Dictionary<string, GlassLook>();
        static GlassLook last;
        static Tone lastTone;
        static int lastClarity;
        static bool lastRing;

        // The look for this theme and clarity
        public static GlassLook For(Tone t, int clarity, bool ring)
        {
            if (last != null && ReferenceEquals(t, lastTone) && clarity == lastClarity && ring == lastRing) return last;
            string key = t.Bg.ToArgb() + "|" + t.Text.ToArgb() + "|" + clarity + "|" + ring;
            GlassLook g;
            if (!made.TryGetValue(key, out g)) made[key] = g = new GlassLook(t, clarity, ring);
            last = g;
            lastTone = t;
            lastClarity = clarity;
            lastRing = ring;
            return g;
        }

        // Compiled effects die with their compositor
        public static void Forget()
        {
            foreach (var g in made.Values)
            {
                if (g.bodyFx != null) g.bodyFx.Dispose();
                if (g.edgeFx != null) g.edgeFx.Dispose();
            }
            made.Clear();
            last = null;
        }

        GlassLook(Tone t, int clarity, bool ring)
        {
            Dark = t.IsDark;
            Ring = ring;
            Blur = Blurs[clarity] * (ring ? 1 : 1.3f);
            Deep = Deeps[clarity];
            Sheen = Dark ? 20 : 80;
            Bounce = Dark ? 12 : 26;
            Inner = !ring ? 0 : Dark ? 26 : 12;
            RimTop = ring ? (Dark ? 200 : 255) : Dark ? 90 : 190;
            RimSide = ring ? (Dark ? 38 : 110) : Dark ? 22 : 70;
            RimLip = ring ? (Dark ? 118 : 220) : Dark ? 40 : 130;
            Glow = Dark ? 26 : 70;
            Shade = Dark ? 0.8f : 0.5f;
            float s = (Dark ? DarkS : LightS)[clarity], k = (Dark ? DarkK : LightK)[clarity];
            var bg = new[] { t.Bg.R / 255f, t.Bg.G / 255f, t.Bg.B / 255f };
            var c = new float[3];
            for (int i = 0; i < 3; i++) c[i] = Dark ? bg[i] * 0.9f + (1 - bg[i]) * DarkLift[clarity] : bg[i] * LightBase[clarity];
            Veil = Dark ? Color.FromArgb(255, Byte(c[0]), Byte(c[1]), Byte(c[2])) : Color.FromArgb(255, t.Bg);
            // Tighten until the faintest text ink reads
            for (int i = 0; ; i++)
            {
                Worst = WorstOf(Matrix(s, k, c), Sheen / 255f, Dark);
                if (i == 24 || (Dark ? Worst <= GlassInk.Edge : Worst >= GlassInk.Edge)) break;
                s *= 0.95f;
                k *= 0.94f;
            }
            plain = Matrix(s, k, c);
            float e = Dark ? 0.06f : 0.19f;
            edge = Matrix(EdgeS, EdgeK, new[] { e, e, e });
            if (ring)
            {
                // The body reads the ring's colours: undo them first
                for (int i = 0; i < 3; i++) c[i] -= k * e / EdgeK;
                s /= EdgeS;
                k /= EdgeK;
            }
            body = Matrix(s, k, c);
        }

        static int Byte(float v) { return (int)Math.Round(Math.Max(0, Math.Min(1, v)) * 255); }

        // Row per input channel, last row the offset.
        // Alpha forced to one: blur fades past the screen edge
        static float[] Matrix(float s, float k, float[] c)
        {
            float r = (k - s) * 0.2126f, g = (k - s) * 0.7152f, b = (k - s) * 0.0722f;
            return new[] { r + s, r, r, 0, g, g + s, g, 0, b, b, b + s, 0, 0, 0, 0, 0, c[0], c[1], c[2], 1f };
        }

        // Extreme output over the colour cube's corners
        static int WorstOf(float[] m, float sheen, bool dark)
        {
            int worst = dark ? 0 : 255;
            for (int i = 0; i < 8; i++)
            {
                float r = i & 1, g = (i >> 1) & 1, b = (i >> 2) & 1;
                var v = new int[3];
                for (int ch = 0; ch < 3; ch++)
                {
                    float x = r * m[ch] + g * m[4 + ch] + b * m[8 + ch] + m[16 + ch];
                    x = Math.Max(0, Math.Min(1, x));
                    if (dark) x += (1 - x) * sheen;
                    v[ch] = Byte(x);
                }
                int e = GlassInk.Enc(AppTint.Lum(Color.FromArgb(255, v[0], v[1], v[2])));
                worst = dark ? Math.Max(worst, e) : Math.Min(worst, e);
            }
            return worst;
        }

        // Same recipe for GDI+ pictures laid on the glass
        public System.Drawing.Imaging.ColorMatrix Wash(float alpha)
        {
            var m = plain;
            return new System.Drawing.Imaging.ColorMatrix(new[]
            {
                new[] { m[0], m[1], m[2], 0, 0 }, new[] { m[4], m[5], m[6], 0, 0 }, new[] { m[8], m[9], m[10], 0, 0 },
                new[] { 0, 0, 0, alpha, 0 }, new[] { m[16], m[17], m[18], 0, 1 }
            });
        }

        public CompositionEffectBrush Body(Compositor comp, float scale) { return Brush(comp, ref bodyFx, body, Blur * scale); }
        public CompositionEffectBrush Edge(Compositor comp, float scale) { return Brush(comp, ref edgeFx, edge, 0.8f * scale); }

        static CompositionEffectBrush Brush(Compositor comp, ref CompositionEffectFactory fx, float[] m, float blur)
        {
            if (fx == null) fx = GlassHost.Frost(blur, m);
            var b = fx.CreateBrush();
            b.SetSourceParameter("bd", comp.CreateBackdropBrush());
            b.Properties.InsertScalar("Soft.BlurAmount", blur);
            return b;
        }
    }

    // Clarity and pointer light, as picked in Settings
    static class LiquidLook
    {
        // 0 clear, 1 balanced, 2 dense
        public static int Clarity = 1;
        // Rim light follows the pointer
        public static bool CursorOn;

        public static void SetClarity(string name) { Clarity = name == "bening" ? 0 : name == "pekat" ? 2 : 1; }
    }
}
