using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

namespace Tepi
{
    // Compress under an upload limit: card steps
    partial class Island
    {
        const float FitRowH = 40, FitLead = 32;
        const int FitRows = 5;
        bool convAsk, convCanFit;
        long convLimit;

        void PickConvert(ConvTarget target)
        {
            if (target.Id != "min" || !convCanFit) { StartConvert(target); return; }
            convAsk = true;
            convSeenUtc = DateTime.UtcNow;
            focusId = keyboardMode ? "convLim_" + LastLimit() : null;
            Kick();
        }

        // Escape steps back once
        bool ConvAskBack()
        {
            if (convItems == null || !convAsk) return false;
            convAsk = false;
            focusId = keyboardMode ? "conv_min" : null;
            Kick();
            return true;
        }

        long LastLimit()
        {
            long n;
            return long.TryParse(settings.Get("convert.limit", ""), out n) && Array.IndexOf(Converter.Limits, n) >= 0 ? n : 0;
        }

        void ChooseLimit(long limit)
        {
            var target = convTargets.Find(t => t.Id == "min");
            if (target == null) return;
            settings.Set("convert.limit", limit > 0 ? limit.ToString() : "");
            convLimit = limit;
            StartConvert(target);
        }

        float AskHeight() { return ConvHead + ConvChipH + 62; }

        void DrawConvertAsk(float w)
        {
            ConvThumbs(new RectangleF(ConvPad, ConvMid - 20, 40, 40));
            string title = convItems.Count == 1 ? convItems[0].Name : Lang.F("{0} berkas", convItems.Count);
            ConvHeader(w, title, convBytes > 0 ? Lang.T("Kompres") + " · " + Fmt.Bytes(convBytes) : Lang.T("Kompres"));
            ConvClose(w);
            long last = LastLimit();
            int n = Converter.Limits.Length + 1;
            float chipW = (w - 2 * ConvPad - (n - 1) * 6) / n;
            for (int i = 0; i < n; i++)
            {
                long limit = i == 0 ? 0 : Converter.Limits[i - 1];
                var r = new RectangleF(ConvPad + i * (chipW + 6), ConvHead, chipW, ConvChipH);
                Pill(r, "convLim_" + limit, limit == 0 ? Lang.T("Bebas") : Converter.LimitName(limit),
                    limit == last ? PillKind.Primary : PillKind.Secondary, delegate { ChooseLimit(limit); });
            }
            float y = ConvHead + ConvChipH + 16;
            p.Text(Lang.T("Hasil disimpan di bawah ukuran yang dipilih"), Ink.Text(12f), p.T.Sub, ConvPad, y, w - 2 * ConvPad, StringAlignment.Near);
            PillText(ConvPad, y + 10, 28, "convAskBack", Lang.T("Kembali"), false, delegate { ConvAskBack(); });
        }

        string ConvRunTitle(ConvJob job)
        {
            if (job.Limit > 0) return Lang.F("Mengompres sampai {0}", Converter.LimitName(job.Limit));
            return Lang.F("Mengubah ke {0}", job.Target.Label);
        }

        // A list or bad news stays longer
        double ConvLinger(ConvJob job)
        {
            if (job.Limit <= 0) return 4;
            bool bad = job.Fits.Exists(f => f.Kind == FitKind.TooBig || f.Kind == FitKind.Failed);
            if (keyboardMode) return 600;
            return bad ? 30 : job.Files.Count > 1 ? 15 : 8;
        }

        static int FitCount(ConvJob job)
        {
            int n = 0;
            foreach (var f in job.Fits) if (f.Kind == FitKind.Fits || f.Kind == FitKind.Already) n++;
            return n;
        }

        string FitTitle(ConvJob job)
        {
            string limit = Converter.LimitName(job.Limit);
            if (job.Files.Count > 1) return Lang.F("{0} dari {1} muat di {2}", FitCount(job), job.Files.Count, limit);
            if (job.Fits.Count == 0) return Lang.T("Gagal mengubah");
            var f = job.Fits[0];
            if (f.Kind == FitKind.Fits) return Path.GetFileName(f.Made);
            if (f.Kind == FitKind.Already) return Lang.F("Sudah di bawah {0}", limit);
            if (f.Kind == FitKind.TooBig) return Lang.F("Tidak muat di {0}", limit);
            return Lang.T("Gagal mengubah");
        }

        // Same megabytes as the card header
        static string SizeBefore(long n) { return n < 1000000 ? Converter.LimitSize(n) : Fmt.Bytes(n); }

        // Up to two lines under the title
        static string[] FitLines(FitItem f)
        {
            switch (f.Kind)
            {
                case FitKind.Fits:
                    string sizes = Lang.F("{0} jadi {1}", SizeBefore(f.Before), Converter.LimitSize(f.Size));
                    return f.Whitened ? new[] { sizes, Lang.T("Disimpan sebagai JPG, latar transparan jadi putih") } : new[] { sizes };
                case FitKind.Already:
                    return new[] { Lang.F("Berkas asli {0}, tidak dibuat salinan", Converter.LimitSize(f.Size)) };
                case FitKind.TooBig:
                    string small = Lang.F("Paling kecil {0}, tidak disimpan", Converter.LimitSize(f.Size));
                    bool pdf = Converter.KindOf(f.Path) == ConvKind.Pdf;
                    string next = !pdf ? Lang.T("Pilih batas lebih besar atau potong tepi gambarnya")
                        : f.Fixed ? Lang.T("Isinya tidak bisa diperkecil. Pilih batas lebih besar")
                        : Lang.T("Pilih batas lebih besar atau bagi PDF-nya");
                    return new[] { small, next };
                default:
                    return f.Error.Split(new[] { ". " }, 2, StringSplitOptions.None);
            }
        }

        // One row in a list of files
        static string FitRow(FitItem f)
        {
            switch (f.Kind)
            {
                case FitKind.Fits:
                    string sizes = Lang.F("{0} jadi {1}", SizeBefore(f.Before), Converter.LimitSize(f.Size));
                    return f.Whitened ? sizes + " · " + Lang.T("latar jadi putih") : sizes;
                case FitKind.Already: return Lang.F("Sudah di bawah batas, {0}", Converter.LimitSize(f.Size));
                case FitKind.TooBig: return Lang.F("Tidak muat, paling kecil {0}", Converter.LimitSize(f.Size));
                default: return f.Error;
            }
        }

        static bool FitBad(FitItem f) { return f.Kind == FitKind.TooBig || f.Kind == FitKind.Failed; }

        bool FitHint(ConvJob job) { return job.Fits.Exists(f => f.Kind == FitKind.TooBig); }

        float FitHeight(ConvJob job)
        {
            if (job.Files.Count == 1)
                return ConvTop(FitLead) + (job.Fits.Count > 0 && FitLines(job.Fits[0]).Length > 1 ? 22 : 0) + ConvChipH + ConvPad;
            float h = ConvTop(FitLead) + Math.Min(FitRows, job.Fits.Count) * FitRowH;
            if (job.Fits.Count > FitRows) h += 22;
            if (FitHint(job)) h += 22;
            return h + 6 + ConvChipH + ConvPad;
        }

        void FitMark(float cx, float cy, float r, bool bad)
        {
            if (bad)
            {
                p.Circle(cx, cy, r, p.T.Fill);
                p.Icon(IcoAlert, r * 1.15f, p.T.Negative, cx, cy);
                return;
            }
            p.Circle(cx, cy, r, p.T.Text);
            p.Check(cx, cy, r * 0.9f, p.T.Bg, 1f);
        }

        void DrawConvertFit(float w, ConvJob job)
        {
            var list = job.Fits;
            bool one = job.Files.Count == 1;
            var first = list.Count > 0 ? list[0] : null;
            float y = ConvTop(FitLead), mark = ConvPad + FitLead / 2;
            FitMark(mark, mark, FitLead / 2, one ? first == null || FitBad(first) : FitCount(job) < job.Files.Count);
            if (one)
            {
                string[] lines = first != null ? FitLines(first) : new[] { "" };
                ConvHeader(w, FitTitle(job), lines[0], FitLead);
                if (lines.Length > 1)
                {
                    float x = ConvPad + FitLead + 14;
                    p.Text(lines[1], Ink.Text(12.5f), p.T.Sub, x, mark + 30.25f, w - x - ConvPad, StringAlignment.Near);
                    y += 22;
                }
            }
            else
            {
                ConvHeader(w, FitTitle(job), job.Outputs.Count > 0 ? Lang.T("Salinan ada di samping berkas asli") : Lang.T("Berkas asli tidak diubah"), FitLead);
                // Misses first, so none hide below
                var rows = new List<FitItem>(list.FindAll(FitBad));
                rows.AddRange(list.FindAll(f => !FitBad(f)));
                for (int i = 0; i < Math.Min(FitRows, rows.Count); i++)
                {
                    var f = rows[i];
                    float mid = y + i * FitRowH + FitRowH / 2;
                    FitMark(ConvPad + 9, mid, 9, FitBad(f));
                    float x = ConvPad + 28, tw = w - x - ConvPad;
                    p.Text(f.Name, Ink.Semi(12.5f), p.T.Text, x, mid - 8, tw, StringAlignment.Near);
                    p.Text(FitRow(f), Ink.Text(12f), p.T.Sub, x, mid + 9, tw, StringAlignment.Near);
                }
                y += Math.Min(FitRows, rows.Count) * FitRowH;
                if (rows.Count > FitRows)
                {
                    int missed = 0;
                    for (int i = FitRows; i < rows.Count; i++) if (FitBad(rows[i])) missed++;
                    string more = missed > 0 ? Lang.F("{0} berkas lain, {1} tidak muat", rows.Count - FitRows, missed)
                        : Lang.F("{0} berkas lain juga muat", rows.Count - FitRows);
                    p.Text(more, Ink.Text(12f), p.T.Sub, ConvPad, y + 11, w - 2 * ConvPad, StringAlignment.Near);
                    y += 22;
                }
                if (FitHint(job))
                {
                    p.Text(Lang.T("Untuk yang tidak muat, pilih batas lebih besar"), Ink.Text(12f), p.T.Sub, ConvPad, y + 11, w - 2 * ConvPad, StringAlignment.Near);
                    y += 22;
                }
                y += 6;
            }
            ConvClose(w, FitLead);
            DrawFitButtons(w, y, job, one ? first : null);
        }

        void DrawFitButtons(float w, float y, ConvJob job, FitItem only)
        {
            float x = ConvPad, bw = 104;
            string made = job.Outputs.Count > 0 ? job.Outputs[0] : null;
            if (made != null)
            {
                Pill(new RectangleF(x, y, bw, ConvChipH), "convOpen", Lang.T("Buka"), PillKind.Primary, delegate { OpenPath(made); });
                x += bw + ConvGap;
            }
            string show = made ?? (only != null && only.Kind == FitKind.Already ? only.Path : null);
            if (show != null)
            {
                Pill(new RectangleF(x, y, bw + 22, ConvChipH), "convReveal", Lang.T("Tampilkan di folder"), PillKind.Secondary, delegate { RevealPath(show); });
            }
            else if (only != null && only.Kind == FitKind.Failed)
            {
                Pill(new RectangleF(x, y, bw, ConvChipH), "convRetry", Lang.T("Coba lagi"), PillKind.Primary, delegate { var t = job.Target; convJob = null; StartConvert(t); });
            }
            bool other = job.Fits.Exists(f => f.Kind == FitKind.TooBig);
            Action again = delegate
            {
                convJob = null;
                convAsk = other;
                focusId = null;
                Kick();
            };
            string label = other ? Lang.T("Batas lain") : Lang.T("Format lain");
            if (made == null && other) Pill(new RectangleF(w - ConvPad - bw - 10, y, bw + 10, ConvChipH), "convAgain", label, PillKind.Primary, again);
            else PillText(w - ConvPad, y, ConvChipH, "convAgain", label, true, again);
        }
    }
}
