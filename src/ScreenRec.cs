using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Tepi
{
    // Screen recording through installed ffmpeg
    partial class Island
    {
        const int ScreenRecHotkey = 40;
        ScreenRec screenRec;
        RecFrame recFrame;
        AreaPick areaPick;

        bool ScreenRecOn { get { return settings.GetBool("screenrec", false); } }

        void ToggleScreenRec()
        {
            if (screenRec != null) { StopScreenRec(); return; }
            if (areaPick != null && !areaPick.IsDisposed) { DeskPlace.Bring(areaPick); return; }
            if (shotCountdown > 0) return;
            if (!ScreenRecOn) { ShowWarn(Ink.IcoCam, Lang.T("Rekam layar mati"), Lang.T("Nyalakan di Pengaturan › Berkas dan layar › Rekam layar"), true); return; }
            string exe = Converter.Tool("ffmpeg");
            if (exe == null) { FfmpegMissing(); return; }
            var pick = new AreaPick();
            areaPick = pick;
            pick.Picked += r => BeginInvoke(new Action(delegate { BeginScreenRec(exe, r, false); }));
            pick.FormClosed += delegate { if (areaPick == pick) areaPick = null; };
            pick.Show();
            pick.Activate();
            ShowInfo(Ink.IcoCam, Lang.T("Kotaki area yang direkam"), Lang.T("Klik untuk satu layar penuh, Esc batal"), true);
        }

        // Same need as the converter's dimmed chips
        void FfmpegMissing()
        {
            var t = ShowToast(View.Info, 6, 2, true, true);
            if (t == null) return;
            t.Glyph = Ink.IcoCam;
            t.Kind = 2;
            t.Title = Lang.T("Rekam layar perlu ffmpeg");
            t.Detail = Lang.T("Klik untuk mengunduh ffmpeg");
            t.Data = new Action(delegate { OpenUrl("https://ffmpeg.org/download.html"); });
        }

        void BeginScreenRec(string exe, Rectangle picked, bool fallback)
        {
            if (screenRec != null) return;
            var area = ScreenRec.Fit(picked, SystemInformation.VirtualScreen);
            if (area.IsEmpty) { ShowWarn(Ink.IcoCam, Lang.T("Area terlalu kecil"), "", true); return; }
            bool gif = settings.Get("screenrec.format", "mp4") == "gif";
            string outPath;
            try { outPath = ScreenRec.NewOutput(ScreenRec.OutDir(), gif); }
            catch (Exception ex) { Log.Write("rekam layar folder: " + ex.Message); ShowFail(Ink.IcoCam, Lang.T("Folder Video tidak bisa ditulis"), "", true); return; }
            var rec = new ScreenRec(area, ScreenRec.Rate(settings.GetInt("screenrec.fps", 15)), gif, settings.GetBool("screenrec.cursor", true), outPath);
            rec.Ended += r => Post(delegate { ScreenRecEnded(r); });
            string err = rec.Start(exe, fallback);
            if (err != null) { ShowFail(Ink.IcoCam, Lang.T("Rekaman gagal"), err, true); return; }
            screenRec = rec;
            if (recFrame == null || recFrame.IsDisposed) recFrame = new RecFrame();
            recFrame.Mark(area);
            DismissToast();
            Kick();
        }

        void StopScreenRec()
        {
            var rec = screenRec;
            if (rec == null || rec.Stopping) return;
            rec.Stop();
            CloseRecFrame();
            Kick();
        }

        void CloseRecFrame()
        {
            if (recFrame != null) { recFrame.Close(); recFrame.Dispose(); recFrame = null; }
        }

        void ScreenRecEnded(ScreenRec r)
        {
            if (screenRec != r) return;
            screenRec = null;
            CloseRecFrame();
            Kick();
            if (r.Error != null)
            {
                // No libx264 in this build: built-in MPEG-4
                if (r.NoEncoder && !r.Fallback)
                {
                    string exe = Converter.Tool("ffmpeg");
                    if (exe != null) { BeginScreenRec(exe, r.Area, true); return; }
                }
                ShowFail(Ink.IcoCam, Lang.T("Rekaman gagal"), r.Error, true);
                return;
            }
            if (settings.GetBool("shelf", true)) AddToShelf(new[] { r.OutPath });
            var t = ShowToast(View.Info, 5, 3, true, true);
            if (t == null) return;
            t.Glyph = Ink.IcoCam;
            t.Kind = 1;
            t.Title = r.Gif ? Lang.T("GIF disimpan") : Lang.T("Rekaman disimpan");
            t.Detail = Lang.T("Klik untuk membuka folder");
            string path = r.OutPath;
            t.Data = new Action(delegate
            {
                try { Process.Start("explorer.exe", "/select,\"" + path + "\""); }
                catch (Exception ex) { Log.Write("rekam layar buka: " + ex.Message); }
            });
        }

        // Exit: finalize the file, never leave ffmpeg behind
        void EndCapture()
        {
            CancelShotDelay();
            if (areaPick != null && !areaPick.IsDisposed) areaPick.Close();
            CloseRecFrame();
            if (screenRec != null) { screenRec.StopNow(); screenRec = null; }
            ClosePins();
        }

        // Delayed screenshot: countdown, then Windows' snip

        int shotCountdown;
        System.Windows.Forms.Timer shotDelay;

        bool ShotDelayOn { get { return settings.GetBool("shots.delay", false); } }

        void DelayedShot(int seconds)
        {
            if (shotCountdown > 0 || screenRec != null) return;
            shotCountdown = Math.Max(1, Math.Min(10, seconds));
            shotDelay = new System.Windows.Forms.Timer { Interval = 1000 };
            shotDelay.Tick += ShotDelayTick;
            shotDelay.Start();
            Kick();
        }

        void ShotDelayTick(object sender, EventArgs e)
        {
            if (--shotCountdown > 0) { Kick(); return; }
            CancelShotDelay();
            try { ShellApp.Open("ms-screenclip:"); }
            catch (Exception ex)
            {
                Log.Write("screenclip: " + ex.Message);
                ShowFail('\uE722', Lang.T("Alat potong layar tidak terbuka"), "", true);
            }
        }

        void CancelShotDelay()
        {
            if (shotDelay != null) { shotDelay.Stop(); shotDelay.Dispose(); shotDelay = null; }
            if (shotCountdown == 0) return;
            shotCountdown = 0;
            Kick();
        }

        // Island: countdown, recording, saving

        bool CaptureShown { get { return screenRec != null || shotCountdown > 0; } }

        float CaptureWidth()
        {
            if (shotCountdown > 0) return 230;
            return screenRec != null && screenRec.Stopping && p.G != null ? Clamp(CaptureNeed(), 200, 340) : 236;
        }

        // Saving: ring and words only
        float CaptureNeed() { return RingText + InkEnd(CaptureTitle(), Ink.Semi(12.5f)) + PillEnd; }

        // Stop glyph sits on the margin
        static float StopX(float w, char glyph) { return w - PillEnd - Ink.IconHalf(glyph, 26 * 0.38f); }

        string CaptureTitle()
        {
            if (shotCountdown > 0) return Lang.F("Screenshot dalam {0}", shotCountdown);
            var rec = screenRec;
            if (rec == null) return "";
            if (rec.Stopping) return rec.Gif ? Lang.T("Membuat GIF…") : Lang.T("Menyimpan rekaman…");
            return Lang.T("Merekam layar");
        }

        void DrawCapture(float w, float h)
        {
            float cy = h / 2;
            var rec = screenRec;
            if (shotCountdown > 0)
            {
                float tx = LeadText('\uE722', 14f), sx = StopX(w, '\uE711');
                p.Icon('\uE722', 14f, p.T.Text, LeadX('\uE722', 14f), cy);
                p.Text(Lang.T("Screenshot dalam"), Ink.Semi(12.5f), p.T.Text, tx, cy, sx - 56 - tx, StringAlignment.Near);
                p.TextRight(shotCountdown.ToString(CultureInfo.InvariantCulture), Ink.Semi(15f), p.T.Text, sx - 26, cy);
                IconButton(sx, cy, 26, "shotDelayStop", '\uE711', CancelShotDelay, false);
                return;
            }
            if (rec == null) return;
            if (rec.Stopping)
            {
                float x = Spare(w, CaptureNeed());
                Spinner(x + RingX, cy, 7.5f, p.T.Text);
                p.Text(CaptureTitle(), Ink.Semi(12.5f), p.T.Text, x + RingText, cy, w - x - RingText - PillEnd + 2, StringAlignment.Near);
                return;
            }
            float stop = StopX(w, '\uE71A');
            p.FillRound(new RectangleF(PillEnd, cy - 4.5f, 9, 9), 4.5f, p.T.Negative);
            var at = new RectangleF(stop - 80, cy - 10, 60, 20);
            p.Text(CaptureTitle(), Ink.Semi(12.5f), p.T.Text, DotText, cy, at.X + 4 - DotText, StringAlignment.Near);
            var start = rec.StartUtc;
            LiveRect(at, TickFps, t => p.TextRight(Clock(Math.Max(0, (t - start).TotalSeconds)), Ink.Semi(12f), p.T.Sub, at.Right, cy));
            IconButton(stop, cy, 26, "recStop", '\uE71A', StopScreenRec, false);
            AddHit(new RectangleF(0, 0, DotText, h), "recDot", StopScreenRec);
        }

        // Upright capsule: dot and minutes, or the count
        void SideCapture(float w, float h)
        {
            float cx = w / 2;
            if (shotCountdown > 0)
            {
                float up = Even(h, 22 - Ink.IconHalfTall('\uE722', 13f), 46 + Ink.CapHalf(Ink.SmallSemi(12f)));
                p.Icon('\uE722', 13f, p.T.Text, cx, 22 + up);
                p.TextCenter(shotCountdown.ToString(CultureInfo.InvariantCulture), Ink.SmallSemi(12f), p.T.Text, cx, 46 + up);
                return;
            }
            var rec = screenRec;
            if (rec == null) return;
            // The dot stops; elsewhere opens the panel
            float s, dy = Even(h, 17, SideFoot);
            var dot = IconButtonFace(cx, 22 + dy, 30, "recSide", StopScreenRec, false, out s);
            if (Hover("recSide") && !rec.Stopping) p.Icon('\uE71A', 11f, p.T.Text, cx, 22 + dy);
            else p.Circle(cx, 22 + dy, 5f, rec.Stopping ? p.T.Sub : p.T.Negative);
            Unsquish(dot, s);
            var start = rec.StartUtc;
            LiveRect(new RectangleF(2, 36 + dy, w - 4, 20), TickFps, t => p.TextCenter(((int)(t - start).TotalMinutes) + Lang.T("m"), Ink.SmallSemi(10.5f), p.T.Sub, cx, 46 + dy));
        }

        // Tray entries beside the screenshot ones

        ToolStripMenuItem recMenu, delayMenu;

        ToolStripItem[] CaptureMenu()
        {
            recMenu = new ToolStripMenuItem(Lang.T("Rekam layar"), null, delegate { BeginInvoke(new Action(ToggleScreenRec)); });
            delayMenu = new ToolStripMenuItem(Lang.T("Screenshot tertunda"));
            foreach (int s in new[] { 3, 5 })
            {
                int sec = s;
                delayMenu.DropDownItems.Add(new ToolStripMenuItem(Lang.F("{0} detik", sec), null, delegate { DelayedShot(sec); }));
            }
            return new ToolStripItem[] { recMenu, delayMenu };
        }

        void SyncCaptureMenu()
        {
            if (recMenu == null) return;
            recMenu.Visible = ScreenRecOn || screenRec != null;
            recMenu.Text = screenRec != null ? Lang.T("Hentikan rekaman layar") : Lang.T("Rekam layar");
            recMenu.Enabled = screenRec == null || !screenRec.Stopping;
            recMenu.ShortcutKeyDisplayString = HotkeyText(ScreenRecHotkey);
            delayMenu.Visible = ShotDelayOn;
            delayMenu.Enabled = shotCountdown == 0 && screenRec == null;
        }

        // One ffmpeg run: start, q to stop, then finish
        sealed class ScreenRec
        {
            public const int MaxMp4Sec = 3600, MaxGifSec = 60, MinSide = 16, MaxSide = 16384, GifMaxW = 960;
            public static readonly int[] Rates = { 10, 15, 20, 30 };

            public readonly Rectangle Area;
            public readonly int Fps;
            public readonly bool Gif, Cursor;
            public readonly string OutPath, TempPath, PalettePath;
            public DateTime StartUtc;
            public bool Fallback;
            public volatile string Error;
            public event Action<ScreenRec> Ended;

            Process proc;
            IntPtr job;
            readonly Queue<string> tail = new Queue<string>();
            readonly ManualResetEvent done = new ManualResetEvent(false);
            volatile bool stopping, killed, abandonGif;
            int ended;

            public bool Stopping { get { return stopping; } }

            public ScreenRec(Rectangle area, int fps, bool gif, bool cursor, string outPath)
            {
                Area = area;
                Fps = Rate(fps);
                Gif = gif;
                Cursor = cursor;
                OutPath = outPath;
                if (gif)
                {
                    string stem = Path.Combine(Path.GetTempPath(), "Tepi-rekam-" + Guid.NewGuid().ToString("N"));
                    TempPath = stem + ".mp4";
                    PalettePath = stem + ".png";
                }
            }

            public static int Rate(int fps) { return Array.IndexOf(Rates, fps) >= 0 ? fps : 15; }

            // Inside the screens, even sides for H.264
            public static Rectangle Fit(Rectangle area, Rectangle screens)
            {
                var r = Rectangle.Intersect(area, screens);
                r.Width = Math.Min(MaxSide, r.Width) & ~1;
                r.Height = Math.Min(MaxSide, r.Height) & ~1;
                return r.Width >= MinSide && r.Height >= MinSide ? r : Rectangle.Empty;
            }

            public static string OutDir()
            {
                string videos = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
                if (string.IsNullOrEmpty(videos)) videos = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Videos");
                return Path.Combine(videos, "Tepi");
            }

            public static string NewOutput(string dir, bool gif)
            {
                if (!Path.IsPathRooted(dir)) throw new IOException("folder");
                Directory.CreateDirectory(dir);
                string ext = gif ? ".gif" : ".mp4";
                string name = "Tepi " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss", CultureInfo.InvariantCulture);
                string path = Path.Combine(dir, name + ext);
                for (int n = 2; File.Exists(path); n++) path = Path.Combine(dir, name + " (" + n + ")" + ext);
                return path;
            }

            // Generated paths only; quotes can't appear in them
            static string QuotePath(string path)
            {
                if (string.IsNullOrEmpty(path) || !Path.IsPathRooted(path) || path.IndexOf('"') >= 0 || path.EndsWith("\\")) throw new ArgumentException("path");
                foreach (char c in path) if (c < ' ') throw new ArgumentException("path");
                return "\"" + path + "\"";
            }

            static string Codec(bool fallback, bool gif)
            {
                if (fallback) return gif ? "-c:v mpeg4 -q:v 2" : "-c:v mpeg4 -q:v 4";
                return gif ? "-c:v libx264 -preset ultrafast -crf 16" : "-c:v libx264 -preset ultrafast -crf 23";
            }

            // Numbers checked here, nothing else enters
            public static string RecordArgs(Rectangle r, int fps, bool cursor, int maxSec, bool fallback, bool gif, string outPath)
            {
                if (Array.IndexOf(Rates, fps) < 0) throw new ArgumentOutOfRangeException("fps");
                if (r.Width < MinSide || r.Height < MinSide || r.Width > MaxSide || r.Height > MaxSide || (r.Width & 1) != 0 || (r.Height & 1) != 0) throw new ArgumentOutOfRangeException("area");
                if (Math.Abs((long)r.X) > 100000 || Math.Abs((long)r.Y) > 100000) throw new ArgumentOutOfRangeException("area");
                if (maxSec < 1 || maxSec > MaxMp4Sec) throw new ArgumentOutOfRangeException("maxSec");
                return string.Format(CultureInfo.InvariantCulture,
                    "-hide_banner -loglevel error -nostats -f gdigrab -framerate {0} -draw_mouse {1} -offset_x {2} -offset_y {3} -video_size {4}x{5} -i desktop -t {6} {7} -pix_fmt yuv420p -movflags +faststart -y {8}",
                    fps, cursor ? 1 : 0, r.X, r.Y, r.Width, r.Height, maxSec, Codec(fallback, gif), QuotePath(outPath));
            }

            const string GifScale = "scale='min(960,iw)':-1:flags=lanczos";

            public static string PaletteArgs(string src, string palette)
            {
                return "-hide_banner -loglevel error -nostdin -y -i " + QuotePath(src) + " -vf \"" + GifScale + ",palettegen=stats_mode=diff\" " + QuotePath(palette);
            }

            public static string GifArgs(string src, string palette, string outPath)
            {
                return "-hide_banner -loglevel error -nostdin -y -i " + QuotePath(src) + " -i " + QuotePath(palette) +
                    " -lavfi \"" + GifScale + "[x];[x][1:v]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle\" -loop 0 " + QuotePath(outPath);
            }

            // Null when running, else why not
            public string Start(string exe, bool fallback)
            {
                Fallback = fallback;
                string args;
                try { args = RecordArgs(Area, Fps, Cursor, Gif ? MaxGifSec : MaxMp4Sec, fallback, Gif, Gif ? TempPath : OutPath); }
                catch (Exception ex) { Log.Write("rekam layar args: " + ex.Message); return Lang.T("Area tidak valid"); }
                var psi = new ProcessStartInfo(exe, args)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    RedirectStandardError = true,
                    StandardErrorEncoding = Encoding.UTF8,
                    WorkingDirectory = Path.GetTempPath()
                };
                proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
                proc.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (tail) { tail.Enqueue(e.Data); if (tail.Count > 6) tail.Dequeue(); } };
                proc.Exited += delegate { ThreadPool.QueueUserWorkItem(delegate { Finish(); }); };
                try { proc.Start(); }
                catch (Exception ex) { Log.Write("rekam layar mulai: " + ex.Message); proc.Dispose(); proc = null; return Lang.T("ffmpeg tidak bisa dijalankan"); }
                job = KillWithUs(proc);
                StartUtc = DateTime.UtcNow;
                try { proc.BeginErrorReadLine(); } catch (Exception) { }
                return null;
            }

            // Stopped by the island: q finalizes the file
            public void Stop()
            {
                if (stopping) return;
                stopping = true;
                var p = proc;
                ThreadPool.QueueUserWorkItem(delegate { Quit(p, 6000); });
            }

            // Tepi closing: no GIF pass, the MP4 is kept
            public void StopNow()
            {
                abandonGif = true;
                stopping = true;
                if (Thread.VolatileRead(ref ended) == 0) Quit(proc, 3000);
                done.WaitOne(2000);
            }

            void Quit(Process p, int waitMs)
            {
                if (p == null) return;
                try
                {
                    if (p.HasExited) return;
                    p.StandardInput.Write('q');
                    p.StandardInput.Flush();
                    p.StandardInput.Close();
                }
                catch (Exception ex) { Log.Write("rekam layar q: " + ex.Message); }
                try
                {
                    if (p.WaitForExit(waitMs)) return;
                    killed = true;
                    p.Kill();
                }
                catch (Exception ex) { Log.Write("rekam layar stop: " + ex.Message); }
            }

            public string LastLine()
            {
                lock (tail) return tail.Count > 0 ? tail.ToArray()[tail.Count - 1] : null;
            }

            public bool NoEncoder
            {
                get { lock (tail) foreach (var l in tail) if (l.IndexOf("libx264", StringComparison.OrdinalIgnoreCase) >= 0 || l.IndexOf("Unknown encoder", StringComparison.OrdinalIgnoreCase) >= 0) return true; return false; }
            }

            void Finish()
            {
                if (Interlocked.Exchange(ref ended, 1) != 0) return;
                int code = -1;
                try { proc.WaitForExit(); code = proc.ExitCode; } catch (Exception) { }
                string rec = Gif ? TempPath : OutPath;
                if (killed || code != 0 || !Finalized(rec))
                {
                    string line = LastLine();
                    Error = killed ? Lang.T("ffmpeg tidak berhenti") : line != null ? Short(line) : Lang.F("ffmpeg berhenti ({0})", code);
                    Log.Write("rekam layar: kode " + code + " " + (line ?? ""));
                    TryDelete(rec);
                }
                else if (Gif && abandonGif)
                {
                    // Kept as MP4 rather than lost
                    try { File.Move(TempPath, Path.ChangeExtension(OutPath, ".mp4")); } catch (Exception ex) { Log.Write("rekam layar simpan: " + ex.Message); }
                }
                else if (Gif)
                {
                    try { MakeGif(); }
                    catch (Exception ex) { Error = Short(ex.Message); TryDelete(OutPath); }
                    TryDelete(TempPath);
                    TryDelete(PalettePath);
                }
                CloseJob();
                try { proc.Dispose(); } catch (Exception) { }
                done.Set();
                var h = Ended;
                if (h != null) h(this);
            }

            static string Short(string s)
            {
                s = s.Replace("\r", " ").Replace("\n", " ").Trim();
                return s.Length > 120 ? s.Substring(0, 120) + "…" : s;
            }

            // Two passes: palette first, frames not held in memory
            void MakeGif()
            {
                string exe = Converter.Tool("ffmpeg");
                if (exe == null) throw new FileNotFoundException(Lang.T("ffmpeg tidak ditemukan"));
                RunTool(exe, PaletteArgs(TempPath, PalettePath));
                RunTool(exe, GifArgs(TempPath, PalettePath, OutPath));
                if (!File.Exists(OutPath) || new FileInfo(OutPath).Length < 64) throw new IOException(Lang.T("GIF gagal dibuat"));
            }

            void RunTool(string exe, string args)
            {
                var psi = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, StandardErrorEncoding = Encoding.UTF8, WorkingDirectory = Path.GetTempPath() };
                using (var p = Process.Start(psi))
                {
                    IntPtr j = KillWithUs(p);
                    try
                    {
                        try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch (Exception) { }
                        string err = p.StandardError.ReadToEnd();
                        p.WaitForExit();
                        if (p.ExitCode != 0) throw new InvalidOperationException(err.Trim().Length > 0 ? err.Trim() : "ffmpeg " + p.ExitCode);
                    }
                    finally { if (j != IntPtr.Zero) CloseHandle(j); }
                }
            }

            // MP4 is finished once its moov box exists
            public static bool Finalized(string path)
            {
                try
                {
                    using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        var b = new byte[16];
                        long at = 0, len = f.Length;
                        bool typed = false;
                        for (int n = 0; n < 64 && at + 8 <= len; n++)
                        {
                            f.Position = at;
                            if (f.Read(b, 0, 16) < 8) return false;
                            long size = (uint)(b[0] << 24 | b[1] << 16 | b[2] << 8 | b[3]);
                            string type = Encoding.ASCII.GetString(b, 4, 4);
                            if (n == 0) typed = type == "ftyp";
                            if (type == "moov") return typed;
                            if (size == 1) size = (long)((ulong)b[8] << 56 | (ulong)b[9] << 48 | (ulong)b[10] << 40 | (ulong)b[11] << 32 | (ulong)b[12] << 24 | (ulong)b[13] << 16 | (ulong)b[14] << 8 | b[15]);
                            else if (size == 0) return false;
                            if (size < 8) return false;
                            at += size;
                        }
                    }
                }
                catch (Exception) { }
                return false;
            }

            void CloseJob()
            {
                if (job == IntPtr.Zero) return;
                CloseHandle(job);
                job = IntPtr.Zero;
            }

            // Job object: ffmpeg dies with Tepi
            [StructLayout(LayoutKind.Sequential)]
            struct JobLimits
            {
                public long PerProcessUserTimeLimit, PerJobUserTimeLimit;
                public uint LimitFlags;
                public UIntPtr MinimumWorkingSetSize, MaximumWorkingSetSize;
                public uint ActiveProcessLimit;
                public UIntPtr Affinity;
                public uint PriorityClass, SchedulingClass;
                public ulong ReadOps, WriteOps, OtherOps, ReadBytes, WriteBytes, OtherBytes;
                public UIntPtr ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed;
            }

            [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateJobObject(IntPtr attributes, string name);
            [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetInformationJobObject(IntPtr job, int infoClass, ref JobLimits info, int size);
            [DllImport("kernel32.dll", SetLastError = true)] static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
            [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);

            static IntPtr KillWithUs(Process p)
            {
                try
                {
                    IntPtr j = CreateJobObject(IntPtr.Zero, null);
                    if (j == IntPtr.Zero) return IntPtr.Zero;
                    var info = new JobLimits { LimitFlags = 0x2000 };
                    if (SetInformationJobObject(j, 9, ref info, Marshal.SizeOf(typeof(JobLimits))) && AssignProcessToJobObject(j, p.Handle)) return j;
                    Log.Write("rekam layar job: " + Marshal.GetLastWin32Error());
                    CloseHandle(j);
                }
                catch (Exception ex) { Log.Write("rekam layar job: " + ex.Message); }
                return IntPtr.Zero;
            }
        }

        partial class PrefsWindow
        {
            // Rak dan berkas: screenshot group
            void CaptureRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Screenshot dan rekaman"));
                add(Row(Lang.T("Preview screenshot"), Lang.T("Gambar yang disalin tampil di island"), Switch("shots", true, null)));
                add(Row(Lang.T("Tampil di rekaman layar"), Lang.T("Mati: island, Dock, bar atas, dan jendela lirik tidak ikut terekam"), CaptureSwitch()));
                var delayRow = Row(Lang.T("Screenshot tertunda"), Lang.T("Hitung mundur 3 atau 5 detik, dari menu tray"), Switch("shots.delay", false, null));
                delayRow.Glyph = (char)0xE722;
                add(delayRow);
                var pinRow = Row(Lang.T("Sematkan screenshot"), Lang.T("Tombol di pratinjau. Gambar menempel di atas jendela lain"), Switch("shots.pin", false, null));
                pinRow.Glyph = (char)0xE718;
                add(pinRow);
                add(SubRow("files-rec"));
            }

            // Berkas dan layar › Rekam layar
            void ScreenRecRows(Action<KitRow> add)
            {
                bool recOn = settings.GetBool("screenrec", false);
                bool ffmpeg = Converter.Tool("ffmpeg") != null;
                var recRow = Row(Lang.T("Rekam layar"), (ffmpeg ? Lang.T("Area pilihan ke MP4 atau GIF lewat ffmpeg") : Lang.T("Perlu ffmpeg terpasang")) + ". " + Lang.T("Memakai CPU hanya selama merekam"),
                    Switch("screenrec", false, on => { island.SetFlag("screenrec", on); Relayout(); }));
                recRow.Glyph = (char)0xE714;
                add(recRow);
                if (!recOn && !listing) { add(Turunan("Format rekaman", "Frame per detik", "Rekam kursor")); return; }
                var format = Seg(new[] { "MP4", "GIF" }, settings.Get("screenrec.format", "mp4") == "gif" ? 1 : 0, i => island.SetChoice("screenrec.format", i == 1 ? "gif" : "mp4"));
                format.Enabled = recOn;
                add(Row(Lang.T("Format rekaman"), Lang.T("MP4 paling lama 1 jam, GIF 1 menit dan selebar 960 px"), format));
                var rates = Array.ConvertAll(ScreenRec.Rates, r => r.ToString());
                var fps = Seg(rates, Math.Max(0, Array.IndexOf(ScreenRec.Rates, ScreenRec.Rate(settings.GetInt("screenrec.fps", 15)))), i => island.SetChoice("screenrec.fps", rates[i]));
                fps.Enabled = recOn;
                add(Row(Lang.T("Frame per detik"), Lang.T("Makin tinggi makin halus; CPU dan ukuran berkas ikut naik"), fps));
                var cursor = Switch("screenrec.cursor", true, null);
                cursor.Enabled = recOn;
                add(Row(Lang.T("Rekam kursor"), null, cursor));
            }
        }
    }
}
