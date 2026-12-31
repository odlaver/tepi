using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Tepi
{
    // Clipboard history: text, images, files; memory unless saved
    partial class Island
    {
        enum ClipKind { Text, Image, Files }

        class ClipItem
        {
            public int Id;
            public ClipKind Kind;
            public string Text;
            public string[] Files;
            // Image: PNG original, null once over budget
            public byte[] Png;
            public Bitmap Thumb;
            public int W, H;
            public uint Hash;
            public bool Pinned;
            public DateTime Utc;
        }

        const int ClipMax = 25, ClipPinMax = 20, ClipChars = 100000, ClipFilesMax = 200;
        // Image originals: total and per image
        const int ClipImageBudget = 6 << 20, ClipImageOne = 3 << 20;
        const float ClipRowH = 50, ClipThumbW = 44, ClipThumbH = 34;
        List<ClipItem> clips = new List<ClipItem>();
        readonly Spring clipScroll = new Spring(0, 300, 34, 0.2f);
        readonly System.Windows.Forms.Timer clipRetry = new System.Windows.Forms.Timer { Interval = 120 };
        // Text and files wait for a pause
        const int ClipSettle = 250, ClipBurstSettle = 1500, ClipBurstGap = 3000, ClipEcho = 50, ClipBurst = 3;
        readonly System.Windows.Forms.Timer clipSettle = new System.Windows.Forms.Timer { Interval = ClipSettle };
        DateTime clipLastUtc;
        int clipStreak;
        bool clipListening;
        int clipSeq, clipVersion;

        [DllImport("user32.dll", SetLastError = true)] static extern bool AddClipboardFormatListener(IntPtr hwnd);
        [DllImport("user32.dll", SetLastError = true)] static extern bool RemoveClipboardFormatListener(IntPtr hwnd);

        bool ClipsOn { get { return settings.GetBool("clipboard", false); } }

        void ApplyClips()
        {
            bool want = ClipsOn || ShotsOn || ScreenTextArmed;
            if (!ClipsOn && clips.Count > 0) DropClips();
            ApplyClipSave();
            if (want == clipListening) return;
            if (want) clipListening = AddClipboardFormatListener(Handle);
            else { RemoveClipboardFormatListener(Handle); clipListening = false; clipRetry.Stop(); clipSettle.Stop(); }
            clipRetry.Tick -= ClipRetryTick;
            clipRetry.Tick += ClipRetryTick;
            clipSettle.Tick -= ClipSettleTick;
            clipSettle.Tick += ClipSettleTick;
        }

        void ClipRetryTick(object sender, EventArgs e) { clipRetry.Stop(); if (clipListening) RetryClip(); }

        // WM_CLIPBOARDUPDATE
        void OnClipboardUpdate()
        {
            if (!clipListening) return;
            if (expanded && page == PageShelf) ShelfClipCheck();
            var now = DateTime.UtcNow;
            double gap = (now - clipLastUtc).TotalMilliseconds;
            // One copy can fire twice
            if (gap >= ClipBurstGap) clipStreak = 0;
            else if (gap > ClipEcho) clipStreak++;
            clipLastUtc = now;
            if (now < clipQuietUtc) return;
            clipSettle.Stop();
            if (ClipHas(CfBitmap) && !ClipHas(CfUnicodeText)) { ReadClipboard(true); return; }
            if (!ClipsOn) return;
            clipSettle.Interval = clipStreak >= ClipBurst ? ClipBurstSettle : ClipSettle;
            clipSettle.Start();
        }

        void ClipSettleTick(object sender, EventArgs e)
        {
            // Quiet window: read once it ends
            if (DateTime.UtcNow < clipQuietUtc) return;
            clipSettle.Stop();
            if (!clipListening || !ClipsOn) return;
            if (ClipHas(CfUnicodeText) && !ClipHas(CfHdrop)) ReadClipText(true);
            else ReadClipboard(true);
        }

        void ReadClipboard(bool retry)
        {
            // Tepi putting the old clipboard back
            if (DateTime.UtcNow < clipQuietUtc) return;
            try
            {
                var data = System.Windows.Forms.Clipboard.GetDataObject();
                if (data == null || ClipGuard.Excluded(data)) return;
                // Picture without text: preview it
                CopiedPicture picture = null;
                try
                {
                    if (data.GetDataPresent(DataFormats.Bitmap) && !data.GetDataPresent(DataFormats.UnicodeText))
                    {
                        if (TakeScreenText(data)) return;
                        // One copy for preview and history
                        bool history = ClipsOn && !data.GetDataPresent(DataFormats.FileDrop);
                        if (ShotsOn || history)
                        {
                            if (LargeOnClipboard())
                            {
                                ReadLarge(history);
                                if (history) return;
                            }
                            else
                            {
                                picture = ReadPicture(data);
                                if (ShotsOn && picture != null) OnClipImage(picture);
                            }
                        }
                    }
                    if (ClipsOn) TakeClip(data, picture);
                }
                finally { if (picture != null) picture.Done(); }
            }
            catch (ExternalException)
            {
                // Another app holds the clipboard
                if (retry) clipRetry.Start();
            }
        }

        // One copy, from any data object
        void TakeClip(IDataObject data, CopiedPicture picture)
        {
            if (ClipGuard.Excluded(data)) return;
            if (data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = data.GetData(DataFormats.FileDrop) as string[];
                if (files == null || files.Length == 0) return;
                if (files.Length > ClipFilesMax) Array.Resize(ref files, ClipFilesMax);
                PutClip(new ClipItem { Kind = ClipKind.Files, Files = files, Utc = DateTime.UtcNow });
                return;
            }
            if (data.GetDataPresent(DataFormats.UnicodeText))
            {
                KeepClipText(data.GetData(DataFormats.UnicodeText) as string);
                return;
            }
            if (picture != null) TakeImage(picture);
        }

        void TakeImage(CopiedPicture picture)
        {
            var c = new ClipItem { Kind = ClipKind.Image, W = picture.W, H = picture.H, Utc = DateTime.UtcNow };
            float k = scale;
            picture.Use();
            // Thumb and PNG once, off the UI thread
            ThreadPool.QueueUserWorkItem(delegate
            {
                Bitmap thumb = null;
                byte[] png = null;
                uint hash = 0;
                try
                {
                    lock (picture)
                    {
                        DrawGate.Wait();
                        thumb = ClipThumb(picture.Bmp, k);
                        // Huge ones keep the preview only
                        if (picture.Scaled) hash = Fnv(EncodePng(thumb));
                        else
                        {
                            DrawGate.Wait();
                            png = EncodePng(picture.Bmp);
                            hash = Fnv(png);
                        }
                    }
                }
                catch (Exception ex) { Log.Write("clip thumb: " + ex.Message); }
                finally { picture.Done(); }
                Post(delegate
                {
                    if (!ClipsOn || thumb == null) { if (thumb != null) thumb.Dispose(); return; }
                    c.Thumb = thumb;
                    c.Hash = hash;
                    c.Png = png != null && png.Length <= ClipImageOne ? png : null;
                    PutClip(c);
                });
            });
        }

        static byte[] EncodePng(Image img)
        {
            using (var ms = new MemoryStream())
            {
                img.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }

        static uint Fnv(byte[] data)
        {
            uint h = 2166136261;
            foreach (byte b in data) { h ^= b; h *= 16777619; }
            return h;
        }

        // Center crop for the row slot
        static Bitmap ClipThumb(Image full, float scale)
        {
            int tw = (int)Math.Ceiling(ClipThumbW * scale), th = (int)Math.Ceiling(ClipThumbH * scale);
            float want = (float)tw / th, have = (float)full.Width / full.Height;
            var src = have > want
                ? new RectangleF((full.Width - full.Height * want) / 2, 0, full.Height * want, full.Height)
                : new RectangleF(0, (full.Height - full.Width / want) / 2, full.Width, full.Width / want);
            var bmp = new Bitmap(tw, th, PixelFormat.Format32bppPArgb);
            using (var g2 = Graphics.FromImage(bmp))
            {
                g2.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g2.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g2.DrawImage(full, new RectangleF(0, 0, tw, th), src, GraphicsUnit.Pixel);
            }
            return bmp;
        }

        static bool SameClip(ClipItem a, ClipItem b)
        {
            if (a.Kind != b.Kind) return false;
            if (a.Kind == ClipKind.Text) return a.Text == b.Text;
            if (a.Kind == ClipKind.Image) return a.Hash != 0 && a.Hash == b.Hash && a.W == b.W && a.H == b.H;
            if (a.Files.Length != b.Files.Length) return false;
            for (int i = 0; i < a.Files.Length; i++) if (!string.Equals(a.Files[i], b.Files[i], StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }

        // New copy: newest unpinned, or a repeat moves up
        void PutClip(ClipItem c)
        {
            var same = clips.Find(x => SameClip(x, c));
            if (same != null)
            {
                same.Utc = c.Utc;
                if (same.Kind == ClipKind.Image && same.Png == null && c.Png != null) { same.Png = c.Png; SaveClipItem(same); }
                if (c.Thumb != null && c.Thumb != same.Thumb) c.Thumb.Dispose();
                if (!same.Pinned) { clips.Remove(same); InsertUnpinned(same); }
            }
            else
            {
                c.Id = ++clipSeq;
                InsertUnpinned(c);
                SaveClipItem(c);
                TrimClips();
            }
            ClipsChanged();
        }

        // Pinned first, then newest to oldest
        void InsertUnpinned(ClipItem c)
        {
            int at = 0;
            while (at < clips.Count && (clips[at].Pinned || clips[at].Utc > c.Utc)) at++;
            clips.Insert(at, c);
        }

        // Count limit, then the image byte budget
        void TrimClips()
        {
            int loose = 0;
            foreach (var c in clips) if (!c.Pinned) loose++;
            for (int i = clips.Count - 1; i >= 0 && loose > ClipMax; i--)
            {
                if (clips[i].Pinned) continue;
                ForgetClip(clips[i]);
                clips.RemoveAt(i);
                loose--;
            }
            long total = ClipImageBytes();
            while (total > ClipImageBudget)
            {
                ClipItem drop = null;
                // Oldest unpinned original first
                for (int i = clips.Count - 1; i >= 0 && drop == null; i--) if (!clips[i].Pinned && clips[i].Png != null) drop = clips[i];
                for (int i = clips.Count - 1; i >= 0 && drop == null; i--) if (clips[i].Png != null) drop = clips[i];
                if (drop == null) break;
                total -= drop.Png.Length;
                drop.Png = null;
                SaveClipItem(drop);
            }
        }

        long ClipImageBytes()
        {
            long n = 0;
            foreach (var c in clips) if (c.Png != null) n += c.Png.Length;
            return n;
        }

        // Everything the history holds, in bytes
        long ClipMemory()
        {
            long n = 0;
            foreach (var c in clips)
            {
                if (c.Png != null) n += c.Png.Length;
                if (c.Thumb != null) n += (long)c.Thumb.Width * c.Thumb.Height * 4;
                if (c.Text != null) n += c.Text.Length * 2;
                if (c.Files != null) foreach (var f in c.Files) n += f.Length * 2;
            }
            return n;
        }

        void ForgetClip(ClipItem c)
        {
            if (c.Thumb != null) { c.Thumb.Dispose(); c.Thumb = null; }
            c.Png = null;
            DeleteClipFile(c);
        }

        void DropClips()
        {
            foreach (var c in clips) if (c.Thumb != null) { c.Thumb.Dispose(); c.Thumb = null; }
            clips.Clear();
            ClipsChanged();
        }

        void ClipsChanged()
        {
            clipVersion++;
            SaveClipIndex();
            if (expanded && page == PageShelf && shelfSeg == 1) Kick();
        }

        void TogglePin(ClipItem c)
        {
            if (!c.Pinned)
            {
                int pins = 0;
                foreach (var x in clips) if (x.Pinned) pins++;
                if (pins >= ClipPinMax) { ShowWarn('\uE718', Lang.F("Maksimal {0} sematan", ClipPinMax), "", true); return; }
            }
            clips.Remove(c);
            c.Pinned = !c.Pinned;
            if (c.Pinned) clips.Insert(0, c);
            else InsertUnpinned(c);
            TrimClips();
            ClipsChanged();
        }

        // Data object for putting a clip back
        static DataObject ClipData(ClipItem c)
        {
            var d = new DataObject();
            if (c.Kind == ClipKind.Text) { d.SetText(c.Text, TextDataFormat.UnicodeText); return d; }
            if (c.Kind == ClipKind.Files)
            {
                var list = new StringCollection();
                foreach (var f in c.Files) if (File.Exists(f) || Directory.Exists(f)) list.Add(f);
                if (list.Count == 0) return null;
                d.SetFileDropList(list);
                // Copy, not move
                d.SetData("Preferred DropEffect", new MemoryStream(BitConverter.GetBytes(1)));
                return d;
            }
            if (c.Png == null) return null;
            // Bitmap for most apps, PNG keeps alpha
            d.SetData(DataFormats.Bitmap, true, new Bitmap(new MemoryStream(c.Png)));
            d.SetData("PNG", false, new MemoryStream(c.Png));
            return d;
        }

        // Put back without recording it again
        bool SetClip(ClipItem c)
        {
            var d = ClipData(c);
            if (d == null)
            {
                if (c.Kind == ClipKind.Files) ShowWarn('\uE8B7', Lang.T("Berkasnya sudah tidak ada"), "", true);
                else ShowWarn('\uEB9F', Lang.T("Gambar asli tidak disimpan"), Lang.T("Terlalu besar untuk riwayat"), true);
                return false;
            }
            clipQuietUtc = DateTime.UtcNow.AddSeconds(1.5);
            try { System.Windows.Forms.Clipboard.SetDataObject(d, true, 5, 40); }
            catch (ExternalException ex) { Log.Write("clipboard set: " + ex.Message); return false; }
            c.Utc = DateTime.UtcNow;
            if (!c.Pinned) { clips.Remove(c); InsertUnpinned(c); }
            ClipsChanged();
            return true;
        }

        void CopyClip(ClipItem c)
        {
            if (!SetClip(c)) return;
            ShowOk('\uE8C8', Lang.T("Disalin lagi"), ClipTitle(c), true);
        }

        static string Preview(string text, int max)
        {
            var sb = new System.Text.StringBuilder();
            bool space = false;
            foreach (char ch in text)
            {
                if (char.IsWhiteSpace(ch)) { space = sb.Length > 0; continue; }
                if (space) { sb.Append(' '); space = false; }
                sb.Append(ch);
                if (sb.Length >= max) break;
            }
            return sb.ToString();
        }

        // First line of a row or card
        static string ClipTitle(ClipItem c)
        {
            if (c.Kind == ClipKind.Text) return Preview(c.Text, 140);
            if (c.Kind == ClipKind.Image) return Lang.T("Gambar");
            string name = Path.GetFileName(c.Files[0].TrimEnd('\\'));
            if (name.Length == 0) name = c.Files[0];
            return c.Files.Length == 1 ? name : Lang.F("{0} dan {1} lainnya", name, c.Files.Length - 1);
        }

        // Second line: size, age, where
        static string ClipMeta(ClipItem c)
        {
            string ago = Fmt.Ago(c.Utc);
            if (c.Kind == ClipKind.Text) return Lang.F("{0} karakter", c.Text.Length) + " · " + ago;
            if (c.Kind == ClipKind.Image) return c.W + " × " + c.H + " · " + ago + (c.Png == null ? " · " + Lang.T("pratinjau saja") : "");
            string dir = Path.GetDirectoryName(c.Files[0].TrimEnd('\\')) ?? "";
            return Lang.F("{0} berkas", c.Files.Length) + " · " + ago + (dir.Length > 0 ? " · " + dir : "");
        }
    }
}
