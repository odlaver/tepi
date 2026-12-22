using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Tepi
{
    // One copied picture, shared and size-capped
    partial class Island
    {
        // Phone photos at 12 MP stay whole
        const long PictureMax = 12500000;

        sealed class CopiedPicture
        {
            public readonly Bitmap Bmp;
            // As copied, and as kept
            public readonly int W, H, KeptW, KeptH;
            // DIB behind a scaled picture
            readonly IntPtr section;
            int users = 1;

            public CopiedPicture(Bitmap bmp, int w, int h, IntPtr section = default(IntPtr))
            {
                Bmp = bmp;
                this.section = section;
                W = w;
                H = h;
                KeptW = bmp.Width;
                KeptH = bmp.Height;
            }

            public bool Scaled { get { return KeptW != W || KeptH != H; } }
            public void Use() { Interlocked.Increment(ref users); }
            public void Done()
            {
                if (Interlocked.Decrement(ref users) != 0) return;
                Bmp.Dispose();
                if (section != IntPtr.Zero) Native.DeleteObject(section);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct GdiBitmap { public int Type, Width, Height, WidthBytes; public short Planes, BitsPixel; public IntPtr Bits; }

        [DllImport("gdi32.dll")] static extern int GetObject(IntPtr h, int size, out GdiBitmap info);
        [DllImport("gdi32.dll")] static extern bool GdiFlush();
        [DllImport("gdi32.dll")] static extern bool StretchBlt(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx, int sy, int sw, int sh, int rop);
        [DllImport("gdi32.dll")] static extern int SetStretchBltMode(IntPtr hdc, int mode);
        [DllImport("gdi32.dll")] static extern bool SetBrushOrgEx(IntPtr hdc, int x, int y, IntPtr prev);
        [DllImport("user32.dll")] static extern bool OpenClipboard(IntPtr owner);
        [DllImport("user32.dll")] static extern bool CloseClipboard();
        [DllImport("user32.dll")] static extern IntPtr GetClipboardData(uint format);

        static Size PictureFit(int w, int h)
        {
            if ((long)w * h <= PictureMax) return new Size(w, h);
            double k = Math.Sqrt((double)PictureMax / ((long)w * h));
            return new Size(Math.Max(1, (int)(w * k)), Math.Max(1, (int)(h * k)));
        }

        CopiedPicture ReadPicture(IDataObject data)
        {
            try
            {
                // Own copy: clipboard bitmap breaks off-thread
                using (var clip = data.GetData(DataFormats.Bitmap, true) as Bitmap)
                {
                    if (clip == null || clip.Width < 8 || clip.Height < 8) return null;
                    Size fit = PictureFit(clip.Width, clip.Height);
                    return new CopiedPicture(fit == clip.Size ? OwnCopy(clip) : Shrink(clip, fit), clip.Width, clip.Height);
                }
            }
            catch (Exception ex) { Log.Write("clip image: " + ex.Message); return null; }
        }

        // Size first, without copying pixels
        bool LargeOnClipboard()
        {
            if (!OpenClipboard(Handle)) return false;
            try
            {
                GdiBitmap info;
                return SizeOfHandle(GetClipboardData(CfBitmap), out info) && (long)info.Width * Math.Abs(info.Height) > PictureMax;
            }
            finally { CloseClipboard(); }
        }

        const uint CfBitmap = 2;

        static bool SizeOfHandle(IntPtr handle, out GdiBitmap info)
        {
            info = new GdiBitmap();
            return handle != IntPtr.Zero && GetObject(handle, Marshal.SizeOf(typeof(GdiBitmap)), out info) != 0;
        }

        // Scales beside the UI thread
        void ReadLarge(bool history)
        {
            var worker = new Thread(delegate ()
            {
                CopiedPicture picture = null;
                try
                {
                    // The UI thread may hold it
                    for (int i = 0; i < 20 && picture == null; i++)
                    {
                        if (!OpenClipboard(IntPtr.Zero)) { Thread.Sleep(25); continue; }
                        try { picture = LargeFrom(GetClipboardData(CfBitmap)); }
                        finally { CloseClipboard(); }
                        break;
                    }
                }
                catch (Exception ex) { Log.Write("clip image: " + ex.Message); }
                if (picture != null) Post(delegate { TakeLarge(picture, history); });
            }) { IsBackground = true };
            worker.Start();
        }

        void TakeLarge(CopiedPicture picture, bool history)
        {
            if (ShotsOn) OnClipImage(picture);
            if (history && ClipsOn) TakeImage(picture);
            picture.Done();
        }

        // Halftone into a DIB, no full copy
        static CopiedPicture LargeFrom(IntPtr handle)
        {
            GdiBitmap info;
            if (!SizeOfHandle(handle, out info)) return null;
            int w = info.Width, h = Math.Abs(info.Height);
            Size fit = PictureFit(w, h);
            var head = new Native.BITMAPINFOHEADER { biSize = Marshal.SizeOf(typeof(Native.BITMAPINFOHEADER)), biWidth = fit.Width, biHeight = -fit.Height, biPlanes = 1, biBitCount = 32 };
            IntPtr bits, section = Native.CreateDIBSection(IntPtr.Zero, ref head, 0, out bits, IntPtr.Zero, 0);
            if (section == IntPtr.Zero) return null;
            IntPtr to = Native.CreateCompatibleDC(IntPtr.Zero), from = Native.CreateCompatibleDC(IntPtr.Zero);
            IntPtr was = Native.SelectObject(to, section), old = Native.SelectObject(from, handle);
            SetStretchBltMode(to, 4);
            SetBrushOrgEx(to, 0, 0, IntPtr.Zero);
            bool drawn = old != IntPtr.Zero && StretchBlt(to, 0, 0, fit.Width, fit.Height, from, 0, 0, w, h, 0x00CC0020);
            GdiFlush();
            Native.SelectObject(from, old);
            Native.SelectObject(to, was);
            Native.DeleteDC(from);
            Native.DeleteDC(to);
            if (drawn) return new CopiedPicture(new Bitmap(fit.Width, fit.Height, fit.Width * 4, PixelFormat.Format32bppRgb, bits), w, h, section);
            Native.DeleteObject(section);
            return null;
        }

        static Bitmap Shrink(Bitmap src, Size fit)
        {
            var bmp = new Bitmap(fit.Width, fit.Height, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(src, new Rectangle(Point.Empty, fit));
            }
            return bmp;
        }
    }
}
