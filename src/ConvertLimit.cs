using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;

namespace Tepi
{
    enum FitKind { Fits, Already, TooBig, Failed }

    // One file's outcome under a limit
    class FitItem
    {
        public string Path, Name, Made, Error;
        public FitKind Kind;
        public long Before, Size;
        // White replaced a transparent background
        public bool Whitened;
        // PDF: nothing inside could shrink
        public bool Fixed;
    }

    static partial class Converter
    {
        // 1 KB as 1000 bytes: strictest portal
        public static readonly long[] Limits = { 200000, 500000, 1000000, 2000000 };

        // Readable floor for photographed documents
        internal const int FitSide = 2560, FitLong = 1400, FitShort = 720, FitQuality = 45, FitGood = 60, FitBest = 90;

        // PDF rungs: long side, JPEG quality
        static readonly int[,] FitPdfRungs = { { 1800, 68 }, { 1600, 60 }, { 1500, 55 }, { 1400, 50 }, { 1400, 45 } };

        public static bool CanFit(IList<string> files)
        {
            foreach (var f in files) { var k = KindOf(f); if (k != ConvKind.Image && k != ConvKind.Pdf) return false; }
            return files.Count > 0;
        }

        public static string LimitName(long limit)
        {
            return limit < 1000000 ? (limit / 1000) + " KB" : (limit / 1000000) + " MB";
        }

        // Rounded up, so it never flatters
        public static string LimitSize(long n)
        {
            if (n < 1000000) return ((n + 999) / 1000).ToString(CultureInfo.InvariantCulture) + " KB";
            return (((n + 9999) / 10000) / 100.0).ToString("0.##", Fmt.Id) + " MB";
        }

        static void Fit(ConvJob job, string src, ConvKind kind, string dir, string name)
        {
            var item = new FitItem { Path = src, Name = Path.GetFileName(src) };
            try
            {
                item.Before = new FileInfo(src).Length;
                string stem = name + " (" + Lang.T("kompres") + ")";
                if (kind == ConvKind.Pdf) FitPdf(job, item, dir, stem);
                else FitImage(job, item, dir, stem);
            }
            catch (OperationCanceledException) { return; }
            catch (Exception ex)
            {
                if (job.Cancelled) return;
                Log.Write("fit " + item.Name + ": " + ex.Message);
                item.Kind = FitKind.Failed;
                item.Error = FitError(ex, kind);
            }
            lock (job.Fits) job.Fits.Add(item);
            if (item.Made != null) lock (job.Outputs) job.Outputs.Add(item.Made);
        }

        static string FitError(Exception ex, ConvKind kind)
        {
            if (ex is FitWriteException) return Lang.T("Folder tidak bisa ditulisi. Salin berkas ke folder lain");
            if (ex is OutOfMemoryException) return Lang.T("Memori tidak cukup. Tutup aplikasi lain lalu coba lagi");
            if (ex is FileNotFoundException || ex is DirectoryNotFoundException) return Lang.T("Berkas tidak ditemukan. Pilih ulang berkasnya");
            if (ex is UnauthorizedAccessException || ex is IOException) return Lang.T("Berkas tidak bisa dibaca. Tutup program yang memakainya");
            if (ex is InvalidOperationException && ex.Message == Lang.T("PDF dikunci kata sandi")) return ex.Message;
            return kind == ConvKind.Pdf ? Lang.T("PDF rusak atau tidak didukung") : Lang.T("Gambar rusak atau tidak didukung");
        }

        class FitWriteException : Exception
        {
            public FitWriteException(Exception inner) : base(inner.Message, inner) { }
        }

        static void FitStop(ConvJob job) { if (job.Cancelled) throw new OperationCanceledException(); }

        static void FitStep(ConvJob job, float part)
        {
            FitStop(job);
            job.Part = part;
            job.Ping();
        }

        // Written whole, only when it fits
        static void FitSave(ConvJob job, FitItem item, string dir, string stem, string ext, byte[] data)
        {
            FitStop(job);
            string path = UniqueFile(dir, stem, ext);
            bool made = false;
            try
            {
                using (var fs = new FileStream(path, FileMode.CreateNew))
                {
                    made = true;
                    fs.Write(data, 0, data.Length);
                }
            }
            catch (Exception ex)
            {
                if (made) TryDelete(path);
                throw new FitWriteException(ex);
            }
            item.Made = path;
            item.Size = data.Length;
            item.Kind = FitKind.Fits;
        }

        // Images: quality first, then fewer pixels

        static void FitImage(ConvJob job, FitItem item, string dir, string stem)
        {
            long limit = job.Limit, target = limit * 98 / 100;
            FitStep(job, 0.05f);
            using (var bmp = Decode(item.Path))
            {
                if (item.Before < limit) { item.Kind = FitKind.Already; item.Size = item.Before; return; }
                item.Whitened = HasAlpha(bmp);
                int longSide = Math.Max(bmp.Width, bmp.Height), shortSide = Math.Min(bmp.Width, bmp.Height);
                double k = Math.Min(1.0, Math.Max((double)FitSide / longSide, (double)FitShort / shortSide));
                double floor = Math.Min(k, Math.Max((double)FitLong / longSide, (double)FitShort / shortSide));
                float part = 0.2f;
                while (true)
                {
                    bool last = k <= floor;
                    FitStep(job, part);
                    using (var flat = FitFlat(bmp, k))
                    {
                        int low = last ? FitQuality : FitGood;
                        byte[] best = PdfLite.Jpeg(flat, low);
                        if (best.Length <= target)
                        {
                            // Highest quality still under the target
                            int a = low + 1, b = FitBest;
                            while (a <= b)
                            {
                                FitStep(job, part = part + (0.95f - part) * 0.25f);
                                int q = (a + b) / 2;
                                var data = PdfLite.Jpeg(flat, q);
                                if (data.Length <= target) { best = data; a = q + 1; }
                                else b = q - 1;
                            }
                            FitSave(job, item, dir, stem, ".jpg", best);
                            return;
                        }
                        if (last)
                        {
                            // Inside the margin still counts
                            if (best.Length < limit) FitSave(job, item, dir, stem, ".jpg", best);
                            else { item.Kind = FitKind.TooBig; item.Size = Math.Min(best.Length, item.Before); }
                            return;
                        }
                        // Jump by how far off it is
                        double jump = Math.Max(0.5, Math.Min(0.88, Math.Sqrt((double)target / best.Length)));
                        k = Math.Max(floor, k * jump);
                        part = part + (0.95f - part) * 0.3f;
                    }
                }
            }
        }

        static Bitmap FitFlat(Bitmap src, double k)
        {
            if (k >= 1) return Flatten(src);
            using (var small = Scaled(src, Math.Max(1, (int)Math.Round(src.Width * k)), Math.Max(1, (int)Math.Round(src.Height * k))))
                return Flatten(small);
        }

        // PDF: mildest rung that fits

        static void FitPdf(ConvJob job, FitItem item, string dir, string stem)
        {
            long limit = job.Limit, target = limit * 98 / 100;
            FitStep(job, 0.02f);
            if (item.Before < limit)
            {
                if (PdfFile.Open(item.Path).Pages().Count == 0) throw new InvalidDataException("no pages");
                item.Kind = FitKind.Already;
                item.Size = item.Before;
                return;
            }
            int rungs = FitPdfRungs.GetLength(0), passes = 0, images = 0;
            var temps = new string[rungs];
            var sizes = new long[rungs];
            try
            {
                Func<int, long> pass = i =>
                {
                    temps[i] = Path.Combine(Path.GetTempPath(), "tepi-" + Guid.NewGuid().ToString("N") + ".pdf");
                    float done = passes++;
                    var res = PdfLite.Compress(item.Path, temps[i], FitPdfRungs[i, 0], FitPdfRungs[i, 1],
                        p => FitStep(job, (done + p) / rungs));
                    images = Math.Max(images, res.Images);
                    return sizes[i] = res.After;
                };
                int take = -1, floor = rungs - 1;
                if (pass(0) <= target) take = 0;
                // Floor first: hopeless files stop early
                else if (pass(floor) < limit)
                {
                    take = floor;
                    // Halve the rungs between, sharpest wins
                    for (int a = 1, b = floor - 1; sizes[floor] <= target && a <= b; )
                    {
                        int mid = (a + b) / 2;
                        if (pass(mid) <= target) { take = mid; b = mid - 1; }
                        else a = mid + 1;
                    }
                }
                if (take < 0)
                {
                    item.Kind = FitKind.TooBig;
                    item.Size = Math.Min(Math.Min(sizes[0], sizes[floor]), item.Before);
                    item.Fixed = images == 0;
                    return;
                }
                FitStop(job);
                Verify(item.Path, temps[take]);
                FitSave(job, item, dir, stem, ".pdf", File.ReadAllBytes(temps[take]));
            }
            finally { foreach (var t in temps) if (t != null) TryDelete(t); }
        }
    }
}
