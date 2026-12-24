using System;
using System.Collections.Generic;
using System.Drawing;

namespace Tepi
{
    partial class Island
    {
        readonly float[] rawBands = new float[Spectrum.Bands], bands = new float[Spectrum.Bands];
        readonly Spring lyricScroll = new Spring(0, 240, 30, 0.01f);
        readonly Roller taskRoller = new Roller();
        float orbitPhase, calmPhase;
        const float LyricLineH = 30f;

        SizeF ViewSize(View v)
        {
            if (UprightNow(v)) return SideSize(v);
            switch (v)
            {
                case View.Idle: return new SizeF(IdleWidth(), 34);
                case View.Media: return new SizeF(MediaWidth(), 38);
                case View.Lyric: return new SizeF(LyricWidth(), 38);
                case View.Track: return new SizeF(384, 80);
                case View.Agent: return new SizeF(AgentWidth(), 38);
                case View.Approve: return new SizeF(ApproveWidth(), ApproveHeight());
                case View.Done: return new SizeF(414, 70);
                case View.Notif: return new SizeF(404, 66);
                case View.Volume: return new SizeF(300, 44);
                case View.Power: return new SizeF(PowerWidth(), 48);
                case View.Network: return new SizeF(NetworkWidth(), 48);
                case View.Privacy: return new SizeF(PrivacyWidth(), 40);
                case View.Info: return new SizeF(InfoWidth(), 42);
                case View.Task: return new SizeF(TaskWidth(), 38);
                case View.Deadline: return new SizeF(DeadlineWidth(), 74);
                case View.Timer: return new SizeF(TimerWidth(), 38);
                case View.Brightness: return new SizeF(300, 44);
                case View.AudioDevice: return new SizeF(AudioDeviceWidth(), 52);
                case View.ShelfDrop: return new SizeF(ShelfDropWidth(), dropActive ? 64 : 46);
                case View.Pray: return new SizeF(PrayWidth(), 44);
                case View.Remind: return new SizeF(RemindWidth(), 58);
                case View.Prompter: return new SizeF(PrompterW, PrompterH);
                case View.Class: return new SizeF(ClassWidth(), 38);
                case View.Download: return new SizeF(DownloadWidth(), 38);
                case View.Locks: return new SizeF(LocksWidth(), 42);
                case View.Shot: return new SizeF((OcrShown ? 440 : 382) + ShotBlurW - 52 + (ShotPinOn ? ShotPinW + 6 : 0), 76);
                case View.Mic: return new SizeF(MicWidth(), 42);
                case View.Drive: return new SizeF(DriveWidth(), 64);
                case View.Run: return new SizeF(RunWidth(), 38);
                case View.Activity: return new SizeF(ActWidth(), ActHeight());
                case View.Meet: return new SizeF(MeetWidth(), 38);
                case View.Mirror: return new SizeF(MirrorW, MirrorH);
                case View.Terima: return new SizeF(TerimaW, TerimaH);
                case View.Kirim: return new SizeF(KirimW, KirimHeight());
                case View.Convert: return new SizeF(ConvertW, ConvertHeight());
                case View.Otp: return new SizeF(OtpWidth(), 64);
                case View.Dictate: return new SizeF(DictWidth(), DictHeight());
                case View.Record: return new SizeF(CaptureShown ? CaptureWidth() : RapatWidth(), 38);
                case View.Mini: return MiniSize();
                default: return new SizeF(PanelW, PanelHeight());
            }
        }

        float ViewRadius(View v, SizeF s)
        {
            if (UprightNow(v)) return s.Width / 2;
            switch (v)
            {
                case View.Panel:
                case View.Approve: return 30;
                case View.Track:
                case View.Done:
                case View.Notif:
                case View.Deadline:
                case View.Shot:
                case View.Drive:
                case View.Otp:
                case View.Prompter: return 26;
                case View.Mirror: return 28;
                case View.Terima: return 28;
                case View.Kirim: return 28;
                case View.Convert: return 26;
                case View.Activity: return Math.Min(s.Height / 2, 24);
            }
            return s.Height / 2;
        }

        void DrawView(View v, float w, float h, DateTime now)
        {
            if (UprightNow(v)) { DrawSide(v, w, h, now); return; }
            switch (v)
            {
                case View.Idle: DrawIdle(w, h, now); break;
                case View.Media: DrawMedia(w, h, now); break;
                case View.Lyric: DrawLyric(w, h, now); break;
                case View.Track: DrawTrack(w, h); break;
                case View.Agent: DrawAgent(w, h); break;
                case View.Approve: DrawApprove(w, h); break;
                case View.Done: DrawDone(w, h, now); break;
                case View.Notif: DrawNotif(w, h); break;
                case View.Volume: DrawVolume(w, h, now); break;
                case View.Power: DrawPower(w, h); break;
                case View.Network: DrawNetwork(w, h); break;
                case View.Privacy: DrawPrivacy(w, h); break;
                case View.Info: DrawInfo(w, h); break;
                case View.Task: DrawTask(w, h, now); break;
                case View.Deadline: DrawDeadline(w, h); break;
                case View.Timer: DrawTimer(w, h, now); break;
                case View.Brightness: DrawBrightness(w, h, now); break;
                case View.AudioDevice: DrawAudioDevice(w, h); break;
                case View.ShelfDrop: DrawShelfDrop(w, h, now); break;
                case View.Pray: DrawPray(w, h, now); break;
                case View.Remind: DrawRemind(w, h, now); break;
                case View.Prompter: DrawPrompter(w, h, now); break;
                case View.Class: DrawClass(w, h, now); break;
                case View.Download: DrawDownload(w, h, now); break;
                case View.Locks: DrawLocks(w, h); break;
                case View.Shot: DrawShot(w, h); break;
                case View.Mic: DrawMic(w, h); break;
                case View.Drive: DrawDrive(w, h); break;
                case View.Run: DrawRun(w, h); break;
                case View.Activity: DrawActs(w, h); break;
                case View.Meet: DrawMeet(w, h); break;
                case View.Mirror: DrawMirror(w, h); break;
                case View.Terima: DrawTerima(w, h, now); break;
                case View.Kirim: DrawKirim(w, h, now); break;
                case View.Convert: DrawConvert(w, h, now); break;
                case View.Otp: DrawOtp(w, h); break;
                case View.Dictate: DrawDictate(w, h, now); break;
                case View.Record: if (CaptureShown) DrawCapture(w, h); else DrawRapat(w, h); break;
                case View.Mini: DrawMini(w, h, now); break;
                case View.Panel: DrawPanel(w, h, now); break;
            }
        }

        // Per-frame state besides springs

        void StepViews(float dt, DateTime now)
        {
            volBar.Step(dt);
            batteryFill.Step(dt);
            lyricScroll.Step(dt);
            drift.Step(dt);
            listDrop.Step(dt);
            // Clock-based: same speed at any rate
            orbitPhase = StageStill ? 0.12f : (float)(clock.Elapsed.TotalSeconds / 1.15 % 1);
            calmPhase = StageStill ? 0.12f : (float)(clock.Elapsed.TotalSeconds / 1.8 % 1);
            if (spectrum.Active) spectrum.CopyBands(rawBands);
            bool on = mediaInfo.Playing && spectrum.Active;
            for (int i = 0; i < bands.Length; i++)
            {
                float target = on ? rawBands[i] : 0;
                float rate = target > bands[i] ? 22f : 6f;
                bands[i] += (target - bands[i]) * Math.Min(1f, rate * dt);
            }
            if (LyricsReady) FollowLyric(now);
            if (DesiredView() != current) Kick();
        }

        // New line under the playhead: old one rolls out
        void FollowLyric(DateTime now)
        {
            int at = lyrics.IndexAt(mediaInfo.Position(now));
            if (at == lyricIndex) return;
            lyricPrev = lyricIndex;
            lyricIndex = at;
            lyricSwitchUtc = now;
            lyricScroll.Target = LyricLineH * Math.Max(0, at);
            // Redraw only where lines show
            bool shown = current == View.Lyric || (current == View.Panel && page == PageMusic);
            if (shown) Kick();
        }

        // Lyric motion runs in live areas
        bool ViewsMoving(DateTime now)
        {
            return !volBar.Settled || !batteryFill.Settled || !drift.Settled || !listDrop.Settled || volRoller.Moving(now) || taskRoller.Moving(now);
        }

        readonly Spring drift = new Spring(0, 300, 30, 0.05f);
        DateTime driftSince;

        // Group glides to its new balance
        float Drift(float to)
        {
            if (driftSince != viewSinceUtc || Anim.Reduced || StageStill) { driftSince = viewSinceUtc; drift.Snap(to); }
            else drift.Target = to;
            return drift.Value;
        }

        // Views still redrawn whole at ambient rate
        bool Live(DateTime now)
        {
            if (StageStill) return false;
            if (current == View.Approve || PrompterRunning()) return true;
            if (current == View.ShelfDrop && dropActive && !StageOn) return true;
            return false;
        }

        // Bars move only while spectrum feeds them
        float BarsFps()
        {
            if (!mediaInfo.Playing) return 0;
            bool rest = true;
            foreach (var b in bands) if (b > 0.004f) { rest = false; break; }
            // Silent and flat: poll slowly until sound
            if (spectrum.Active) return rest && spectrum.Quiet ? QuietBarsFps : PowerLow ? BarsLiveFps / 2 : BarsLiveFps;
            return rest ? 0 : BarsLiveFps;
        }

        const float QuietBarsFps = 12;
        float barsFpsSet;

        // Rate the bars area was recorded with
        float BarsDeclared() { return barsFpsSet = BarsFps(); }

        // Rate changed since recorded: full frame redeclares
        void BarsRateCheck()
        {
            if (BarsFps() != barsFpsSet) frameDirty = true;
        }

        // Half a device pixel per step
        float ProgressFps(float width)
        {
            if (!mediaInfo.Playing || mediaInfo.DurationMs <= 0) return 0;
            return Clamp((float)(width * scale * 2000 / mediaInfo.DurationMs), 0.5f, 10f);
        }

        // Idle

        bool PrivacyOn { get { return micHolders.Length + camHolders.Length > 0; } }

        // Eyes and their gap before the clock
        // Keycaps plus the awake cup
        int IdleMarks { get { return LockMarks + (AwakeOn ? 1 : 0); } }

        const float IdleEyeK = 1.2f;

        // Idle face: eyes unless set to clock
        bool IdleEyes { get { return EyesOn && settings.Get("idle.face", "eyes") != "clock"; } }

        // Idle clock weight: normal or bold
        Font IdleClockFont() { return settings.Get("idle.clock.weight", "normal") == "bold" ? Ink.DisplayBold(15.5f) : Ink.Display(15.5f); }

        float IdleWidth() { return IdleCoreWidth() + SlotWidth("idle.left") + SlotWidth("idle.right"); }

        float IdleCoreWidth() { return (IdleEyes ? 96 : 112) + (PrivacyOn || unread > 0 ? 44 : 0) + (emblem != null ? 30 : 0) + IdleMarks * 26 + (IdleMarks > 0 ? 2 : 0); }

        float IdleFaceX(float core) { return core / 2 + (emblem != null ? 15 : 0) - (IdleMarks * 13 + (IdleMarks > 0 ? 1 : 0)); }

        char PrivacyGlyph { get { return camHolders.Length > 0 ? Ink.IcoCam : MicSilenced ? IcoMicOff : Ink.IcoMic; } }

        const float SlotEnd = 16f;

        // Shift for equal room at both ends
        float IdleLean(float lw, float rw)
        {
            float core = IdleCoreWidth(), at = IdleFaceX(core);
            float half = IdleEyes ? (EyeGap / 2 + EyeW) * IdleEyeK : clockRoller.Width(p, IdleClockFont()) / 2 - Ink.BearRight(clockRoller.Value, IdleClockFont());
            float left = lw > 0 ? SlotEnd : emblem != null ? 13 : PrivacyOn ? 22 - Ink.IconHalf(PrivacyGlyph, 12f) : at - half;
            float right = rw > 0 ? SlotEnd : unread > 0 ? 13.5f : LockMarks > 0 ? 14 : AwakeOn ? 21 - Ink.IconHalf(IcoAwake, 12f) : core - at - half;
            return (right - left) / 2;
        }

        // Slots flank the usual idle face
        void DrawIdle(float w, float h, DateTime now)
        {
            float lw = SlotWidth("idle.left"), rw = SlotWidth("idle.right");
            var st = g.Save();
            g.TranslateTransform(Drift(IdleLean(lw, rw)), 0);
            if (lw > 0) TextLead(SlotText("idle.left"), SlotFont("idle.left"), p.T.Sub, SlotEnd, h / 2, 2000);
            if (rw > 0) TextEnd(SlotText("idle.right"), SlotFont("idle.right"), p.T.Sub, w - SlotEnd, h / 2, 2000);
            g.TranslateTransform(lw, 0);
            DrawIdleCore(w - lw - rw, h, now);
            g.Restore(st);
        }

        void DrawIdleCore(float w, float h, DateTime now)
        {
            float cy = h / 2, shift = emblem != null ? 15 : 0, clockX = IdleFaceX(w);
            if (emblem != null) DrawEmblem(24, cy, 10.5f);
            // Lock keycaps at the right, Caps outermost
            float kx = w - 21 - (unread > 0 ? 28 : 0);
            if (CapsShown) { Keycap(kx, cy, 7f, "A", true); kx -= 26; }
            if (NumShown) { Keycap(kx, cy, 7f, "1", true); kx -= 26; }
            if (AwakeOn) p.Icon(IcoAwake, 12f, p.T.Sub, kx, cy);
            if (IdleEyes) DrawEyes(clockX, cy, IdleEyeK);
            else clockRoller.Draw(p, IdleClockFont(), p.T.Text, clockX, cy, StringAlignment.Center, now);
            if (PrivacyOn)
            {
                bool off = MicSilenced && camHolders.Length == 0;
                p.Icon(PrivacyGlyph, 12f, off ? p.T.Negative : p.T.Sub, 22 + shift * 2, cy);
            }
            if (unread > 0) DrawCount(w - 22, cy, unread);
            else countShown = 0;
        }

        // Inverted dot: something waits for you
        void DrawCount(float cx, float cy, int n)
        {
            string s = n > 9 ? "9+" : n.ToString();
            // New count: a small pop
            if (n != countShown) { countShown = n; countUtc = Anim.Reduced ? DateTime.MinValue : DateTime.UtcNow; }
            float k = 0.7f + 0.3f * Ease.Pop((float)(DateTime.UtcNow - countUtc).TotalSeconds / 0.3f), r = 8.5f * k;
            p.Circle(cx, cy, r, p.T.Text);
            p.TextCenter(s, Ink.Semi(10.5f * k), p.T.Bg, cx, cy);
        }

        int countShown;
        DateTime countUtc = DateTime.MinValue;

        bool CountMoving() { return (DateTime.UtcNow - countUtc).TotalSeconds < 0.32;
        }

        // Music

        float MediaWidth()
        {
            float t = p.G == null ? 0 : p.Measure(MediaLine(), Ink.Semi(12.5f));
            return Clamp(t + 112, 236, 400);
        }

        string MediaLine()
        {
            return mediaInfo.Artist.Length > 0 ? mediaInfo.Title + "  ·  " + mediaInfo.Artist : mediaInfo.Title;
        }

        readonly System.Collections.Generic.Dictionary<int, Bitmap> coverCache = new System.Collections.Generic.Dictionary<int, Bitmap>();
        Bitmap coverSource;

        // Integer key: no string per frame
        int CoverKey(float size, float radius) { return ((int)Math.Round(size * 10) * 1000 + (int)Math.Round(radius * 10)) * 1000 + (int)Math.Round(scale * 100); }

        static Bitmap BakeCover(Bitmap src, float size, float radius, float scale)
        {
            int px = (int)Math.Ceiling(size * scale);
            DrawGate.Wait();
            var baked = new Bitmap(px, px, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var bg = Graphics.FromImage(baked))
            {
                bg.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                bg.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                bg.ScaleTransform(scale, scale);
                using (var bp = new Painter { G = bg }) bp.Image(src, new RectangleF(0, 0, size, size), radius);
            }
            return baked;
        }

        // Cover baked once per size
        void DrawCover(RectangleF r, float radius)
        {
            var src = mediaInfo.Cover;
            if (src != null)
            {
                if (!ReferenceEquals(src, coverSource))
                {
                    foreach (var b in coverCache.Values) b.Dispose();
                    coverCache.Clear();
                    coverSource = src;
                }
                int key = CoverKey(r.Width, radius);
                Bitmap baked;
                if (!coverCache.TryGetValue(key, out baked))
                {
                    baked = BakeCover(src, r.Width, radius, scale);
                    coverCache[key] = baked;
                }
                var mode = g.InterpolationMode;
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                var dst = new RectangleF(r.X, r.Y, baked.Width / scale, baked.Height / scale);
                if (p.Alpha >= 0.99f) g.DrawImage(baked, dst);
                else
                    using (var attr = new System.Drawing.Imaging.ImageAttributes())
                    {
                        attr.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = p.Alpha });
                        g.DrawImage(baked, new[] { dst.Location, new PointF(dst.Right, dst.Y), new PointF(dst.X, dst.Bottom) },
                            new RectangleF(0, 0, baked.Width, baked.Height), GraphicsUnit.Pixel, attr);
                    }
                g.InterpolationMode = mode;
                return;
            }
            else
            {
                p.FillRound(r, radius, p.T.Fill);
                p.Icon('\uE8D6', r.Height * 0.42f, p.T.Sub, r.X + r.Width / 2, r.Y + r.Height / 2);
            }
        }

        // Spectrum in the cover's colour, redrawn alone
        void DrawBars(float right, float cy, int count, float maxH, float barW, float gap)
        {
            float x = right - count * (barW + gap) + gap;
            LiveRect(new RectangleF(x, cy - maxH / 2, right - x, maxH), BarsDeclared(), () => BarsSig(count, maxH), t => Waveform(right, cy, count, maxH, barW, gap, CoverInk(t)));
        }

        // Spring heights in half device pixels
        int BarsSig(int count, float maxH)
        {
            if (!mediaInfo.Playing) return 0;
            BarsRateCheck();
            int sig = CoverInk(DateTime.UtcNow).ToArgb();
            for (int i = 0; i < count; i++)
                sig = sig * 31 + (int)(Ease.Clamp01(wave[WaveBands[i % WaveBands.Length] % Spectrum.Bands].Value) * (maxH - 3) * scale * 2);
            return sig;
        }

        void DrawProgress(float x0, float x1, float y, float thickness, DateTime now)
        {
            if (mediaInfo.DurationMs <= 0) return;
            float f = scrubbing ? scrubFrac : (float)(mediaInfo.Position(now) / mediaInfo.DurationMs);
            p.FillRound(new RectangleF(x0, y, x1 - x0, thickness), thickness / 2, p.T.Line);
            p.FillRound(new RectangleF(x0, y, Math.Max(thickness, (x1 - x0) * Ease.Clamp01(f)), thickness), thickness / 2, p.T.Progress);
            if (thickness >= 3) DrawKnob(x0 + (x1 - x0) * Ease.Clamp01(f), y + thickness / 2, x0, x1);
        }

        // Art left, waveform right, text between
        void DrawMedia(float w, float h, DateTime now)
        {
            float cy = h / 2, cap = Math.Min(19, h / 2);
            DrawCover(new RectangleF(cap - 12, cy - 12, 24, 24), 6);
            // Trailing slot: waveform, play/pause under the pointer
            float slotX = w - cap;
            AddHit(new RectangleF(w - 2 * cap - 4, 0, 2 * cap + 4, h), "mediaPlay", MediaPlayAct());
            // Bars hand over to play/pause
            float mk = HoverK("mediaPlay"), a0 = p.Alpha;
            if (mk < 1) { p.Alpha = a0 * (1 - mk); DrawBars(slotX + 12, cy, 5, 16, 3f, 2.4f); }
            if (mk > 0)
            {
                p.Alpha = a0 * mk;
                var slot = new RectangleF(slotX - 12, cy - 12, 24, 24);
                float s = Squish("mediaPlay", slot, 0.9f);
                p.Symbol(mediaInfo.Playing ? Sym.Pause : Sym.Play, slotX, cy, 13f * (0.8f + 0.2f * mk), p.T.Text);
                Unsquish(slot, s);
            }
            p.Alpha = a0;
            // Title primary, artist secondary, centred between
            float left = 2 * cap - 0.5f, avail = w - 2 * left;
            string title = mediaInfo.Title, tail = MediaTail();
            Font tf = Ink.Headline, af = Ink.Text(14.5f);
            if (p.Measure(title, tf) + p.Measure(tail, af) > avail) { tf = Ink.Semi(13.5f); af = Ink.Text(13.5f); }
            float tw = p.Measure(title, tf), aw = p.Measure(tail, af);
            float lean = Ink.BearRight(tail.Length > 0 ? tail : title, tail.Length > 0 ? af : tf) - Ink.BearLeft(title, tf);
            float x = left + Math.Max(0, (avail - tw - aw + lean) / 2);
            p.Text(title, tf, p.T.Text, x, cy, Math.Min(tw + 2, avail), StringAlignment.Near);
            if (tw < avail - 24) p.Text(tail, af, p.T.Sub, x + tw, cy, left + avail - x - tw, StringAlignment.Near);
            Hairline(w, h, cap);
        }

        // Progress hairline, inset along the bottom
        void Hairline(float w, float h, float cap)
        {
            if (mediaInfo.DurationMs <= 0) return;
            var line = new RectangleF(cap, h - LineFoot(5), w - 2 * cap, 2);
            LiveRect(line, ProgressFps(line.Width), t =>
            {
                float f = Ease.Clamp01((float)(mediaInfo.Position(t) / mediaInfo.DurationMs));
                p.FillRound(line, 1, Ink.A(p.T.Text, 0.1f));
                p.FillRound(line, 1, p.Split(line.X, line.Width, line.X + line.Width * f, Ink.A(p.T.Text, 0.3f), Color.Transparent));
            });
        }

        string LyricText(int i)
        {
            if (lyrics == null || i < 0 || i >= lyrics.Lines.Count) return "";
            var line = lyrics.Lines[i];
            return LatinOn && line.Roman != null ? line.Roman : line.Text;
        }

        bool LatinOn { get { return turReading || settings.GetBool("lyrics.latin", false); } }

        float lyricW;
        string lyricWKey;

        // Grow fast, shrink late: fewer morphs
        float LyricWidth()
        {
            if (p.G == null || !LyricsReady) return 260;
            int i = Math.Max(0, lyricIndex);
            float t = 0;
            for (int k = i; k < Math.Min(lyrics.Lines.Count, i + 3); k++) t = Math.Max(t, p.Measure(LyricText(k), Ink.Display(14.5f)));
            float want = Clamp(t + 92, 220, 500);
            if (lyricWKey != lyrics.Key || want > lyricW || want < lyricW - 70) { lyricW = want; lyricWKey = lyrics.Key; }
            return lyricW;
        }

        // Current line; new lines roll up
        void DrawLyric(float w, float h, DateTime now)
        {
            float cy = h / 2, cap = Math.Min(19, h / 2);
            // Media's cover and bars, unmoved
            DrawCover(new RectangleF(cap - 12, cy - 12, 24, 24), 6);
            DrawBars(w - cap + 12, cy, 5, 16, 3f, 2.4f);
            Hairline(w, h, cap);
            if (!LyricsReady) return;
            // Line roll redraws alone, above the hairline
            LiveRect(new RectangleF(2 * cap + 2, 0, w - 4 * cap - 4, h - LineFoot(5) - 1), t => PaintLyric(w, h, t));
        }

        double PaintLyric(float w, float h, DateTime now)
        {
            float cy = h / 2;
            double pos = mediaInfo.Position(now);
            float cap = Math.Min(19, h / 2);
            float t = (float)(now - lyricSwitchUtc).TotalSeconds;
            float roll = Springs.Progress(t, 0.42f, 0.8f), fade = Ease.OutCubic(t / 0.24f);
            float left = 2 * cap + 2, avail = w - 2 * left;
            var font = Ink.Display(14.5f);
            float alpha = p.Alpha, travel = Anim.Reduced ? 0 : 16;
            if (fade < 1 && lyricPrev >= 0)
            {
                p.Alpha = alpha * (1 - fade);
                p.Text(LyricText(lyricPrev), font, p.T.Text, left + avail / 2, cy - roll * travel, avail, StringAlignment.Center);
            }
            if (lyricIndex >= 0)
            {
                p.Alpha = alpha * fade;
                p.Text(LyricText(lyricIndex), font, p.T.Text, left + avail / 2, cy + (1 - roll) * travel, avail, StringAlignment.Center);
            }
            p.Alpha = alpha;
            // Roll at 60, wake next line
            if (t < 0.9f) return 1 / 60.0;
            if (!mediaInfo.Playing) return 0;
            double next = lyricIndex >= 0 ? lyrics.NextAt(lyricIndex) : lyrics.Lines.Count > 0 ? lyrics.Lines[0].AtMs : double.MaxValue;
            return next == double.MaxValue ? 0 : Math.Max(0.01, (next - pos) / 1000 + 0.005);
        }

        void DrawTrack(float w, float h)
        {
            float cy = h / 2;
            DrawCover(new RectangleF(14, cy - 26, 52, 52), 13);
            p.Text(mediaInfo.Title, Ink.Semi(14.5f), p.T.Text, 80, cy - 10, w - 80 - 54, StringAlignment.Near);
            p.Text(mediaInfo.Artist, Ink.Text(12.5f), p.T.Sub, 80, cy + 11, w - 80 - 54, StringAlignment.Near);
            DrawBars(w - 14, cy, 4, 22, 3.4f, 3f);
            AddHit(new RectangleF(0, 0, w, h), "track", delegate { Expand(PageMusic); });
        }

        // Agents

        const int ApproveMaxLines = 10, ApproveScrollMax = 300;
        const float ApproveW = 452, ApproveDiffW = 520;
        readonly StringFormat approveMeasure = new StringFormat(StringFormat.GenericTypographic);

        // Diffs get room; no bubble beside approvals
        float ApproveWidth() { return approvals.Count == 0 ? ApproveW : approvals[0].Kind == "question" ? AskW : approvals[0].Diff != null ? ApproveDiffW : ApproveW; }

        // Plans scroll further than commands
        static int ScrollMax(Approval a) { return a.Kind == "plan" ? 900 : ApproveScrollMax; }

        string ApproveText(Approval a) { return a.Detail.Length > 0 ? a.Detail : a.Tool; }

        // Diff rows wrapped once per card
        List<KeyValuePair<DiffLine, string>> DiffRows(Approval a)
        {
            if (a.DiffRows != null || a.Diff == null || p.G == null) return a.DiffRows;
            float charW = p.Measure("0000000000", Ink.Mono(12f)) / 10f;
            a.DiffRows = WrapDiff(a.Diff, (int)((ApproveDiffW - 56 - 16) / Math.Max(4, charW)));
            return a.DiffRows;
        }

        // Wrapped line count, measured once
        int ApproveLines(Approval a)
        {
            if (a.Lines > 0 || p.G == null) return Math.Max(1, a.Lines);
            var rows = DiffRows(a);
            if (rows != null) { a.Lines = Math.Max(1, rows.Count); return a.Lines; }
            int chars, lines;
            p.G.MeasureString(ApproveText(a), Ink.Mono(12f), new SizeF(ApproveW - 56, 100000), approveMeasure, out chars, out lines);
            a.Lines = Math.Max(1, lines);
            return a.Lines;
        }

        float ApproveLineH() { return p.G == null ? 15.5f : Ink.Mono(12f).GetHeight(p.G); }

        // New card: a stray click can't allow
        const double ArmSeconds = 0.8;

        bool ApproveArming(DateTime now)
        {
            return approvals.Count > 0 && approvals[0].ShownUtc != default(DateTime) && (now - approvals[0].ShownUtc).TotalSeconds < ArmSeconds + 0.18;
        }

        bool ScrollApproval(int delta)
        {
            if (approvals.Count == 0 || approvals[0].Kind == "question") return false;
            var a = approvals[0];
            int total = ApproveLines(a), shown = Math.Min(total, ApproveMaxLines);
            if (total <= shown || total > ScrollMax(a)) return false;
            int step = delta / 40;
            if (step == 0) step = Math.Sign(delta);
            a.Scroll = Math.Max(0, Math.Min(total - shown, a.Scroll - step));
            // Reaching the end counts as having read it
            if (a.Scroll >= total - shown) a.ReadAll = true;
            Kick();
            return true;
        }

        float ApproveHeight()
        {
            if (approvals.Count == 0) return 172;
            if (approvals[0].Kind == "question") return AskHeight(approvals[0]);
            int total = ApproveLines(approvals[0]), shown = Math.Min(total, ApproveMaxLines);
            return 64 + shown * ApproveLineH() + 20 + (total > shown || approvals[0].Truncated ? 22 : 0) + 10 + 32 + 16;
        }

        void DrawApprove(float w, float h)
        {
            if (approvals.Count == 0) return;
            var a = approvals[0];
            if (a.Kind == "question") { DrawAsk(a, w, h); return; }
            bool plan = a.Kind == "plan";
            if (a.ShownUtc == default(DateTime)) a.ShownUtc = DateTime.UtcNow;
            bool armed = (DateTime.UtcNow - a.ShownUtc).TotalSeconds >= ArmSeconds;
            string who = a.Project + (a.Profile.Length > 0 ? " · " + a.Profile : "");
            if (approvals.Count > 1) who = "1/" + approvals.Count + " · " + who;
            p.Text(a.Agent + (plan ? Lang.T(" punya rencana") : Lang.T(" minta izin")), Ink.Semi(14.5f), p.T.Text, 28, 28, w - 204, StringAlignment.Near);
            p.TextRight(who, Ink.Small(11.5f), p.T.Sub, w - 28, 28);
            string label = AgentHub.ToolLabel(a.Tool);
            p.Text(label, Ink.Semi(12f), p.T.Text, 28, 51, 140, StringAlignment.Near);
            float lx = 28 + p.Measure(label, Ink.Semi(12f)) + 8;
            // Change size, as +added -removed
            if (a.Diff != null)
            {
                string plus = "+" + DiffBuilder.Count(a.Diff, 1), minus = "−" + DiffBuilder.Count(a.Diff, 2);
                p.Text(plus, Ink.Semi(12f), p.T.Positive, lx, 51, 60, StringAlignment.Near);
                lx += p.Measure(plus, Ink.Semi(12f)) + 6;
                p.Text(minus, Ink.Semi(12f), p.T.Negative, lx, 51, 60, StringAlignment.Near);
                lx += p.Measure(minus, Ink.Semi(12f)) + 10;
            }
            // Risk leads: it decides the answer
            if (a.Risk != null)
            {
                string risk = Lang.T("berisiko: ") + a.Risk;
                p.Text(risk, Ink.Semi(12f), p.T.Negative, lx, 51, w - lx - 20, StringAlignment.Near);
                lx += Math.Min(w - lx - 20, p.Measure(risk, Ink.Semi(12f)) + 10);
            }
            // Flags first: they change what runs
            if (a.Flags.Count > 0)
            {
                string flags = string.Join(" · ", a.Flags.ToArray());
                p.Text(flags, Ink.Semi(12f), p.T.Text, lx, 51, w - lx - 20, StringAlignment.Near);
                lx += Math.Min(w - lx - 20, p.Measure(flags, Ink.Semi(12f)) + 8);
            }
            p.Text(a.Note, Ink.Text(12f), p.T.Sub, lx, 51, w - lx - 20, StringAlignment.Near);

            // Whole command readable before allowing; long ones scroll
            int total = ApproveLines(a), shown = Math.Min(total, ApproveMaxLines);
            bool clipped = total > shown, scrollable = clipped && total <= ScrollMax(a);
            float lineH = ApproveLineH();
            var box = new RectangleF(16, 64, w - 32, shown * lineH + 20);
            p.FillRound(box, 12, p.T.Fill);
            var inner = new RectangleF(box.X + 12, box.Y + 10, box.Width - 24, shown * lineH + 1);
            var st = g.Save();
            g.IntersectClip(inner);
            float top = scrollable ? a.Scroll * lineH : 0;
            var rows = DiffRows(a);
            if (rows != null) DrawDiff(rows, inner, scrollable ? a.Scroll : 0, shown, lineH);
            else p.TextBox(ApproveText(a), Ink.Mono(12f), p.T.Text, new RectangleF(inner.X, inner.Y - top, inner.Width, (scrollable ? total : shown) * lineH + 1));
            g.Restore(st);
            if (scrollable)
            {
                // Scroll thumb
                float track = box.Height - 16, thumb = Math.Max(14, track * shown / total);
                float ty = box.Y + 8 + (track - thumb) * a.Scroll / Math.Max(1, total - shown);
                p.FillRound(new RectangleF(box.Right - 6, ty, 3, thumb), 1.5f, p.T.Sub);
            }
            float y = box.Bottom + 10;
            if (a.Truncated)
            {
                p.Text(Lang.T("Terlalu panjang untuk island. Baca utuh di terminal."), Ink.Small(11.5f), p.T.Text, 28, y + 4, w - 48, StringAlignment.Near);
                y += 22;
            }
            else if (clipped && !a.ReadAll)
            {
                string more = scrollable ? Lang.F("Gulir untuk membaca {0} baris lagi.", total - shown - a.Scroll)
                                         : Lang.T("Masih ada ") + (total - shown) + Lang.T(" baris lagi. Baca utuh di terminal.");
                p.Text(more, Ink.Small(11.5f), p.T.Text, 28, y + 4, w - 48, StringAlignment.Near);
                y += 22;
            }
            else if (clipped) y += 22;

            // Plan: approve, or keep planning with feedback
            string allowText = plan ? Lang.T("Setujui rencana") : Lang.T("Izinkan"), denyText = plan ? Lang.T("Lanjut rencanakan") : Lang.T("Tolak");
            // "Similar" needs room: the other buttons get narrower
            bool offer = !plan && a.Similar != null;
            float allowW = plan ? Math.Max(112, p.Measure(allowText, Ink.Semi(13f)) + 28) : offer ? 100 : 112, denyW = plan ? Math.Max(92, p.Measure(denyText, Ink.Semi(13f)) + 28) : offer ? 80 : 92;
            float alwaysW = offer ? 72 : 84, similarW = offer ? Math.Max(76, p.Measure(Lang.T("Sejenis"), Ink.Semi(13f)) + 24) : 0;
            var allow = new RectangleF(w - 16 - allowW, y, allowW, 32);
            var deny = new RectangleF(allow.X - 8 - denyW, y, denyW, 32);
            var always = plan ? new RectangleF(deny.X - 8, y, 0, 32) : new RectangleF(deny.X - 8 - alwaysW, y, alwaysW, 32);
            var similar = offer ? new RectangleF(always.X - 8 - similarW, y, similarW, 32) : new RectangleF(always.X, y, 0, 32);
            // Unseen text is never allowed here
            bool locked = (clipped && !a.ReadAll) || !armed || a.Truncated;
            float sa = Squish("allow", allow, 0.95f);
            if (locked)
            {
                p.StrokeRound(allow, 10, p.T.Faint, 1.2f);
                // Arming wait fills left to right
                float arm = clipped && !a.ReadAll || a.Truncated ? 0 : Ease.Clamp01((float)(DateTime.UtcNow - a.ShownUtc).TotalSeconds / (float)ArmSeconds);
                if (arm > 0 && !Anim.Reduced) p.FillRound(allow, 10, p.Split(allow.X, allow.Width, allow.X + allow.Width * Ease.InOutCubic(arm), Ink.A(p.T.Text, 0.16f), Color.Transparent));
            }
            else
            {
                float lit = Ease.Clamp01(((float)(DateTime.UtcNow - a.ShownUtc).TotalSeconds - (float)ArmSeconds) / 0.15f);
                p.FillRound(allow, 10, Pressed("allow") ? Ink.A(p.T.Text, 0.68f) : Ink.A(p.T.Text, (1 - 0.18f * HoverK("allow")) * (Anim.Reduced ? 1 : 0.16f + 0.84f * lit)));
            }
            p.TextCenter(allowText, Ink.Semi(13f), locked ? p.T.Faint : p.T.Bg, allow.X + allow.Width / 2, allow.Y + 16);
            Unsquish(allow, sa);
            float sd = Squish("deny", deny, 0.95f);
            if (HoverK("deny") > 0 || Pressed("deny")) p.FillRound(deny, 10, SoftFill("deny"));
            p.StrokeRound(deny, 10, p.T.Sub, 1.2f);
            p.TextCenter(denyText, Ink.Semi(13f), p.T.Text, deny.X + deny.Width / 2, deny.Y + 16);
            Unsquish(deny, sd);
            bool once = locked || a.Risk != null || plan;
            if (!plan)
            {
                float sw2 = once ? 1 : Squish("always", always, 0.95f);
                if (!once && (HoverK("always") > 0 || Pressed("always"))) p.FillRound(always, 10, SoftFill("always"));
                p.StrokeRound(always, 10, once ? p.T.Faint : p.T.Sub, 1.2f);
                p.TextCenter(Lang.T("Selalu"), Ink.Semi(13f), once ? p.T.Faint : p.T.Text, always.X + always.Width / 2, always.Y + 16);
                Unsquish(always, sw2);
            }
            // Same tool and pattern for 10 minutes, this session only
            if (offer)
            {
                float sw3 = once ? 1 : Squish("similar", similar, 0.95f);
                if (!once && (HoverK("similar") > 0 || Pressed("similar"))) p.FillRound(similar, 10, SoftFill("similar"));
                p.StrokeRound(similar, 10, once ? p.T.Faint : p.T.Sub, 1.2f);
                p.TextCenter(Lang.T("Sejenis"), Ink.Semi(13f), once ? p.T.Faint : p.T.Text, similar.X + similar.Width / 2, similar.Y + 16);
                Unsquish(similar, sw3);
            }
            var term = new RectangleF(16, y, (offer ? similar.X : always.X) - 8 - 16, 32);
            if (HoverK("term") > 0 || Pressed("term")) p.FillRound(term, 10, SoftFill("term"));
            p.Icon(Ink.IcoTerminal, 12f, p.T.Sub, term.X + 17.2f, term.Y + 16);
            // Narrow: icon only
            if (term.Width - 33 >= p.Measure(Lang.T("Terminal"), Ink.Small(12f)))
                p.Text(Lang.T("Terminal"), Ink.Small(12f), (clipped && !scrollable) || a.Truncated ? p.T.Text : SoftInk("term"), term.X + 31.2f, term.Y + 16, term.Width - 33, StringAlignment.Near);
            if (!locked) AddHit(allow, "allow", delegate { Decide(a, "allow"); });
            if (!once) AddHit(always, "always", delegate { AllowAlways(a); });
            if (!once && offer) AddHit(similar, "similar", delegate { AllowSimilar(a); });
            if (plan) AddHit(deny, "deny", delegate { AskPlanFeedback(a); });
            else AddHit(deny, "deny", delegate { Decide(a, "deny"); });
            AddHit(new RectangleF(14, y, term.Right - 14, 32), "term", delegate
            {
                // Back to the terminal, and show it
                AgentSession ts;
                sessions.TryGetValue(a.SessionId, out ts);
                Decide(a, null);
                FocusTerminal(ts);
            });
        }

        void DrawDone(float w, float h, DateTime now)
        {
            var s = toast != null ? toast.Data as AgentSession : null;
            if (s == null) return;
            float cy = h / 2;
            float k = (float)((now - toast.ShownUtc).TotalSeconds / 0.6);
            float pop = Ease.Pop(Ease.Clamp01(k * 1.6f));
            const float cx = CardEnd + 15, tx = CardEnd + 41;
            p.Circle(cx, cy, 15 * pop, p.T.Text);
            if (s.Failed) p.Cross(cx, cy, 13, p.T.Bg);
            else p.Check(cx, cy, 14, p.T.Bg, Ease.OutCubic(k - 0.15f));
            string title = (s.Failed ? Lang.T("Berhenti, ada galat · ") : Lang.T("Selesai · ")) + s.Project;
            string tail = AgentKind(s) + (s.TurnStartedUtc > DateTime.MinValue ? " · " + Duration(s.LastUtc - s.TurnStartedUtc) : "");
            float tw = p.Measure(tail, Ink.Small(11.5f));
            p.Text(title, Ink.Semi(13.5f), p.T.Text, tx, cy - 10, w - tx - CardEnd - tw - 10, StringAlignment.Near);
            TextEnd(tail, Ink.Small(11.5f), p.T.Sub, w - CardEnd, cy - 10, 2000);
            string recap = TurnRecap(s);
            string body = s.LastMessage.Length > 0 ? s.LastMessage : Lang.T("Menunggu balasanmu");
            p.Text(recap.Length > 0 ? recap + " · " + body : body, Ink.Text(12f), p.T.Sub, tx, cy + 10, w - tx - CardEnd, StringAlignment.Near);
            AddHit(new RectangleF(0, 0, w, h), "done", delegate { ShowAgent(s); });
        }

        // Files, commands, failures this turn
        static string TurnRecap(AgentSession s)
        {
            var parts = new System.Collections.Generic.List<string>();
            if (s.TurnFiles.Count > 0) parts.Add(Lang.F("{0} berkas berubah", s.TurnFiles.Count));
            if (s.TurnCommands > 0) parts.Add(Lang.F("{0} perintah", s.TurnCommands));
            if (s.TurnFailed > 0) parts.Add(Lang.F("{0} gagal", s.TurnFailed));
            return string.Join(" · ", parts.ToArray());
        }

        static string Duration(TimeSpan t)
        {
            if (t.TotalSeconds < 60) return Math.Max(1, (int)t.TotalSeconds) + Lang.T(" dtk");
            if (t.TotalMinutes < 60) return (int)t.TotalMinutes + Lang.T(" mnt");
            return (int)t.TotalHours + Lang.T(" jam ") + t.Minutes + Lang.T(" mnt");
        }

        // Messages

        // App's own colour, or empty when off or unknown
        Color Brand(NotifItem item)
        {
            if (!AppTint.On || item == null) return Color.Empty;
            if (!item.BrandSet) { item.Brand = AppTint.For(item.AppId, item.AppName, item.Logo); item.BrandSet = true; }
            return item.Brand;
        }

        // Brand that reads on this surface, for rings and text
        Color BrandInk(NotifItem item)
        {
            var c = Brand(item);
            if (c.IsEmpty) return c;
            int key = Ink.Epoch * 31 + p.T.Bg.ToArgb();
            if (item.InkKey != key || item.BrandInk.IsEmpty) { item.BrandInk = AppTint.Readable(c, p.T.Bg, 3); item.InkKey = key; }
            return item.BrandInk;
        }

        void DrawAppBadge(NotifItem item, RectangleF r)
        {
            float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, rad = r.Width / 2;
            var brand = Brand(item);
            if (brand.IsEmpty) p.Circle(cx, cy, rad, p.T.Fill);
            else
            {
                // Soft wash of the app's colour; full adds its ring
                bool full = AppTint.Mode != "lembut";
                p.Circle(cx, cy, rad, Ink.A(brand, full ? 0.3f : 0.18f));
                if (full) g.DrawEllipse(p.P(BrandInk(item), 1.5f), cx - rad + 0.75f, cy - rad + 0.75f, rad * 2 - 1.5f, rad * 2 - 1.5f);
            }
            if (item.Logo != null)
            {
                var inner = RectangleF.Inflate(r, -r.Width * 0.18f, -r.Height * 0.18f);
                p.Image(AppTint.On ? item.Logo : NotifSource.Drained(item.Logo), inner, inner.Width * 0.24f);
                return;
            }
            string n = item.AppName.Length > 0 ? item.AppName : "?";
            p.TextCenter(n.Substring(0, 1).ToUpperInvariant(), Ink.Semi(r.Height * 0.42f), brand.IsEmpty ? p.T.Text : BrandInk(item), cx, cy);
        }

        string NotifBody(NotifItem item)
        {
            if (!settings.GetBool("notif.content", true) || Sharing) return Lang.T("Pesan baru");
            return item.Body.Length > 0 ? item.Body : item.AppName;
        }

        const float CallPulse = 1.8f;

        bool CallPulsing()
        {
            var item = toast != null && toast.View == View.Notif ? toast.Data as NotifItem : null;
            return item != null && !Anim.Reduced && (DateTime.UtcNow - toast.ShownUtc).TotalSeconds < CallPulse && IsCall(item);
        }

        void DrawNotif(float w, float h)
        {
            var item = toast != null ? toast.Data as NotifItem : null;
            if (item == null) return;
            float cy = h / 2;
            bool call = IsCall(item), vip = !call && IsVip(item);
            // Ringing: three rings leave the badge, then rest
            if (call && !Anim.Reduced)
            {
                float t = (float)(DateTime.UtcNow - toast.ShownUtc).TotalSeconds;
                if (t < CallPulse)
                {
                    float ph = t % 0.6f / 0.6f;
                    var ring = BrandInk(item);
                    g.DrawEllipse(p.P(Ink.A(ring.IsEmpty ? p.T.Text : ring, 0.55f * (1 - ph)), 2f), CardEnd - 10 * ph, cy - 20 - 10 * ph, 40 + 20 * ph, 40 + 20 * ph);
                }
            }
            DrawAppBadge(item, new RectangleF(CardEnd, cy - 20, 40, 40));
            string meta = call ? Lang.T("Panggilan") + " · " + item.AppName : notifBurst > 1 ? notifBurst + Lang.T(" pesan · ") + item.AppName : item.AppName;
            if (vip) meta = Lang.T("Prioritas") + " · " + meta;
            float mw = Math.Min(130, p.Measure(meta, Ink.Small(11f)));
            var ink = BrandInk(item);
            const float tx = CardEnd + 52;
            TextEnd(meta, Ink.Small(11f), ink.IsEmpty || AppTint.Mode == "lembut" ? p.T.Sub : AppTint.Readable(ink, p.T.Bg, 4.5), w - CardEnd, cy - 10, 2000);
            p.Text(NotifTitle(item), Ink.Semi(13.5f), p.T.Text, tx, cy - 10, w - tx - CardEnd - 10 - mw, StringAlignment.Near);
            p.Text(NotifBody(item), Ink.Text(12.5f), p.T.Sub, tx, cy + 10, w - tx - CardEnd, StringAlignment.Near);
            AddHit(new RectangleF(0, 0, w, h), "notifOpen", delegate { OpenSender(item); });
        }

        // System

        void DrawVolume(float w, float h, DateTime now)
        {
            LevelHud(w, h, VolumeGlyph(), VolShown(), volRoller, now);
        }

        string PowerTitle()
        {
            string kind = toast != null ? toast.Data as string : "";
            return kind == "plug" ? Lang.T("Mengisi daya") : kind == "unplug" ? Lang.T("Charger dicabut") : kind == "full" ? Lang.T("Baterai penuh") : kind == "enough" ? Lang.T("Cabut charger") : Lang.T("Baterai lemah");
        }

        // Battery, title, percent, even margins
        float PowerWidth()
        {
            if (p.G == null) return 300;
            var semi = Ink.Semi(13.5f);
            return Clamp(44 + p.Measure(PowerTitle(), semi) + 14 + p.Measure("100%", semi) + 56, 240, 380);
        }

        float NetworkWidth()
        {
            if (toast == null || p.G == null) return 300;
            float t = 28 + p.Measure(toast.Title, Ink.Semi(13.5f)) + (toast.Detail.Length > 0 ? 14 + Math.Min(180, p.Measure(toast.Detail, Ink.Text(12.5f))) : 0);
            return Clamp(t + 56, 220, 420);
        }

        void DrawPower(float w, float h)
        {
            float cy = h / 2;
            string title = PowerTitle();
            var semi = Ink.Semi(13.5f);
            string pct = battery + "%";
            float x = CenterStart(w, 44, title, semi, pct, semi, 60);
            p.Battery(x + 0.7f, cy, batteryFill.Value, p.T.Text, onAc);
            p.Text(title, semi, p.T.Text, x + 44, cy, w - x - 60, StringAlignment.Near);
            p.Text(pct, semi, p.T.Sub, x + 44 + p.Measure(title, semi) + 14, cy, 60, StringAlignment.Near);
        }

        void DrawNetwork(float w, float h)
        {
            if (toast == null) return;
            float cy = h / 2;
            var semi = Ink.Semi(13.5f);
            char ico = toast.Flag ? Ink.IcoWifi : Ink.IcoGlobe;
            float half = Ink.IconHalf(ico, 16f), lead = half * 2 + 12;
            float x = CenterStart(w, lead, toast.Title, semi, toast.Detail, Ink.Text(12.5f), 180);
            p.Icon(ico, 16f, toast.Flag ? p.T.Text : p.T.Sub, x + half, cy);
            p.Text(toast.Title, semi, p.T.Text, x + lead, cy, w - x * 2 - lead + 2, StringAlignment.Near);
            float dx = x + lead + p.Measure(toast.Title, semi) + 14;
            p.Text(toast.Detail, Ink.Text(12.5f), p.T.Sub, dx, cy, CutTo(toast.Detail, Ink.Text(12.5f), 180, w - dx - PillEnd), StringAlignment.Near);
        }

        // Lead, title, detail centred by ink
        float CenterStart(float w, float lead, string title, Font tf, string detail, Font df, float detailMax)
        {
            float bear = lead > 0 ? 0 : Ink.BearLeft(title, tf), at = lead + p.Measure(title, tf) + 14;
            float need = string.IsNullOrEmpty(detail) ? lead + InkEnd(title, tf) : at + InkEnd(detail, df, Math.Min(detailMax, w - PillEnd * 2 - at));
            return Math.Max(PillEnd, (w - need + bear) / 2) - bear;
        }

        // Text room, slack when it fits
        float CutTo(string s, Font f, float max, float room) { return Math.Min(room, p.Measure(s, f) > max ? max : max + 8); }

        float PrivacyWidth()
        {
            if (toast == null || p.G == null) return 280;
            return Clamp(p.Measure(toast.Title, Ink.Semi(13f)) + p.Measure(toast.Flag ? Lang.T(" memakai kamera") : Lang.T(" memakai mikrofon"), Ink.Text(12.5f)) + 70, 220, 420);
        }

        void DrawPrivacy(float w, float h)
        {
            if (toast == null) return;
            float cy = h / 2;
            var semi = Ink.Semi(13f);
            var small = Ink.Text(12.5f);
            string tail = toast.Flag ? Lang.T(" memakai kamera") : Lang.T(" memakai mikrofon");
            char ico = toast.Flag ? Ink.IcoCam : Ink.IcoMic;
            float tw = Math.Min(200, p.Measure(toast.Title, semi)), half = Ink.IconHalf(ico, 14f), lead = half * 2 + 9;
            float left = Math.Max(PillEnd, (w - lead - tw - InkEnd(tail, small)) / 2);
            p.Icon(ico, 14f, p.T.Text, left + half, cy);
            p.Text(toast.Title, semi, p.T.Text, left + lead, cy, 200, StringAlignment.Near);
            float x = left + lead + tw;
            p.Text(tail, small, p.T.Sub, x, cy, w - x - 8, StringAlignment.Near);
        }

        float InfoWidth()
        {
            if (toast == null || p.G == null) return 220;
            float t = p.Measure(toast.Title, Ink.Semi(13.5f)) + (toast.Detail.Length > 0 ? 14 + Math.Min(216, p.Measure(toast.Detail, Ink.Text(12.5f))) : 0);
            return Clamp(t + InfoLead(InfoHalf()) + 48, 160, 460);
        }

        bool InfoBadge { get { return toast.Emblem && emblem != null; } }

        // Half the lead's ink, else zero
        float InfoHalf()
        {
            if (InfoBadge) return 11.6f;
            if (toast.Glyph == IcoGauge) return 8;
            return toast.Glyph == '\0' ? 0 : toast.Kind > 0 ? 11.5f : Ink.IconHalf(toast.Glyph, 14f);
        }

        // Lead plus its gap; discs sit closer
        static float InfoLead(float half) { return half <= 0 ? 0 : half * 2 + (half > 11 ? 8 : 11); }

        void DrawInfo(float w, float h)
        {
            if (toast == null) return;
            float cy = h / 2;
            var semi = Ink.Semi(13.5f);
            bool badge = InfoBadge, gauge = !badge && toast.Glyph == IcoGauge, glyph = !badge && !gauge && toast.Glyph != '\0';
            float half = InfoHalf(), lead = InfoLead(half);
            float x = CenterStart(w, lead, toast.Title, semi, toast.Detail, Ink.Text(12.5f), 216), ix = x + half;
            if (badge) DrawEmblem(ix, cy, 11f);
            else if (gauge) Ring(ix, cy, 7f, quotaToastLevel, p.T.Accent, 2f);
            else if (glyph && toast.Kind > 0)
            {
                // Meaning in colour: a tinted disc behind the glyph
                var c = toast.Kind == 1 ? p.T.Positive : toast.Kind == 2 ? p.T.Warning : p.T.Negative;
                p.Circle(ix, cy, 11.5f, Ink.A(c, 0.2f));
                p.Icon(toast.Glyph, 12.5f, c, ix, cy);
            }
            else if (glyph) p.Icon(toast.Glyph, 14f, p.T.Text, ix, cy);
            x += lead;
            p.Text(toast.Title, semi, p.T.Text, x, cy, w - x - PillEnd + 2, StringAlignment.Near);
            if (toast.Detail.Length > 0)
            {
                float dx = x + p.Measure(toast.Title, semi) + 14;
                p.Text(toast.Detail, Ink.Text(12.5f), p.T.Sub, dx, cy, CutTo(toast.Detail, Ink.Text(12.5f), 216, w - dx - PillEnd), StringAlignment.Near);
            }
            var act = toast.Data as Action;
            if (act != null) AddHit(new RectangleF(0, 0, w, h), "infoAct", delegate { act(); DismissToast(); });
        }

        // Kulia

        float TaskWidth()
        {
            var t = SoonTask();
            if (t == null || p.G == null) return 240;
            return Clamp(RingText + p.Measure(t.Title, Ink.Semi(12.5f)) + 62 + PillEnd, 220, 420);
        }

        void DrawCountdownRing(float cx, float cy, float r, KuliaTask t)
        {
            float f = (float)Ease.Clamp01((float)((t.DeadlineUtc - DateTime.UtcNow).TotalHours / 6));
            var rect = new RectangleF(cx - r, cy - r, r * 2, r * 2);
            g.DrawEllipse(p.P(p.T.Line, 2f), rect);
            if (f > 0.003f) g.DrawArc(p.P(p.T.Text, 2.2f), rect, -90, -360 * f);
        }

        void DrawTask(float w, float h, DateTime now)
        {
            var t = SoonTask();
            if (t == null) return;
            float cy = h / 2;
            DrawCountdownRing(RingX, cy, 7.5f, t);
            taskRoller.Set(Fmt.Left(t.DeadlineUtc - DateTime.UtcNow));
            var f = Ink.Semi(12f);
            float rw = taskRoller.Width(p, f);
            p.Text(t.Title, Ink.Semi(12.5f), p.T.Text, RingText, cy, w - RingText - rw - PillEnd - 12, StringAlignment.Near);
            taskRoller.Draw(p, f, p.T.Sub, w - PillEnd + Ink.BearRight(taskRoller.Value, f), cy, StringAlignment.Far, now);
            AddHit(new RectangleF(0, 0, w, h), "taskSoon", delegate { ShowTasks(); });
        }

        static string DeadlineHead(KuliaTask t)
        {
            return Math.Max(1, (int)Math.Ceiling((t.DeadlineUtc - DateTime.UtcNow).TotalMinutes)) + Lang.T(" menit lagi · ") + (t.Kind == "ujian" ? Lang.T("ujian") : Lang.T("tenggat"));
        }

        static string DeadlineBody(KuliaTask t) { return t.Title + (t.Course.Length > 0 ? " · " + t.Course : ""); }

        // Disc, both lines, even ends
        float DeadlineNeed(KuliaTask t)
        {
            float room = 414 - CardEnd * 2 - 44;
            return CardEnd * 2 + 44 + Math.Max(InkEnd(DeadlineHead(t), Ink.Semi(13.5f), room), InkEnd(DeadlineBody(t), Ink.Text(12.5f), room));
        }

        float DeadlineWidth()
        {
            var t = toast != null ? toast.Data as KuliaTask : null;
            return t == null || p.G == null ? 414 : Clamp(DeadlineNeed(t), 300, 414);
        }

        void DrawDeadline(float w, float h)
        {
            var t = toast != null ? toast.Data as KuliaTask : null;
            if (t == null) return;
            float cy = h / 2, x = CardEnd + Spare(w, DeadlineNeed(t)), room = w - x - 44 - CardEnd;
            p.Circle(x + 16, cy, 16, p.T.Text);
            p.Icon(Ink.IcoCalendar, 14f, p.T.Bg, x + 16, cy);
            p.Text(DeadlineHead(t), Ink.Semi(13.5f), p.T.Text, x + 44, cy - 10, room, StringAlignment.Near);
            p.Text(DeadlineBody(t), Ink.Text(12.5f), p.T.Sub, x + 44, cy + 11, room, StringAlignment.Near);
            AddHit(new RectangleF(0, 0, w, h), "deadline", delegate { OpenUrl(t.Url); DismissToast(); });
        }

        // Bubble

        void DrawBubbleContent(DateTime now, float cy, float bx, float br, float alpha)
        {
            if (alpha <= 0.01f) return;
            p.Alpha = alpha;
            View kind = BubbleKind();
            var busy = kind == View.Agent ? BusySession() : null;
            // Ring at 30 fps, timer each second
            float fps = busy != null && busy.State != AgentState.Waiting ? CalmFps : kind == View.Timer && !timerPaused ? TickFps : 0;
            LiveRect(new RectangleF(bx - br, cy - br, br * 2, br * 2), fps, t => PaintBubble(kind, cy, bx));
            p.Alpha = 1f;
        }

        void PaintBubble(View kind, float cy, float bx)
        {
            if (kind == View.Agent)
            {
                var s = BusySession();
                if (s != null && s.State == AgentState.Waiting) p.Icon(Ink.IcoTerminal, 12f, p.T.Text, bx, cy);
                else p.Orbit(bx, cy, 7f, calmPhase, p.T.Text);
            }
            else if (kind == View.Download) p.Icon(IcoDownload, 12f, p.T.Text, bx, cy);
            else if (kind == View.Activity) PaintActBubble(bx, cy);
            else if (kind == View.Locks) Keycap(bx, cy, 7f, CapsShown ? "A" : "1", true);
            else if (kind == View.Timer) DrawTimerRing(bx, cy, 7f);
            else if (kind == View.Task)
            {
                var t = SoonTask();
                if (t != null) DrawCountdownRing(bx, cy, 7f, t);
            }
        }
    }
}
