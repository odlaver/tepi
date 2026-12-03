using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Tepi
{
    // Liquid: outline, shadow, Windows switches
    partial class Island
    {
        // Windows wants no transparency
        bool winPlainGlass;
        IntPtr powerSaver;
        static readonly Guid SaverGuid = new Guid("E00958C0-C213-4ACE-AC77-FECCED2EEEA5");

        bool FollowWinOn { get { return settings.GetBool("glass.followwin", false); } }

        // Glass settings into the shared look
        void LoadGlassLook()
        {
            LiquidLook.SetClarity(settings.Get("glass.clarity", "seimbang"));
            LiquidLook.CursorOn = settings.GetBool("glass.cursor", false);
            FollowWindows();
        }

        // Plates redo with new look
        void GlassLookChanged()
        {
            ResetFrost();
            if (dockWin != null) dockWin.Changed();
            if (lyricWin != null && !lyricWin.IsDisposed) lyricWin.Reglass();
            Kick();
        }

        // Follow Windows transparency, contrast, saver
        void FollowWindows()
        {
            bool on = FollowWinOn;
            if (on && powerSaver == IntPtr.Zero && IsHandleCreated) powerSaver = PowerNotice(SaverGuid);
            else if (!on && powerSaver != IntPtr.Zero)
            {
                Native.UnregisterPowerSettingNotification(powerSaver);
                powerSaver = IntPtr.Zero;
            }
            if (!on) DockFrost.Slow = false;
            bool plain = on && WindowsWantsPlain();
            if (plain == winPlainGlass) return;
            winPlainGlass = plain;
            ApplyGlass();
            ResetFrost();
            if (dockWin != null) dockWin.Changed();
            Kick();
        }

        static bool WindowsWantsPlain()
        {
            if (SystemInformation.HighContrast) return true;
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object v = k == null ? null : k.GetValue("EnableTransparency");
                    return v is int && (int)v == 0;
                }
            }
            catch (Exception) { return false; }
        }

        // Battery saver notice
        bool SaverNotice(Guid setting, IntPtr data)
        {
            if (setting != SaverGuid) return false;
            DockFrost.Slow = FollowWinOn && Marshal.ReadInt32(data, 20) != 0;
            return true;
        }

        // Pointer light: frame per real move
        PointF glowDrawn = new PointF(-1000, -1000);

        void GlowMoved()
        {
            if (!LiquidLook.CursorOn || !LiquidOn) return;
            if (Math.Abs(mouse.X - glowDrawn.X) + Math.Abs(mouse.Y - glowDrawn.Y) < 1.5f) return;
            Kick();
        }

        void DrawGlow(GraphicsPath path)
        {
            if (!LiquidLook.CursorOn || !LiquidOn || !pointerOver) return;
            glowDrawn = mouse;
            LiquidLook.CursorGlow(g, path, mouse, 70, Ink.Light);
        }

        Plate plateAhead;

        // Panel glass fetched on hover waits for the panel
        bool HoldAhead(Plate incoming)
        {
            bool open = current == View.Panel || expanded;
            if (open || !incoming.Job.Panel || !incoming.Job.Liquid)
            {
                if (!open && plateAhead != null) { plateAhead.Dispose(); plateAhead = null; }
                return false;
            }
            if (plateAhead != null) plateAhead.Dispose();
            plateAhead = incoming;
            return true;
        }

        void UseAhead()
        {
            var a = plateAhead;
            if (a == null || !(current == View.Panel || expanded)) return;
            plateAhead = null;
            AcceptPlate(a);
        }

        // Capture with rim margin, this monitor
        Rectangle GlassRoom(Rectangle r)
        {
            int pad = LiquidLook.Reach(scale);
            var big = Rectangle.Inflate(r, pad, pad);
            if (DockFrost.Backdrop != null) return big;
            var inside = Rectangle.Intersect(big, monitorPx);
            return inside.IsEmpty ? r : Rectangle.Union(inside, r);
        }

        // Shadow deeper over bright backdrops
        static float GlassShadow(float lum)
        {
            if (lum < 0) return 1;
            float k = (lum - 0.18f) / 0.5f;
            k = k < 0 ? 0 : k > 1 ? 1 : k;
            // Five steps keep the shadow caches small
            return (float)Math.Round(k * k * (3 - 2 * k) * 4) / 4;
        }

        // Liquid shadow strength for this shell
        float IslandShade(float h)
        {
            var pl = plate;
            float k = GlassShadow(pl != null && pl.Job.Liquid ? pl.Lum : -1);
            // Faint shadow stays over dark
            return Math.Max(0.25f, k);
        }

        // Pill tone change: old glass fades
        Plate fadeFrom;
        DateTime fadeUtc;
        const double FadeSecs = 0.2;

        bool FadeFrom(Plate old, Plate incoming)
        {
            if (!old.Job.Liquid || !incoming.Job.Liquid || old.Job.Panel || incoming.Job.Panel || Math.Abs(old.Lum - incoming.Lum) < 0.06f || Anim.Reduced) return false;
            DropFade();
            fadeFrom = old;
            fadeUtc = DateTime.UtcNow;
            return true;
        }

        void DropFade()
        {
            if (fadeFrom != null) fadeFrom.Dispose();
            fadeFrom = null;
        }

        bool GlassFading(DateTime now) { return fadeFrom != null && (now - fadeUtc).TotalSeconds < FadeSecs + 0.05; }

        // Both plates, new one fading in
        bool FadeGlass(RectangleF bounds)
        {
            var old = fadeFrom;
            if (old == null) return false;
            double k = (DateTime.UtcNow - fadeUtc).TotalSeconds / FadeSecs;
            if (k >= 1) { DropFade(); return false; }
            var pl = plate;
            int ox = old.Job.Left - frameLeft, oy = old.Job.Top - frameTop, nx = pl.Job.Left - frameLeft, ny = pl.Job.Top - frameTop;
            BlitPart(old.Base, ox, oy, bounds);
            var st = g.Save();
            g.ResetTransform();
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            using (var ia = new System.Drawing.Imaging.ImageAttributes())
            {
                ia.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = (float)(k * k * (3 - 2 * k)) });
                int x0 = Math.Max(nx, (int)Math.Floor(bounds.X * scale) - 2), y0 = Math.Max(ny, (int)Math.Floor(bounds.Y * scale) - 2);
                int x1 = Math.Min(nx + pl.Base.Width, (int)Math.Ceiling(bounds.Right * scale) + 2), y1 = Math.Min(ny + pl.Base.Height, (int)Math.Ceiling(bounds.Bottom * scale) + 2);
                if (x1 > x0 && y1 > y0) g.DrawImage(pl.Base, new Rectangle(x0, y0, x1 - x0, y1 - y0), x0 - nx, y0 - ny, x1 - x0, y1 - y0, GraphicsUnit.Pixel, ia);
            }
            g.Restore(st);
            return true;
        }

        partial class PrefsWindow
        {
            // Rows under Material
            void GlassRows(Action<KitRow> add, string mat)
            {
                if (mat == "liquid")
                {
                    string c = settings.Get("glass.clarity", "seimbang");
                    add(Row(Lang.T("Tingkat bening"), Lang.T("Bening memberi pelat tipis di bawah teks agar tetap terbaca"),
                        Seg(new[] { Lang.T("Bening"), Lang.T("Seimbang"), Lang.T("Pekat") }, c == "bening" ? 0 : c == "pekat" ? 2 : 1,
                            i => island.SetChoice("glass.clarity", i == 0 ? "bening" : i == 2 ? "pekat" : "seimbang"))));
                    add(Row(Lang.T("Kilau ikut kursor"), Lang.T("Tepi kaca menyala di dekat kursor; tiap gerak kursor di atas kaca menggambar ulang, sekitar 0,4 ms"), Switch("glass.cursor", false, on =>
                    {
                        settings.Set("glass.cursor", on);
                        settings.Save();
                        LiquidLook.CursorOn = on;
                    })));
                }
                if (mat != "solid")
                    add(Row(Lang.T("Ikuti Windows"), Lang.T("Hitam saat efek transparansi mati atau kontras tinggi; kaca diperbarui lebih jarang saat Penghemat baterai"), Switch("glass.followwin", false, on =>
                    {
                        settings.Set("glass.followwin", on);
                        settings.Save();
                        island.FollowWindows();
                        BeginInvoke(new Action(Relayout));
                    })));
            }
        }
    }
}
