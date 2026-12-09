using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Tepi
{
    // Bar atas in Liquid: the island's glass
    partial class Island
    {
        sealed partial class TopBar
        {
            DockFrost liquid;
            DockPlate liquidPlate;
            bool barExcluded, liquidWas;
            string liquidKey;
            // Worst grey under the bar's text
            int barWorst = -1;

            bool LiquidBar { get { return isle.LiquidOn; } }

            // Capture thread only while the bar shows
            void SyncLiquid()
            {
                if (closing || IsDisposed || !IsHandleCreated) return;
                bool on = LiquidBar;
                if (on != barExcluded && Native.SetWindowDisplayAffinity(Handle, on ? Native.WDA_EXCLUDEFROMCAPTURE : 0)) barExcluded = on;
                if (on != liquidWas)
                {
                    liquidWas = on;
                    // Wallpaper glass only outside Liquid
                    RefreshWall(true);
                    drawnSig = "";
                }
                if (!on || !barExcluded || !shown || (slide <= 0 && slideTo <= 0) || cw <= 0) { StopLiquid(!on || !barExcluded); return; }
                if (liquid == null)
                {
                    liquid = new DockFrost(pl => { try { BeginInvoke(new Action(() => TakeLiquid(pl))); } catch (Exception) { pl.Dispose(); } }) { TextPlate = false, ImageVeil = 1f };
                    liquidKey = null;
                    liquid.Start();
                }
                var r = new Rectangle(mon.Left, Top0, cw, ch);
                string key = r + "|" + Ink.Base.Bg.ToArgb() + "|" + Ink.Light + "|" + LiquidLook.Gen + "|" + scale;
                if (key == liquidKey) return;
                liquidKey = key;
                liquid.Pad = LiquidLook.Reach(scale);
                liquid.Request(r, Ink.Base.Bg, Ink.Light, true, BarShape(), scale);
            }

            // Hidden keeps the last plate; off frees it
            void StopLiquid(bool drop)
            {
                if (liquid != null) { liquid.Stop(); liquid = null; }
                liquidKey = null;
                if (drop && liquidPlate != null) { liquidPlate.Dispose(); liquidPlate = null; }
            }

            // Screen edges: only the bottom bends
            GlassShape BarShape()
            {
                const float far = 20000;
                return GlassShape.Round(RectangleF.FromLTRB(-far, -far, cw + far, ch), 0);
            }

            void TakeLiquid(DockPlate pl)
            {
                if (closing || IsDisposed || !LiquidBar || liquid == null) { pl.Dispose(); return; }
                float extra = TextGuard(pl.Image);
                if (extra > 0.01f)
                    using (var vg = Graphics.FromImage(pl.Image))
                    using (var b = new SolidBrush(Ink.A(Ink.Base.Bg, extra))) vg.FillRectangle(b, 0, 0, pl.Image.Width, pl.Image.Height);
                var old = liquidPlate;
                liquidPlate = pl;
                if (old != null) old.Dispose();
                Render();
            }

            // Least extra veil for weakest ink
            float TextGuard(Bitmap img)
            {
                int w = img.Width, h = img.Height, y0 = h / 5, y1 = h * 3 / 4;
                barWorst = -1;
                if (w < 4 || y1 <= y0) return 0;
                var d = img.LockBits(new Rectangle(0, y0, w, y1 - y0), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                var row = new int[w];
                bool lightText = GlassInk.BrightInk;
                double lim = GlassInk.Limit(false);
                double worstL = lightText ? -1 : 2;
                int worst = 0;
                for (int y = 0; y < y1 - y0; y += 2)
                {
                    System.Runtime.InteropServices.Marshal.Copy(d.Scan0 + y * d.Stride, row, 0, w);
                    for (int x = 0; x < w; x += 2)
                    {
                        int c = row[x];
                        double l = Lum((c >> 16) & 255, (c >> 8) & 255, c & 255);
                        if (lightText ? l > worstL : l < worstL) { worstL = l; worst = c; }
                    }
                }
                img.UnlockBits(d);
                barWorst = GlassInk.Enc(worstL);
                if (lightText ? worstL <= lim : worstL >= lim) return 0;
                var bg = Ink.Base.Bg;
                float lo = 0, hi = 0.85f;
                for (int i = 0; i < 10; i++)
                {
                    float e = (lo + hi) / 2;
                    double l = Lum(Mix((worst >> 16) & 255, bg.R, e), Mix((worst >> 8) & 255, bg.G, e), Mix(worst & 255, bg.B, e));
                    if (lightText ? l <= lim : l >= lim) hi = e; else lo = e;
                }
                barWorst = GlassInk.Enc(Lum(Mix((worst >> 16) & 255, bg.R, hi), Mix((worst >> 8) & 255, bg.G, hi), Mix(worst & 255, bg.B, hi)));
                return hi;
            }

            static double Mix(int a, int b, float e) { return a + (b - a) * e; }

            static double Lum(double r, double g, double b) { return 0.2126 * Lin(r) + 0.7152 * Lin(g) + 0.0722 * Lin(b); }

            static double Lin(double v) { v /= 255; return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); }

            // Something moved behind the bar
            public void Nudge() { if (liquid != null) liquid.Nudge(); }

            // Plate, or a plain veil until it comes
            bool DrawLiquid()
            {
                if (!LiquidBar || !barExcluded) return false;
                var pl = liquidPlate;
                if (pl == null) { g.FillRectangle(p.B(Ink.A(Ink.Base.Bg, 0.62f)), 0, 0, cw, ch); return true; }
                var mode = g.CompositingMode;
                g.CompositingMode = CompositingMode.SourceCopy;
                g.DrawImageUnscaled(pl.Image, pl.Rect.X - mon.Left, pl.Rect.Y - Top0);
                g.CompositingMode = mode;
                return true;
            }
        }
    }
}
