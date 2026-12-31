using System;
using System.Collections.Generic;
using System.Drawing;
using Windows.UI.Composition;

namespace Tepi
{
    // One glass recipe, readable over any backdrop
    sealed class GlassLook
    {
        // Colour, brightness, lift per density stop
        static readonly float[] Stops = { 0, 35, 70, 100 };
        static readonly float[] DarkS = { 0.84f, 0.76f, 0.5f, 0.18f }, DarkK = { 0.29f, 0.25f, 0.17f, 0.05f }, DarkLift = { 0.042f, 0.06f, 0.075f, 0.08f };
        static readonly float[] LightS = { 0.72f, 0.62f, 0.45f, 0.15f }, LightK = { 0.36f, 0.29f, 0.18f, 0.05f }, LightBase = { 0.62f, 0.69f, 0.8f, 0.93f };
        static readonly float[] Blurs = { 4.5f, 9, 16, 18 }, Deeps = { 0.26f, 0.36f, 0.3f, 0.2f };

        static float At(float[] v, int density)
        {
            int i = 1;
            while (i < Stops.Length - 1 && density > Stops[i]) i++;
            return v[i - 1] + (v[i] - v[i - 1]) * Ease.Clamp01((density - Stops[i - 1]) / (Stops[i] - Stops[i - 1]));
        }

        // Edge ring keeps the backdrop nearly raw
        const float EdgeK = 0.8f, StillK = 0.95f;

        public readonly bool Dark, Ring;
        public readonly float Blur;
        // Tall surfaces take more of this
        public readonly float Deep;
        public readonly Color Veil, Tint;
        // Plain tint while a film plays below
        public readonly Color Still;
        // Alphas: top, bounce, inner line, rim
        public readonly int Sheen, Bounce, Inner, RimTop, RimSide, RimLip, Glow;
        // Drop shadow strength
        public readonly float Shade;
        // Worst grey the text can meet
        public readonly int Worst;
        readonly float[] body, plain;
        CompositionEffectFactory bodyFx;

        static readonly Dictionary<string, GlassLook> made = new Dictionary<string, GlassLook>();
        // Last look per user: island, dock, lyrics
        struct Held { public GlassLook Look; public Tone Tone; public int Density; public bool Ring; }
        static readonly Held[] last = new Held[3];

        // The look for this theme and density
        public static GlassLook For(Tone t, int density, bool ring, int user)
        {
            var h = last[user];
            if (h.Look != null && ReferenceEquals(t, h.Tone) && density == h.Density && ring == h.Ring) return h.Look;
            string key = t.Bg.ToArgb() + "|" + t.Text.ToArgb() + "|" + density + "|" + ring + "|" + TextLook.Strong;
            GlassLook g;
            if (!made.TryGetValue(key, out g)) made[key] = g = new GlassLook(t, density, ring);
            last[user] = new Held { Look = g, Tone = t, Density = density, Ring = ring };
            return g;
        }

        // Compiled effects die with their compositor
        public static void Forget()
        {
            foreach (var g in made.Values) if (g.bodyFx != null) g.bodyFx.Dispose();
            made.Clear();
            Array.Clear(last, 0, last.Length);
        }

        GlassLook(Tone t, int density, bool ring)
        {
            Dark = t.IsDark;
            Ring = ring;
            Blur = At(Blurs, density) * (ring ? 1 : 1.3f);
            Deep = At(Deeps, density);
            Sheen = Dark ? 20 : 80;
            Bounce = Dark ? 12 : 26;
            Inner = !ring ? 0 : Dark ? 26 : 12;
            RimTop = ring ? (Dark ? 200 : 255) : Dark ? 90 : 190;
            RimSide = ring ? (Dark ? 38 : 110) : Dark ? 22 : 70;
            RimLip = ring ? (Dark ? 118 : 220) : Dark ? 40 : 130;
            Glow = Dark ? 26 : 70;
            Shade = Dark ? 0.8f : 0.5f;
            float s = At(Dark ? DarkS : LightS, density), k = At(Dark ? DarkK : LightK, density);
            var bg = new[] { t.Bg.R / 255f, t.Bg.G / 255f, t.Bg.B / 255f };
            var c = new float[3];
            for (int i = 0; i < 3; i++) c[i] = Dark ? bg[i] * 0.9f + (1 - bg[i]) * At(DarkLift, density) : bg[i] * At(LightBase, density);
            Veil = Dark ? Color.FromArgb(255, Byte(c[0]), Byte(c[1]), Byte(c[2])) : Color.FromArgb(255, t.Bg);
            // Tighten until the faintest text ink reads
            for (int i = 0; ; i++)
            {
                Worst = WorstOf(Matrix(s, k, c), Sheen / 255f, Dark);
                if (i == 24 || (Dark ? Worst <= GlassInk.Edge : Worst >= GlassInk.Edge)) break;
                s *= 0.95f;
                k *= 0.94f;
                if (!Dark) for (int j = 0; j < 3; j++) c[j] += (bg[j] - c[j]) * 0.05f;
            }
            plain = Matrix(s, k, c);
            // Same brightness over a middling backdrop
            float mid = Dark ? 0.3f : 0.7f, lift = (k - 1 + StillK) * mid;
            Still = Color.FromArgb(Byte(StillK), Byte((c[0] + lift) / StillK), Byte((c[1] + lift) / StillK), Byte((c[2] + lift) / StillK));
            float e = Dark ? 0.06f : 0.19f;
            int grey = Byte(e / (1 - EdgeK));
            Tint = Color.FromArgb(Byte(1 - EdgeK), grey, grey, grey);
            if (ring)
            {
                // Undo the ring's tint first
                for (int i = 0; i < 3; i++) c[i] -= k * e / EdgeK;
                s /= EdgeK;
                k /= EdgeK;
            }
            body = Matrix(s, k, c);
        }

        static int Byte(float v) { return (int)Math.Round(Math.Max(0, Math.Min(1, v)) * 255); }

        // Row per channel, offset last
        // Alpha one: blur fades at edges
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

        // Same recipe for GDI+ pictures
        public System.Drawing.Imaging.ColorMatrix Wash(float alpha)
        {
            var m = plain;
            return new System.Drawing.Imaging.ColorMatrix(new[]
            {
                new[] { m[0], m[1], m[2], 0, 0 }, new[] { m[4], m[5], m[6], 0, 0 }, new[] { m[8], m[9], m[10], 0, 0 },
                new[] { 0, 0, 0, alpha, 0 }, new[] { m[16], m[17], m[18], 0, 1 }
            });
        }

        public CompositionEffectBrush Body(Compositor comp, float scale)
        {
            float blur = Blur * scale;
            if (bodyFx == null) bodyFx = GlassHost.Frost(blur, body);
            var b = bodyFx.CreateBrush();
            b.SetSourceParameter("bd", comp.CreateBackdropBrush());
            b.Properties.InsertScalar("Soft.BlurAmount", blur);
            return b;
        }
    }

    // Density and pointer light settings
    static class LiquidLook
    {
        // 0 clear to 100 nearly solid
        public const int Usual = 35;
        public static int Island = Usual, Dock = Usual;
        // Rim light follows the pointer
        public static bool CursorOn;

        public static void Read(Settings s)
        {
            // Old three-step choice, once
            string old = s.Get("glass.clarity", null);
            if (old != null)
            {
                string v = old == "bening" ? "0" : old == "pekat" ? "70" : "35";
                foreach (var k in new[] { "glass.island", "glass.dock" }) if (s.Get(k, null) == null) s.Set(k, v);
                s.Remove("glass.clarity");
                s.Save();
            }
            Island = Percent(s.Get("glass.island", null));
            Dock = Percent(s.Get("glass.dock", null));
        }

        static int Percent(string v)
        {
            int n;
            return int.TryParse(v, out n) ? Math.Max(0, Math.Min(100, n)) : Usual;
        }
    }
}
