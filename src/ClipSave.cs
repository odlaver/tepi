using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Tepi
{
    // Saved clipboard history, DPAPI per item
    partial class Island
    {
        static readonly string ClipDir = Path.Combine(Settings.Dir, "clips");
        static readonly byte[] ClipSalt = Encoding.ASCII.GetBytes("Tepi.clips");
        bool clipLoaded, clipLoading;

        bool ClipSaveOn { get { return ClipsOn && settings.GetBool("clip.save", false); } }

        // Load once when on, wipe when off
        void ApplyClipSave()
        {
            if (ClipSaveOn)
            {
                if (!clipLoaded && !clipLoading) LoadClips();
                return;
            }
            clipLoaded = false;
            // History on: one check; off: only if used
            if (ClipsOn ? !clipFilesGone : clipFilesUsed) WipeClipFiles();
        }

        // Folder known absent; folder written this session
        bool clipFilesGone, clipFilesUsed;

        // Settings switch
        void SetClipSave(bool on)
        {
            settings.Set("clip.save", on);
            settings.Save();
            if (!on) { clipFilesGone = false; WipeClipFiles(); clipLoaded = false; return; }
            if (!ClipsOn || clipLoading) return;
            // Already in memory: write it all now
            clipLoaded = true;
            foreach (var c in clips) SaveClipItem(c);
            SaveClipIndex();
        }

        // Pooled writes; a wipe bumps the generation
        readonly object clipFileLock = new object();
        int clipFileGen, clipIndexSeq, clipIndexWritten;
        // Deleted payloads: late writes skip them
        readonly HashSet<string> clipDead = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void WipeClipFiles()
        {
            if (clipFilesGone) return;
            clipFilesGone = true;
            clipFilesUsed = false;
            lock (clipFileLock)
            {
                clipFileGen++;
                clipDead.Clear();
                try { if (Directory.Exists(ClipDir)) Directory.Delete(ClipDir, true); }
                catch (Exception ex) { Log.Write("clips wipe: " + ex.Message); }
            }
        }

        // Seal off the UI thread, write unless wiped since
        void WriteSealed(string path, byte[] plain, int gen, int seq)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    var data = Seal(plain);
                    lock (clipFileLock)
                    {
                        if (gen != clipFileGen || clipDead.Contains(path) || (seq > 0 && seq < clipIndexWritten)) return;
                        if (seq > 0) clipIndexWritten = seq;
                        Directory.CreateDirectory(ClipDir);
                        AtomicFile.Write(path, data);
                    }
                }
                catch (Exception ex) { Log.Write("clips save: " + ex.Message); }
            });
        }

        static byte[] Seal(byte[] plain) { return ProtectedData.Protect(plain, ClipSalt, DataProtectionScope.CurrentUser); }

        static byte[] Unseal(byte[] sealedBytes) { return ProtectedData.Unprotect(sealedBytes, ClipSalt, DataProtectionScope.CurrentUser); }

        static string ClipFile(int id) { return Path.Combine(ClipDir, id.ToString(CultureInfo.InvariantCulture) + ".bin"); }

        // Payload: text, paths, or PNG
        void SaveClipItem(ClipItem c)
        {
            if (!ClipSaveOn || !clipLoaded || c.Id == 0) return;
            byte[] plain;
            if (c.Kind == ClipKind.Text) plain = Encoding.UTF8.GetBytes(c.Text);
            else if (c.Kind == ClipKind.Files) plain = Encoding.UTF8.GetBytes(string.Join("\n", c.Files));
            else if (c.Png != null) plain = c.Png;
            else if (c.Thumb != null) plain = EncodePng(c.Thumb);
            else return;
            clipFilesGone = false;
            clipFilesUsed = true;
            WriteSealed(ClipFile(c.Id), plain, clipFileGen, 0);
        }

        void DeleteClipFile(ClipItem c)
        {
            if (!ClipSaveOn || c.Id == 0) return;
            string path = ClipFile(c.Id);
            lock (clipFileLock)
            {
                if (clipDead.Count > 4096) clipDead.Clear();
                clipDead.Add(path);
                TryDelete(path);
            }
        }

        // Order, pins, sizes; one line per clip
        void SaveClipIndex()
        {
            if (!ClipSaveOn || !clipLoaded) return;
            var sb = new StringBuilder("tepi-clips 1\n");
            foreach (var c in clips)
                sb.Append(c.Id).Append('\t').Append(c.Kind == ClipKind.Text ? 't' : c.Kind == ClipKind.Image ? 'i' : 'f').Append('\t')
                  .Append(c.Utc.Ticks).Append('\t').Append(c.Pinned ? 1 : 0).Append('\t').Append(c.W).Append('\t').Append(c.H).Append('\t')
                  .Append(c.Png != null ? 1 : 0).Append('\t').Append(c.Hash).Append('\n');
            clipFilesGone = false;
            clipFilesUsed = true;
            // Newest index wins, even out of order
            WriteSealed(Path.Combine(ClipDir, "index.bin"), Encoding.UTF8.GetBytes(sb.ToString()), clipFileGen, ++clipIndexSeq);
        }

        // Off the UI thread: read, unseal, thumbs
        void LoadClips()
        {
            clipLoading = true;
            clipFilesUsed = true;
            clipFilesGone = false;
            float k = scale;
            ThreadPool.QueueUserWorkItem(delegate
            {
                var got = ReadClips(k);
                Post(delegate { MergeLoaded(got); });
            });
        }

        static List<ClipItem> ReadClips(float scale)
        {
            var list = new List<ClipItem>();
            var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string index = Path.Combine(ClipDir, "index.bin");
                if (!File.Exists(index)) return list;
                keep.Add(index);
                var lines = Encoding.UTF8.GetString(Unseal(File.ReadAllBytes(index))).Split('\n');
                if (lines.Length == 0 || lines[0] != "tepi-clips 1") return list;
                for (int i = 1; i < lines.Length; i++)
                {
                    var f = lines[i].Split('\t');
                    if (f.Length < 8) continue;
                    var c = new ClipItem();
                    long ticks;
                    if (!int.TryParse(f[0], out c.Id) || c.Id <= 0 || !long.TryParse(f[2], out ticks)) continue;
                    c.Kind = f[1] == "t" ? ClipKind.Text : f[1] == "i" ? ClipKind.Image : ClipKind.Files;
                    c.Utc = new DateTime(Math.Max(0, Math.Min(DateTime.MaxValue.Ticks, ticks)), DateTimeKind.Utc);
                    c.Pinned = f[3] == "1";
                    int.TryParse(f[4], out c.W);
                    int.TryParse(f[5], out c.H);
                    uint.TryParse(f[7], out c.Hash);
                    string path = ClipFile(c.Id);
                    if (!File.Exists(path)) continue;
                    byte[] plain;
                    try { plain = Unseal(File.ReadAllBytes(path)); }
                    catch (Exception) { continue; }
                    keep.Add(path);
                    if (c.Kind == ClipKind.Text)
                    {
                        c.Text = Encoding.UTF8.GetString(plain);
                        if (c.Text.Length > ClipChars) c.Text = c.Text.Substring(0, ClipChars);
                    }
                    else if (c.Kind == ClipKind.Files)
                    {
                        c.Files = Encoding.UTF8.GetString(plain).Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                        if (c.Files.Length == 0) continue;
                        if (c.Files.Length > ClipFilesMax) Array.Resize(ref c.Files, ClipFilesMax);
                    }
                    else
                    {
                        try
                        {
                            using (var ms = new MemoryStream(plain))
                            using (var img = Image.FromStream(ms)) c.Thumb = ClipThumb(img, scale);
                        }
                        catch (Exception) { continue; }
                        if (f[6] == "1" && plain.Length <= ClipImageOne) c.Png = plain;
                    }
                    list.Add(c);
                }
                // Left behind by a crash
                foreach (var file in Directory.GetFiles(ClipDir)) if (!keep.Contains(file)) TryDelete(file);
            }
            catch (Exception ex) { Log.Write("clips load: " + ex.Message); }
            return list;
        }

        void MergeLoaded(List<ClipItem> got)
        {
            clipLoading = false;
            if (!ClipSaveOn) { foreach (var c in got) if (c.Thumb != null) c.Thumb.Dispose(); return; }
            clipLoaded = true;
            int pinAt = 0;
            foreach (var c in got)
            {
                clipSeq = Math.Max(clipSeq, c.Id);
                if (clips.Exists(x => SameClip(x, c))) { if (c.Thumb != null) c.Thumb.Dispose(); continue; }
                if (c.Pinned) clips.Insert(pinAt++, c);
                else InsertUnpinned(c);
            }
            // Copies made before the load got stale ids
            foreach (var c in clips) if (!got.Contains(c)) { c.Id = ++clipSeq; SaveClipItem(c); }
            TrimClips();
            ClipsChanged();
        }
    }
}
