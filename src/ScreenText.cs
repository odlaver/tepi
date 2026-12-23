using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Tepi
{
    // Snip an area: its text or QR is copied, or asked about
    partial class Island
    {
        const int ScreenTextHotkey = 19, AskHotkey = 25;
        System.Windows.Forms.Timer screenTextWait;
        // This snip goes to Suruh Tepi, not the clipboard
        bool snipAsk;

        // The next snip goes to OCR
        bool ScreenTextArmed { get { return screenTextWait != null && screenTextWait.Enabled; } }

        void ReadScreenText() { ArmSnip(false); }

        void AskScreen() { ArmSnip(true); }

        void ArmSnip(bool ask)
        {
            snipAsk = ask;
            if (screenTextWait == null)
            {
                screenTextWait = new System.Windows.Forms.Timer { Interval = 60000 };
                screenTextWait.Tick += delegate { DisarmScreenText(); };
            }
            screenTextWait.Stop();
            screenTextWait.Start();
            ApplyClips();
            // Windows' own snip: no overlay of ours
            try { ShellApp.Open("ms-screenclip:"); }
            catch (Exception ex)
            {
                Log.Write("screenclip: " + ex.Message);
                DisarmScreenText();
                ShowFail('\uE8C8', Lang.T("Alat potong layar tidak terbuka"), "", true);
            }
        }

        void DisarmScreenText()
        {
            if (screenTextWait != null) screenTextWait.Stop();
            ApplyClips();
        }

        DateTime screenTextTookUtc;

        // True: picture was meant for text
        bool TakeScreenText(IDataObject data)
        {
            // One copy can fire twice
            if ((DateTime.UtcNow - screenTextTookUtc).TotalSeconds < 1.5) return true;
            if (!ScreenTextArmed) return false;
            bool ask = snipAsk;
            DisarmScreenText();
            screenTextTookUtc = DateTime.UtcNow;
            Bitmap copy = null;
            try
            {
                using (var clip = data.GetData(DataFormats.Bitmap, true) as Bitmap)
                    if (clip != null) copy = OwnCopy(clip);
            }
            catch (Exception ex) { Log.Write("screen text read: " + ex.Message); }
            if (copy == null) return false;
            ocrBusy = true;
            bool ocr = OcrNow();
            ThreadPool.QueueUserWorkItem(delegate
            {
                string path = Path.Combine(Path.GetTempPath(), "Tepi-teks-" + Guid.NewGuid().ToString("N") + ".png");
                string text = null, qr = null;
                try
                {
                    qr = QrScan.Read(copy);
                    // A link just opens: no OCR
                    if (ocr && (qr == null || (ask && QrUrl(qr) == null))) { copy.Save(path, ImageFormat.Png); text = Ocr.Read(path); }
                }
                catch (Exception ex) { Log.Write("screen text: " + ex.Message); }
                finally { copy.Dispose(); TryDelete(path); }
                Post(() =>
                {
                    ocrBusy = false;
                    if (!ocr && qr == null) ShowWarn('\uE8C8', Lang.T("OCR Windows belum tersedia"), Lang.T("Tambahkan bahasa di Pengaturan Windows"), true);
                    else if (qr != null && OpenQr(qr)) { }
                    else if (ask) PointAt(text, qr);
                    else if (qr != null) CopyQr(qr);
                    else CopyRead(text);
                });
            });
            return true;
        }
    }
}
