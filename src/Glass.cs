using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;

namespace Tepi
{
    // Material: live glass, or a solid body
    partial class Island
    {
        // Locked or screen off
        volatile bool dormant;
        // Kept out of captures right now
        bool excluded;

        // liquid, frost, or solid; glass=0 means solid
        string MaterialName { get { return winPlainGlass ? "solid" : MaterialChoice; } }

        // The user's pick, before Windows overrides it
        string MaterialChoice
        {
            get
            {
                string m = settings.Get("material", "");
                if (m == "liquid" || m == "frost" || m == "solid") return m;
                return settings.GetBool("glass", true) ? "liquid" : "solid";
            }
        }

        // Live glass; the solid look otherwise
        bool GlassOn { get { return PaneOn; } }
        // One rule for every Tepi window
        public bool HideFromCapture { get { return !ShowInCapture || PrompterOn || Sharing; } }
        // Island centre; shift is percent of free half-width
        volatile int shiftPct;
        int CenterX(Rectangle mon)
        {
            if (stage != null && stage.Aside) return StageMid(mon);
            float free = Math.Max(0, mon.Width / 2f - (BaseHalf + Pad) * scale);
            return mon.Left + mon.Width / 2 + (int)Math.Round(shiftPct / 100f * free);
        }

        // Window left edge, clamped to monitor
        int WindowLeft(int pxW)
        {
            var mon = monitorPx;
            int left = CenterX(mon) - pxW / 2;
            return Math.Max(mon.Left, Math.Min(mon.Right - pxW, left));
        }

        void StartGlass()
        {
            LoadGlassLook();
            ApplyGlass();
        }

        void ApplyGlass()
        {
            CheckPane();
            bool hide = HideFromCapture;
            if (hide != excluded)
            {
                if (CaptureGuard.Exclude(Handle, hide)) excluded = hide;
                if (pane != null) CaptureGuard.Exclude(pane.Handle, excluded);
            }
            if (dockWin != null) dockWin.Guard();
            if (topBar != null) topBar.Guard();
            if (lyricWin != null && !lyricWin.IsDisposed) lyricWin.Guard();
            Kick();
        }

        // Pointer near: the panel may open any moment
        DateTime openSoonUtc;

        void ReadyPanel()
        {
            WarmTabs();
            openSoonUtc = DateTime.UtcNow.AddSeconds(2);
            if (GrowCanvas()) Kick();
        }

        // Hole over live glass, or the solid body
        void FillSurface(GraphicsPath path, RectangleF bounds, Tone tone)
        {
            if (paneFrame)
            {
                if (ReferenceEquals(tone, Ink.Base)) HoldGlass(path);
                else FillOver(path, bounds, tone);
                return;
            }
            // No rim across the bubble's join
            bool joined = bridgeOn && bounds == shell;
            if (joined) bridgeOn = false;
            g.FillPath(p.B(tone.Bg), path);
            RimOutside(path, bounds, tone.Bg.R > 128, joined);
        }

        void RimOutside(GraphicsPath path, RectangleF bounds, bool light, bool joined)
        {
            if (!joined) { DrawRim(path, bounds, light, true); return; }
            var st = g.Save();
            g.SetClip(bridge, CombineMode.Exclude);
            DrawRim(path, bounds, light, true);
            g.Restore(st);
        }

        static int InnerLightAlpha(bool light) { return light ? 46 : 17; }

        LinearGradientBrush lightBrush, rimBrush;
        Pen rimPen;
        readonly Blend rimBlend = new Blend(4);
        readonly Color[] glassPair = new Color[2];

        static LinearGradientBrush Vertical()
        {
            return new LinearGradientBrush(new RectangleF(0, 0, Ink.GradientSpan, Ink.GradientSpan), Color.White, Color.White, LinearGradientMode.Horizontal) { WrapMode = WrapMode.TileFlipXY };
        }

        // Turned a quarter: reset drops Vertical's rotation
        static void MapDown(LinearGradientBrush b, float y, float h)
        {
            b.ResetTransform();
            b.TranslateTransform(0, y);
            b.ScaleTransform(1, Math.Max(0.01f, h) / Ink.GradientSpan);
            b.RotateTransform(90);
        }

        // Soft light over the top third
        void InnerLight(RectangleF b, bool light)
        {
            if (lightBrush == null) lightBrush = Vertical();
            // Stops above the panel's first row
            float hl = Math.Min(b.Height * 0.35f, PanelTop - 8);
            glassPair[0] = Color.FromArgb((int)(InnerLightAlpha(light) * p.Alpha), 255, 255, 255);
            glassPair[1] = Color.FromArgb(0, 255, 255, 255);
            lightBrush.LinearColors = glassPair;
            MapDown(lightBrush, b.Y, hl);
            g.FillRectangle(lightBrush, b.X, b.Y, b.Width, hl);
        }

        // Rim: bright top, thin sides, lip
        void DrawRim(GraphicsPath path, RectangleF bounds, bool light, bool solid)
        {
            if (solid && light) { g.DrawPath(p.P(Color.FromArgb(30, 0, 0, 0), 1f), path); return; }
            if (rimBrush == null)
            {
                rimBrush = Vertical();
                rimPen = new Pen(Color.White, 1f);
                rimBlend.Positions = new[] { 0f, 0.4f, 0.72f, 1f };
                rimBlend.Factors = new[] { 0f, 1f, 1f, 0f };
            }
            int top = solid ? 46 : light ? 190 : 102, side = solid ? 10 : light ? 56 : 20, lip = solid ? 22 : light ? 120 : 41;
            float y = bounds.Y - 1, h = bounds.Height + 2;
            rimBlend.Positions[1] = Math.Max(0.05f, Math.Min(0.6f, Math.Min(26f, h * 0.4f) / h));
            rimBlend.Factors[3] = (top - lip) / (float)(top - side);
            rimBrush.Blend = rimBlend;
            glassPair[0] = Rim(top);
            glassPair[1] = Rim(side);
            rimBrush.LinearColors = glassPair;
            MapDown(rimBrush, y, h);
            rimPen.Brush = rimBrush;
            g.DrawPath(rimPen, path);
        }

        Color Rim(int alpha) { return Color.FromArgb(Math.Max(0, Math.Min(255, (int)(alpha * p.Alpha))), 255, 255, 255); }

        // TEPI_DUMP: frames, since glass skips screenshots
        static readonly string dumpDir = Environment.GetEnvironmentVariable("TEPI_DUMP");
        DateTime nextDumpUtc;
        Rectangle dumpAt;
        int dumpBusy;

        // Outside frame timing; PNG encoding off-thread
        void DumpFrame()
        {
            if (dumpDir == null || dumpAt.Width <= 0 || DateTime.UtcNow < nextDumpUtc) return;
            if (Interlocked.CompareExchange(ref dumpBusy, 1, 0) != 0) return;
            nextDumpUtc = DateTime.UtcNow.AddMilliseconds(250);
            Bitmap bmp = null;
            try
            {
                var r = dumpAt;
                bmp = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppArgb);
                using (var dg = Graphics.FromImage(bmp))
                {
                    dg.CopyFromScreen(r.X, r.Y, 0, 0, r.Size);
                    dg.DrawImage(canvas, new Rectangle(0, 0, r.Width, r.Height), new Rectangle(0, 0, r.Width, r.Height), GraphicsUnit.Pixel);
                }
            }
            catch (Exception ex)
            {
                Log.Write("dump: " + ex.Message);
                if (bmp != null) bmp.Dispose();
                dumpBusy = 0;
                return;
            }
            string name = current == View.Panel ? "panel-" + PageNames[page] : current.ToString();
            var shot = bmp;
            // The island alone, alpha kept
            var raw = canvas.Clone(new Rectangle(0, 0, dumpAt.Width, dumpAt.Height), PixelFormat.Format32bppArgb);
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    Directory.CreateDirectory(dumpDir);
                    shot.Save(Path.Combine(dumpDir, "latest.png"), ImageFormat.Png);
                    shot.Save(Path.Combine(dumpDir, name + ".png"), ImageFormat.Png);
                    raw.Save(Path.Combine(dumpDir, "raw-" + name + ".png"), ImageFormat.Png);
                }
                catch (Exception ex) { Log.Write("dump: " + ex.Message); }
                finally { shot.Dispose(); raw.Dispose(); dumpBusy = 0; }
            });
        }
    }
}
