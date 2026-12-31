using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace Tepi
{
    // Own icons for Dock apps and Start, kept as PNG in the data folder
    partial class Island
    {
        internal static string IconDir { get { return Path.Combine(Settings.Dir, "icons"); } }

        internal static string StartIconPath { get { return Path.Combine(IconDir, "start.png"); } }

        internal static string CustomIconPath(string key)
        {
            using (var sha = SHA1.Create())
            {
                var hash = sha.ComputeHash(Encoding.UTF8.GetBytes((key ?? "").ToLowerInvariant()));
                var sb = new StringBuilder();
                for (int i = 0; i < 8; i++) sb.Append(hash[i].ToString("x2"));
                return Path.Combine(IconDir, sb.ToString() + ".png");
            }
        }

        static readonly string[] PictureExts = { ".png", ".jpg", ".jpeg", ".bmp", ".gif" };

        internal const string IconFilter = "Gambar, ikon, atau program|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico;*.exe;*.dll;*.lnk";

        // Picture, icon file or program: one square PNG
        internal static bool SaveCustomIcon(string source, string dest)
        {
            try
            {
                Bitmap src = null;
                string ext = Path.GetExtension(source).ToLowerInvariant();
                if (Array.IndexOf(PictureExts, ext) >= 0)
                {
                    var info = new FileInfo(source);
                    if (!info.Exists || info.Length > 20 * 1024 * 1024) return false;
                    using (var ms = new MemoryStream(File.ReadAllBytes(source)))
                    using (var img = Image.FromStream(ms)) src = new Bitmap(img);
                }
                else src = ShellApp.Icon(source, 256);
                if (src == null) return false;
                using (src)
                using (var sq = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(sq))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        float k = Math.Min(256f / src.Width, 256f / src.Height);
                        float w = src.Width * k, h = src.Height * k;
                        g.DrawImage(src, new RectangleF((256 - w) / 2, (256 - h) / 2, w, h));
                    }
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    sq.Save(dest, ImageFormat.Png);
                }
                return true;
            }
            catch (Exception ex) { Log.Write("icon pick: " + ex.Message); return false; }
        }

        // Read whole, so the file stays free
        internal static Bitmap LoadCustomIcon(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                using (var ms = new MemoryStream(File.ReadAllBytes(path)))
                using (var img = Image.FromStream(ms)) return new Bitmap(img);
            }
            catch (Exception ex) { Log.Write("icon load: " + ex.Message); return null; }
        }

        // dockbar.neaticons: square icons get rounded corners matching the plate,
        // and icons drawn small inside a big canvas are trimmed and scaled up
        internal static Bitmap NeatIcon(Bitmap src)
        {
            if (src == null || src.Width < 8 || src.Height < 8) return src;
            try
            {
                int w = src.Width, h = src.Height;
                int[] px = new int[w * h];
                using (var copy = new Bitmap(w, h, PixelFormat.Format32bppArgb))
                {
                    using (var cg = Graphics.FromImage(copy)) cg.DrawImage(src, new Rectangle(0, 0, w, h));
                    var bd = copy.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    System.Runtime.InteropServices.Marshal.Copy(bd.Scan0, px, 0, px.Length);
                    copy.UnlockBits(bd);
                }
                // Visible content box
                int l = w, t = h, r = -1, b = -1;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        if (((px[y * w + x] >> 24) & 0xFF) > 24) { if (x < l) l = x; if (x > r) r = x; if (y < t) t = y; if (y > b) b = y; }
                if (r < l || b < t) return src;
                int cw = r - l + 1, ch = b - t + 1;
                // Full tile: content is square-ish and opaque near all four corners
                Func<int, int, bool> solid = (x, y) => ((px[y * w + x] >> 24) & 0xFF) > 200;
                int ix = Math.Max(1, cw / 10), iy = Math.Max(1, ch / 10);
                bool squareish = Math.Abs(cw - ch) <= Math.Max(2, Math.Max(cw, ch) / 12);
                bool tile = squareish && solid(l + ix, t + iy) && solid(r - ix, t + iy) && solid(l + ix, b - iy) && solid(r - ix, b - iy);
                bool roundedAlready = tile && !solid(l, t) && !solid(r, t) && !solid(l, b) && !solid(r, b);
                bool small = Math.Max(cw, ch) < Math.Min(w, h) * 0.8f;
                if (!tile && !small) return src;
                int size = Math.Max(w, h);
                var outBmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(outBmp))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    // Tiles fill a bit less, so the plate shows an even rim; shapes fill more
                    float fill = tile ? 0.9f : 0.88f;
                    float k = size * fill / Math.Max(cw, ch);
                    float dw = cw * k, dh = ch * k;
                    var dst = new RectangleF((size - dw) / 2, (size - dh) / 2, dw, dh);
                    var srcRect = new Rectangle(l, t, cw, ch);
                    if (tile && !roundedAlready)
                    {
                        using (var tmp = new Bitmap((int)Math.Ceiling(dw), (int)Math.Ceiling(dh), PixelFormat.Format32bppArgb))
                        {
                            using (var tg = Graphics.FromImage(tmp))
                            {
                                tg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                                tg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                                tg.DrawImage(src, new Rectangle(0, 0, tmp.Width, tmp.Height), srcRect, GraphicsUnit.Pixel);
                            }
                            float rad = Math.Min(dw, dh) * 0.24f;
                            using (var path = new GraphicsPath())
                            using (var brush = new TextureBrush(tmp, WrapMode.Clamp))
                            {
                                float d = rad * 2;
                                path.AddArc(dst.X, dst.Y, d, d, 180, 90);
                                path.AddArc(dst.Right - d, dst.Y, d, d, 270, 90);
                                path.AddArc(dst.Right - d, dst.Bottom - d, d, d, 0, 90);
                                path.AddArc(dst.X, dst.Bottom - d, d, d, 90, 90);
                                path.CloseFigure();
                                brush.TranslateTransform(dst.X, dst.Y);
                                g.FillPath(brush, path);
                            }
                        }
                    }
                    else g.DrawImage(src, dst, srcRect, GraphicsUnit.Pixel);
                }
                src.Dispose();
                return outBmp;
            }
            catch (Exception ex) { Log.Write("icon neat: " + ex.Message); return src; }
        }

        internal static string AskIconFile(Form owner)
        {
            using (var d = new OpenFileDialog { Title = Lang.T("Pilih ikon"), Filter = Lang.T(IconFilter), CheckFileExists = true, DereferenceLinks = false })
                return FocusHome.Ask(d, owner) == DialogResult.OK ? d.FileName : null;
        }

        partial class DockWindow
        {
            Bitmap startIcon;
            bool startIconRead;

            Bitmap StartIcon()
            {
                if (!startIconRead) { startIconRead = true; startIcon = LoadCustomIcon(StartIconPath); }
                return startIcon;
            }

            // Settings changed the Start picture
            public void StartIconChanged()
            {
                if (startIcon != null) startIcon.Dispose();
                startIcon = null;
                startIconRead = false;
                drawnSig = "";
                Render();
            }

            void PickIcon(DockApp a)
            {
                string file = AskIconFile(this);
                if (file == null) return;
                if (!SaveCustomIcon(file, CustomIconPath(a.Key))) { isle.ShowFail(IcoPicture, Lang.T("Ikon tidak bisa dipakai"), Path.GetFileName(file), true); return; }
                ForgetIcon(a.Key);
            }

            void ResetIcon(DockApp a)
            {
                try { File.Delete(CustomIconPath(a.Key)); } catch (Exception ex) { Log.Write("icon reset: " + ex.Message); }
                ForgetIcon(a.Key);
            }

            const char IcoPicture = '\uE91B';

            void ForgetIcon(string key)
            {
                Bitmap b;
                if (icons.TryGetValue(key, out b) && b != null) b.Dispose();
                icons.Remove(key);
                if (restIcons.TryGetValue(key, out b) && b != null) b.Dispose();
                restIcons.Remove(key);
                if (bigIcons.TryGetValue(key, out b) && b != null) b.Dispose();
                bigIcons.Remove(key);
                ForgetDim(key);
                var a = apps.Find(x => x.Key == key);
                if (a != null) LoadIcon(a);
                drawnSig = "";
                Render();
            }
        }
    }
}
