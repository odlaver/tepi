using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

namespace Tepi
{
    partial class Island
    {
        sealed partial class DockWindow
        {
            // Closed pin icon alpha
            const float DimA = 0.7f;
            bool markClear;
            readonly Dictionary<string, Bitmap> restDim = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase), bigDim = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
            ImageAttributes fadeAttr;
            ColorMatrix fadeMatrix;
            DockApp stateApp;
            string stateName = "", stateText = "";
            int stateCount = -1;
            bool stateEn;

            void ReadMark() { markClear = S.Get("dockbar.mark", "jelas") != "klasik"; }

            // Closed pin dim; hover lifts it
            float DimOf(DockApp a, float hot)
            {
                return markClear && a.Pinned ? (1 - Opened(a)) * (1 - Ease.Clamp01(hot)) : 0;
            }

            // Spring dips below 1: stays open
            static float Opened(DockApp a) { return Ease.Clamp01(a.Dot.Value / 0.9f); }

            // Divider after the pinned apps
            void AddPinSep()
            {
                if (!markClear) return;
                int last = -1;
                for (int i = 0; i < slots.Count; i++) if (slots[i].App != null && slots[i].App.Pinned) last = i;
                if (last < 0) return;
                float show = 0;
                for (int i = last + 1; i < slots.Count; i++) if (slots[i].App != null) show = Math.Max(show, slots[i].Show);
                if (show < 0.01f) return;
                slots.Insert(last + 1, new Slot { Id = "sepPin", Sep = true, Show = show });
            }

            // Filled open, outlined closed tiles
            void AppPlate(RectangleF plate, float hot, float down, float alpha, DockApp a)
            {
                if (!markClear) { Plate(plate, hot, down, alpha); return; }
                float v = a.Dot.Value, open = a.Pinned ? Opened(a) : 1, focus = Ease.Clamp01(v - 1);
                float fillK = Math.Max(open, hot);
                float al = Ease.Clamp01(alpha);
                Color baseFill = Ink.Mix(p.T.Fill, Ink.A(p.T.Fill, 2f), focus);
                // Hover stays above the front fill
                Color c = Ink.Mix(Ink.Mix(baseFill, Ink.A(p.T.FillHover, 1 + 0.6f * focus), hot), p.T.FillPressed, down);
                float radius = Math.Min(plate.Width, plate.Height) * 0.3f;
                p.Alpha = al * fillK;
                p.FillRound(plate, radius, c);
                if (fillK < 0.99f)
                {
                    p.Alpha = al * (1 - fillK);
                    p.StrokeRound(Inset(plate, 0.5f), radius, Ink.A(p.T.Line, 1.8f), 1f);
                }
                p.Alpha = 1;
            }

            // Dots per window, bars when front
            void IndicatorClear(DockApp a, RectangleF r, float v)
            {
                float open = Ease.Clamp01(v), focus = Ease.Clamp01(v - 1);
                float cx = r.X + r.Width / 2, cy = barBottom - MarkUp;
                int n = iconSize < 36 ? 1 : Math.Min(3, Math.Max(1, a.Wins.Count));
                const float dot = 5.4f;
                // Front segments stay clearly longer
                float bar = Math.Max(8f, (16f + (n - 1)) / n), gap = 3.2f - 0.8f * focus;
                float w = dot + (bar - dot) * focus, h = dot - 1.4f * focus;
                float x = cx - (n * w + (n - 1) * gap) / 2;
                Color c = Ink.A(a.Attention ? p.T.AccentText : p.T.Text, open);
                // Dark rim on bright glass
                bool rim = onGlass;
                Color rimC = Ink.A(Ink.Base.Bg, 0.45f * open);
                for (int i = 0; i < n; i++)
                {
                    var m = new RectangleF(x, cy - h / 2, w, h);
                    if (rim) p.FillRound(V2R(Inset(m, -1.2f)), (h + 2.4f) / 2, rimC);
                    MarkDot(a, V2R(m), h / 2, c);
                    x += w + gap;
                }
            }

            // Name with open state
            string StateLabel(DockApp a)
            {
                if (a.AwayOnly) return AwayLabel(a);
                if (!markClear || (!a.Pinned && !a.Running)) return a.Name;
                int n = a.Running ? a.Wins.Count : 0;
                if (stateApp == a && stateCount == n && stateEn == Lang.English && stateName == a.Name) return stateText;
                stateApp = a;
                stateCount = n;
                stateEn = Lang.English;
                stateName = a.Name;
                stateText = a.Name + " · " + (n == 0 ? Lang.T("Belum dibuka") : n == 1 ? Lang.T("Terbuka") : Lang.F("Terbuka · {0} jendela", n));
                return stateText;
            }

            // Closed pin copy at DimA
            static Bitmap BakeDim(Bitmap src, int px)
            {
                var bmp = new Bitmap(px, px, PixelFormat.Format32bppPArgb);
                using (var bg = Graphics.FromImage(bmp))
                using (var ia = new ImageAttributes())
                {
                    ia.SetColorMatrix(new ColorMatrix { Matrix33 = DimA });
                    bg.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    bg.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                    bg.DrawImage(src, new Rectangle(0, 0, px, px), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, ia);
                }
                return bmp;
            }

            // One reused fade attribute set
            ImageAttributes Fade(float a)
            {
                if (fadeAttr == null) { fadeAttr = new ImageAttributes(); fadeMatrix = new ColorMatrix(); }
                fadeMatrix.Matrix33 = Ease.Clamp01(a);
                fadeAttr.SetColorMatrix(fadeMatrix);
                return fadeAttr;
            }

            void ForgetDim(string key)
            {
                Bitmap b;
                if (restDim.TryGetValue(key, out b) && b != null) b.Dispose();
                restDim.Remove(key);
                if (bigDim.TryGetValue(key, out b) && b != null) b.Dispose();
                bigDim.Remove(key);
            }

            void FreeDim()
            {
                foreach (var b in restDim.Values) if (b != null) b.Dispose();
                foreach (var b in bigDim.Values) if (b != null) b.Dispose();
                restDim.Clear();
                bigDim.Clear();
                if (fadeAttr != null) { fadeAttr.Dispose(); fadeAttr = null; }
            }
        }
    }
}
