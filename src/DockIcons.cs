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
