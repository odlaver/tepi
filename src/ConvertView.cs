using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;

namespace Tepi
{
    // Ubah: drop into the box, pick a format
    partial class Island
    {
        const char IcoConvert = '\uE8AB', IcoAlert = '\uE783';
        const float ConvertW = 420, ConvPad = 16, ConvChipH = 34, ConvGap = 8, ConvHead = 70, ConvMid = 36;
        const int ConvCols = 4;
        List<ShelfItem> convItems;
        List<ConvTarget> convTargets;
        ConvJob convJob;
        DateTime convSeenUtc, convDoneUtc;
        // Worked out once per box, not per frame
        string convKind = "", convMissing = "";
        long convBytes;
        volatile int convIndexSeen = -1;
        volatile bool convKnownSeen;
        RectangleF convTrack;
        Action<DateTime> convTrackPaint;
        Func<int> convTrackSig;

        bool ConvertSetting { get { return settings.GetBool("convert", true); } }
        bool ConvertOn { get { return convItems != null; } }
        bool ConvRunning { get { return convJob != null && !convJob.Finished; } }

        List<string> ConvPaths()
        {
            var l = new List<string>();
            if (convItems != null) foreach (var i in convItems) l.Add(i.Path);
            return l;
        }

        void OpenConvert(string[] files)
        {
            if (ConvRunning) { ShowWarn(IcoConvert, Lang.T("Masih mengubah berkas lain"), "", true); return; }
            var list = new List<ShelfItem>();
            foreach (var raw in files)
            {
                if (!ShelfSafe(raw)) continue;
                string full;
                try { full = Path.GetFullPath(raw); } catch (Exception) { continue; }
                if (list.Exists(i => string.Equals(i.Path, full, StringComparison.OrdinalIgnoreCase))) continue;
                list.Add(new ShelfItem { Path = full, Name = Path.GetFileName(full.TrimEnd('\\')), Id = ++shelfIds, AddedUtc = DateTime.UtcNow });
            }
            if (list.Count == 0) { ShowWarn(IcoConvert, Lang.T("Tidak ada yang bisa diubah"), "", true); return; }
            DropConvertItems();
            convItems = list;
            for (int i = 0; i < Math.Min(2, list.Count); i++) LoadThumb(list[i]);
            convTargets = Converter.Targets(ConvPaths());
            foreach (var t in convTargets) t.Ok = t.Ready;
            convKind = Converter.KindName(ConvPaths());
            convMissing = ConvMissing();
            convBytes = ConvBytes();
            convJob = null;
            convAsk = false;
            convLimit = 0;
            convCanFit = Converter.CanFit(ConvPaths());
            convSeenUtc = DateTime.UtcNow;
            expanded = false;
            Kick();
        }

        void DropConvertItems()
        {
            if (convItems == null) return;
            foreach (var i in convItems) if (i.Thumb != null) i.Thumb.Dispose();
            convItems = null;
        }

        void CloseConvert()
        {
            if (convItems == null) return;
            if (ConvRunning) CancelConvert();
            DropConvertItems();
            convJob = null;
            Kick();
        }

        void StartConvert(ConvTarget target)
        {
            if (ConvRunning || convItems == null) return;
            var job = new ConvJob { Files = ConvPaths(), Target = target, Limit = target.Id == "min" ? convLimit : 0 };
            convAsk = false;
            convIndexSeen = 0;
            convKnownSeen = job.Files.Count > 1;
            job.Changed += delegate { ConvChanged(job); };
            convJob = job;
            Converter.Start(job);
            Announce(ConvRunTitle(job));
            Kick();
        }

        void CancelConvert()
        {
            var job = convJob;
            if (job == null || job.Finished) return;
            job.Cancelled = true;
            Kick();
            var proc = job.Proc;
            if (proc != null) System.Threading.ThreadPool.QueueUserWorkItem(delegate { Converter.Kill(proc); });
        }

        // Whole frame only when the text or bar kind changes
        void ConvChanged(ConvJob job)
        {
            if (job.Finished) { Post(delegate { ConvFinished(job); }); return; }
            bool known = job.Part >= 0 || job.Files.Count > 1;
            if (job.Index == convIndexSeen && known == convKnownSeen) return;
            convIndexSeen = job.Index;
            convKnownSeen = known;
            Post(Kick);
        }

        void ConvFinished(ConvJob job)
        {
            if (!ReferenceEquals(job, convJob)) return;
            convDoneUtc = DateTime.UtcNow;
            if (job.Cancelled) { convJob = null; Kick(); return; }
            if (job.Outputs.Count > 0) RememberConvert(job);
            if (job.Outputs.Count > 0 && ShelfOn) AddToShelf(job.Outputs);
            string said = ConvTitle(job);
            if (job.Limit > 0 && job.Fits.Count == 1) said += ". " + string.Join(". ", FitLines(job.Fits[0]));
            Announce(said);
            Kick();
        }

        // Picking waits; a result goes after ~4 s, sooner once the pointer leaves
        void TickConvert()
        {
            if (convItems == null) return;
            var now = DateTime.UtcNow;
            if (pointerOver) { convSeenUtc = now; return; }
            if (ConvRunning) return;
            bool done = convJob != null && convJob.Finished;
            if (done) { if ((now - convDoneUtc).TotalSeconds > ConvLinger(convJob) && (now - convSeenUtc).TotalSeconds > 1.5) CloseConvert(); return; }
            if ((now - convSeenUtc).TotalSeconds > 90) CloseConvert();
        }

        // Size

        float ConvertHeight()
        {
            if (convJob == null && convAsk) return AskHeight();
            if (convJob != null && convJob.Finished && convJob.Limit > 0) return FitHeight(convJob);
            if (convJob == null) return ConvHead + ConvChipRows() * (ConvChipH + ConvGap) - ConvGap + (convMissing.Length > 0 ? 22 : 0) + ConvPad;
            if (!convJob.Finished) return ConvHead + 10 + ConvPad;
            return ConvTop(ConvLead(convJob)) + ConvChipH + ConvPad;
        }

        // Row under a header with this lead
        static float ConvTop(float lead) { return ConvPad + lead + 14; }

        // Thumb, check or alert size
        float ConvLead(ConvJob job)
        {
            if (job.Outputs.Count == 0) return ConvSmall(job) ? 32 : 36;
            return ConvMade(job) != null ? 40 : 32;
        }

        ShelfItem ConvMade(ConvJob job)
        {
            if (job.Outputs.Count == 0) return null;
            var d = convHistory.Find(x => string.Equals(x.Item.Path, job.Outputs[0], StringComparison.OrdinalIgnoreCase));
            return d == null ? null : d.Item;
        }

        int ConvChipRows() { return Math.Max(1, (convTargets.Count + ConvCols - 1) / ConvCols); }

        // Tools behind the dimmed chips
        string ConvMissing()
        {
            var names = new List<string>();
            foreach (var t in convTargets)
                foreach (var n in t.Needs)
                    if (Converter.Tool(n) == null && !names.Contains(Converter.ToolName(n))) names.Add(Converter.ToolName(n));
            return string.Join(", ", names);
        }

        // Compress that saved nothing: the original stays
        static bool ConvSmall(ConvJob job) { return job.Outputs.Count == 0 && job.Errors.Count == 0 && job.Small > 0; }

        string ConvTitle(ConvJob job)
        {
            if (job.Limit > 0) return FitTitle(job);
            int ok = job.Outputs.Count, bad = job.Errors.Count;
            if (ConvSmall(job)) return Lang.T("Sudah sekecil mungkin");
            if (ok == 0) return Lang.T("Gagal mengubah");
            if (bad > 0) return Lang.F("{0} dari {1} berhasil", ok, ok + bad);
            if (ok == 1) return Path.GetFileName(job.Outputs[0]);
            return Lang.F("{0} berkas jadi {1}", ok, job.Target.Label);
        }

        // Draw

        void DrawConvert(float w, float h, DateTime now)
        {
            if (convItems == null) return;
            var job = convJob;
            if (job == null && convAsk) DrawConvertAsk(w);
            else if (job == null) DrawConvertPick(w);
            else if (!job.Finished) DrawConvertRun(w, job, now);
            else if (job.Limit > 0) DrawConvertFit(w, job);
            else DrawConvertDone(w, job);
        }

        void ConvHeader(float w, string title, string detail, float lead = 40)
        {
            float x = ConvPad + lead + 14, mid = ConvPad + lead / 2, right = w - ConvPad - 34;
            p.Text(title, Ink.Semi(14f), p.T.Text, x, mid - 9.75f, right - x, StringAlignment.Near);
            p.Text(detail, Ink.Text(12.5f), p.T.Sub, x, mid + 10.25f, right - x, StringAlignment.Near);
        }

        // Stacked thumbs say "more than one"
        void ConvThumbs(RectangleF r)
        {
            if (convItems.Count > 1)
            {
                r.Y += 2;
                var back = new RectangleF(r.X + 5, r.Y - 4, r.Width - 4, r.Height - 4);
                float keep = p.Alpha;
                p.Alpha = keep * 0.55f;
                DrawShelfThumb(convItems[1], back, 10);
                p.Alpha = keep;
            }
            DrawShelfThumb(convItems[0], r, 10);
        }

        void ConvClose(float w, float lead = 40)
        {
            float cx = w - ConvPad - 3.9f, cy = ConvPad + lead / 2;
            AddHit(new RectangleF(cx - 14, cy - 14, 28, 28), "convClose", CloseConvert);
            if (Hover("convClose")) p.Circle(cx, cy, 14, Pressed("convClose") ? p.T.FillPressed : p.T.FillHover);
            p.Cross(cx, cy, 9, Hover("convClose") ? p.T.Text : p.T.Sub);
        }

        long ConvBytes()
        {
            long n = 0;
            foreach (var i in convItems)
                try { if (File.Exists(i.Path)) n += new FileInfo(i.Path).Length; }
                catch (Exception) { }
            return n;
        }

        void DrawConvertPick(float w)
        {
            ConvThumbs(new RectangleF(ConvPad, ConvMid - 20, 40, 40));
            string title = convItems.Count == 1 ? convItems[0].Name : Lang.F("{0} berkas", convItems.Count);
            ConvHeader(w, title, convBytes > 0 ? convKind + " · " + Fmt.Bytes(convBytes) : convKind);
            ConvClose(w);
            float chipW = (w - 2 * ConvPad - (ConvCols - 1) * ConvGap) / ConvCols;
            for (int i = 0; i < convTargets.Count; i++)
            {
                var t = convTargets[i];
                var r = new RectangleF(ConvPad + (i % ConvCols) * (chipW + ConvGap), ConvHead + (i / ConvCols) * (ConvChipH + ConvGap), chipW, ConvChipH);
                Pill(r, "conv_" + t.Id, t.Label, PillKind.Secondary, delegate { PickConvert(t); }, t.Ok);
            }
            string missing = convMissing;
            if (missing.Length > 0)
            {
                float y = ConvHead + ConvChipRows() * (ConvChipH + ConvGap) - ConvGap + 16;
                p.Text(Lang.F("Yang redup perlu {0} terpasang", missing), Ink.Text(12f), p.T.Sub, ConvPad, y, w - 2 * ConvPad, StringAlignment.Near);
            }
        }

        void DrawConvertRun(float w, ConvJob job, DateTime now)
        {
            ConvThumbs(new RectangleF(ConvPad, ConvMid - 20, 40, 40));
            int i = Math.Min(job.Index, job.Files.Count - 1);
            string detail = job.Files.Count > 1 ? Lang.F("{0} dari {1}", i + 1, job.Files.Count) + " · " + Path.GetFileName(job.Files[i].TrimEnd('\\')) : Path.GetFileName(job.Files[0].TrimEnd('\\'));
            if (job.Cancelled) detail = Lang.T("Membatalkan…");
            float x = ConvPad + 54, bx = w - ConvPad - 64;
            p.Text(ConvRunTitle(job), Ink.Semi(14f), p.T.Text, x, ConvMid - 9.75f, bx - 8 - x, StringAlignment.Near);
            p.Text(detail, Ink.Text(12.5f), p.T.Sub, x, ConvMid + 10.25f, bx - 8 - x, StringAlignment.Near);
            Pill(new RectangleF(bx, ConvMid - 15, 64, 30), "convCancel", Lang.T("Batal"), PillKind.Secondary, CancelConvert, !job.Cancelled);
            convTrack = new RectangleF(ConvPad, ConvHead + 6, w - 2 * ConvPad, 4);
            if (convTrackPaint == null)
            {
                convTrackPaint = PaintConvTrack;
                convTrackSig = () => { var j = convJob; return j == null ? -1 : (int)(j.Overall * convTrack.Width * scale); };
            }
            // Only the bar redraws: on change, or sliding when length is unknown
            var area = RectangleF.Inflate(convTrack, 2, 3);
            if (job.Part >= 0 || job.Files.Count > 1) LiveRect(area, 8, convTrackSig, convTrackPaint);
            else LiveRect(area, 15, convTrackPaint);
        }

        void PaintConvTrack(DateTime now)
        {
            var job = convJob;
            var track = convTrack;
            p.FillRound(track, 2, p.T.Line);
            if (job == null) return;
            if (job.Part >= 0 || job.Files.Count > 1)
            {
                p.FillRound(new RectangleF(track.X, track.Y, Math.Max(4, track.Width * job.Overall), track.Height), 2, p.T.Accent);
                return;
            }
            float phase = (float)(now.Ticks / 1e7 % 1.15 / 1.15);
            float seg = track.Width * 0.28f, at = (track.Width + seg) * phase - seg;
            var st = g.Save();
            g.IntersectClip(track);
            p.FillRound(new RectangleF(track.X + at, track.Y, seg, track.Height), 2, p.T.Accent);
            g.Restore(st);
        }

        void DrawConvertDone(float w, ConvJob job)
        {
            bool ok = job.Outputs.Count > 0;
            float lead = ConvLead(job), mid = ConvPad + lead / 2;
            var made = ConvMade(job);
            if (made != null)
            {
                // Result thumb drags out like a Rak cell
                var r = new RectangleF(ConvPad, ConvMid - 20, 40, 40);
                AddHit(r, "convMade", delegate { OpenShelfItem(made); });
                if (Pressed("convMade")) ShelfMouseDown(made);
                DrawShelfThumb(made, r, 10);
                p.Circle(r.Right - 2, r.Bottom - 2, 8, p.T.Text);
                p.Check(r.Right - 2, r.Bottom - 2, 8, p.T.Bg, 1f);
            }
            else if (ok || ConvSmall(job))
            {
                p.Circle(mid, mid, 16, p.T.Text);
                p.Check(mid, mid, 14, p.T.Bg, 1f);
            }
            else
            {
                p.Circle(mid, mid, 18, p.T.Fill);
                p.Icon(IcoAlert, 15f, p.T.Negative, mid, mid);
            }
            string detail = job.Errors.Count > 0 ? ConvError(job)
                : ConvSmall(job) ? Lang.T("Berkas asli tetap dipakai")
                : job.BytesIn > 0 ? Lang.F("{0} jadi {1}", Fmt.Bytes(job.BytesIn), Fmt.Bytes(job.BytesOut))
                : ShelfOn ? Lang.T("Di samping berkas asli, juga di Rak") : Lang.T("Di samping berkas asli");
            ConvHeader(w, ConvTitle(job), detail, lead);
            ConvClose(w, lead);
            float y = ConvTop(lead), bw = 104;
            if (ok)
            {
                string first = job.Outputs[0];
                Pill(new RectangleF(ConvPad, y, bw, ConvChipH), "convOpen", Lang.T("Buka"), PillKind.Primary, delegate { OpenPath(first); });
                Pill(new RectangleF(ConvPad + bw + ConvGap, y, bw + 22, ConvChipH), "convReveal", Lang.T("Tampilkan di folder"), PillKind.Secondary, delegate { RevealPath(first); });
            }
            else if (!ConvSmall(job)) Pill(new RectangleF(ConvPad, y, bw, ConvChipH), "convRetry", Lang.T("Coba lagi"), PillKind.Primary, delegate { var t = job.Target; convJob = null; StartConvert(t); });
            PillText(w - ConvPad, y, ConvChipH, "convAgain", Lang.T("Format lain"), true, delegate { convJob = null; Kick(); });
        }

        // One file: its name is already the title
        string ConvError(ConvJob job)
        {
            string e = job.Errors[0];
            if (job.Files.Count != 1) return e;
            string prefix = Path.GetFileName(job.Files[0].TrimEnd('\\')) + ": ";
            return e.StartsWith(prefix) ? e.Substring(prefix.Length) : e;
        }

        void OpenPath(string path)
        {
            try { ShellApp.Open(path); }
            catch (Exception ex) { Log.Write("convert open: " + ex.Message); ShowFail(IcoAlert, Lang.T("Berkas tidak bisa dibuka"), Path.GetFileName(path), true); }
        }

        void RevealPath(string path)
        {
            try { Process.Start("explorer.exe", "/select,\"" + path + "\""); }
            catch (Exception ex) { Log.Write("convert reveal: " + ex.Message); }
        }

        string DescribeConvert()
        {
            if (convItems == null) return "";
            if (convJob == null && convAsk) return Lang.T("Batas unggah");
            if (convJob == null) return Lang.T("Ubah format") + ". " + Lang.F("{0} berkas", convItems.Count);
            if (!convJob.Finished) return ConvRunTitle(convJob);
            return ConvTitle(convJob);
        }
    }
}
