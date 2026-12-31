using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Windows.Forms;

namespace Tepi
{
    // Receive files: QR on the island, upload page on the phone
    partial class Island
    {
        const char IcoTerima = (char)0xED14;
        const float TerimaW = 420, TerimaH = 208, TerimaQr = 176;
        QrInbox inbox;
        bool[,] inboxDark;
        Bitmap inboxQrBmp;
        float inboxQrScale;
        DateTime inboxUntilUtc;
        bool inboxDraining;
        readonly List<Transfer> inboxFiles = new List<Transfer>();
        readonly Dictionary<int, Transfer> inboxIds = new Dictionary<int, Transfer>();
        static readonly object TerimaTag = new object();
        Func<DateTime, double> terimaRing;
        RectangleF terimaRingAt;
        string terimaLeftText = "";
        int terimaLeftKey = -1;

        bool TerimaFeature { get { return settings.GetBool("terima", false); } }
        bool TerimaOn { get { return inbox != null; } }

        // Toasts for finished files show over the QR
        bool TerimaShown() { return inbox != null && !(toast != null && ReferenceEquals(toast.Data, TerimaTag)); }

        // Test copies: loopback and a fixed port
        static bool TerimaLoopback { get { return Settings.TestMode && Environment.GetEnvironmentVariable("TEPI_TERIMA_LOOPBACK") == "1"; } }

        static int TerimaPort()
        {
            int port;
            return Settings.TestMode && int.TryParse(Environment.GetEnvironmentVariable("TEPI_TERIMA_PORT"), out port) ? port : 0;
        }

        string TerimaDefaultDir() { return Path.Combine(Settings.TestMode ? Settings.Dir : DownloadsFolder() ?? Settings.Dir, "Tepi"); }

        string TerimaDir()
        {
            string own = settings.Get("terima.dir", "");
            if (own.Length > 3 && Path.IsPathRooted(own) && !own.StartsWith(@"\\") && !own.StartsWith("//")) return own;
            return TerimaDefaultDir();
        }

        static readonly int[] TerimaSizes = { 100, 500, 1000, 2000 };

        long TerimaMaxBytes() { return Math.Max(10, Math.Min(4000, settings.GetInt("terima.max", 500))) * 1024L * 1024; }

        void ToggleTerima() { if (inbox != null) CloseTerima(); else OpenTerima(); }

        void OpenTerima()
        {
            if (inbox != null) { Kick(); return; }
            if (KirimBusy()) return;
            IPAddress at = TerimaLoopback ? IPAddress.Loopback : QrInbox.LanAddress();
            if (at == null) { ShowFail(IcoTerima, Lang.T("Tidak ada jaringan lokal"), Lang.T("Sambungkan laptop ke Wi-Fi dulu"), true); return; }
            string dir = TerimaDir();
            try { Directory.CreateDirectory(dir); }
            catch (Exception ex) { Log.Write("terima dir: " + ex.Message); ShowFail(IcoTerima, Lang.T("Folder tujuan tidak bisa dibuat"), dir, true); return; }
            var box = new QrInbox(at, dir, Lang.English) { FileCap = TerimaMaxBytes(), KeepOpen = settings.GetBool("terima.keep", false) };
            box.Moved += (id, name, got, size) => Post(() => TerimaMoved(box, id, name, got, size));
            box.Received += (id, path, name) => Post(() => TerimaReceived(box, id, path, name));
            box.Failed += (id, name) => Post(() => TerimaFailed(box, id, name));
            box.Batch += () => Post(() => { if (ReferenceEquals(box, inbox) && !box.KeepOpen) CloseTerima(); });
            box.Abused += () => Post(() =>
            {
                if (!ReferenceEquals(box, inbox)) return;
                CloseTerima();
                ShowWarn(IcoTerima, Lang.T("Terima berkas ditutup"), Lang.T("Terlalu banyak alamat salah dari jaringan"), true);
            });
            CloseKirim();
            if (!box.Start(TerimaPort())) { ShowFail(IcoTerima, Lang.T("Port tidak bisa dibuka"), at.ToString(), true); return; }
            var dark = Qr.Encode(box.Url);
            if (dark == null) { box.Close(); return; }
            inbox = box;
            inboxDark = dark;
            inboxUntilUtc = DateTime.UtcNow.AddMinutes(5);
            inboxDraining = false;
            inboxFiles.Clear();
            inboxIds.Clear();
            expanded = false;
            Kick();
        }

        void CloseTerima()
        {
            if (inbox == null) return;
            var box = inbox;
            inbox = null;
            inboxDark = null;
            box.Close();
            if (inboxQrBmp != null) { inboxQrBmp.Dispose(); inboxQrBmp = null; }
            foreach (var t in inboxFiles) if (!t.Done) { t.Done = true; t.Failed = true; }
            Kick();
        }

        // Every second: expiry, then drain running uploads
        void TickTerima()
        {
            if (inbox == null) return;
            var now = DateTime.UtcNow;
            if (now < inboxUntilUtc) return;
            if (inbox.Busy == 0 || now > inboxUntilUtc.AddMinutes(30)) { CloseTerima(); return; }
            if (inboxDraining) return;
            inboxDraining = true;
            inbox.StopAccepting();
            Kick();
        }

        Transfer TerimaRow(int id, string name)
        {
            Transfer t;
            if (inboxIds.TryGetValue(id, out t)) return t;
            t = new Transfer { Name = name, Incoming = true, Size = 1 };
            inboxIds[id] = t;
            inboxFiles.Insert(0, t);
            if (inboxFiles.Count > 20) inboxFiles.RemoveAt(inboxFiles.Count - 1);
            return t;
        }

        void TerimaMoved(QrInbox box, int id, string name, long got, long size)
        {
            if (!ReferenceEquals(box, inbox)) return;
            var t = TerimaRow(id, name);
            t.Got = got;
            t.Size = Math.Max(1, size);
            t.AtUtc = DateTime.UtcNow;
            if (current == View.Terima) Kick();
        }

        void TerimaReceived(QrInbox box, int id, string path, string name)
        {
            var t = TerimaRow(id, name);
            t.Name = name;
            t.Path = path;
            t.Done = true;
            t.Got = t.Size;
            if (ShelfOn) AddToShelf(new[] { path });
            ShowOk(IcoTerima, Lang.T("Berkas diterima"), name, true);
            if (toast != null && toast.View == View.Info && toast.Detail == name) toast.Data = TerimaTag;
            Kick();
        }

        void TerimaFailed(QrInbox box, int id, string name)
        {
            if (!ReferenceEquals(box, inbox)) return;
            var t = TerimaRow(id, name);
            t.Done = true;
            t.Failed = true;
            Kick();
        }

        void TerimaKeep()
        {
            if (inbox == null) return;
            bool keep = !inbox.KeepOpen;
            inbox.KeepOpen = keep;
            settings.Set("terima.keep", keep);
            settings.Save();
            Kick();
        }

        string DescribeTerima()
        {
            return inbox == null ? "" : Lang.T("Terima berkas lewat QR") + ". " + inbox.Bind + ":" + inbox.Port;
        }

        // Island view

        // Whole device pixels per module
        Bitmap TerimaQrBitmap()
        {
            if (inboxDark == null) return null;
            if (inboxQrBmp != null && inboxQrScale == scale) return inboxQrBmp;
            if (inboxQrBmp != null) inboxQrBmp.Dispose();
            int n = inboxDark.GetLength(0) + 8;
            int px = Math.Max(1, (int)Math.Floor((TerimaQr - 8) * scale / n));
            inboxQrBmp = Qr.Render(inboxDark, px);
            inboxQrScale = scale;
            return inboxQrBmp;
        }

        void DrawTerima(float w, float h, DateTime now)
        {
            var box = inbox;
            if (box == null) return;
            var tile = new RectangleF(16, 16, TerimaQr, TerimaQr);
            p.FillRound(tile, 18, Color.White);
            var qr = TerimaQrBitmap();
            if (qr != null)
            {
                float side = qr.Width / scale;
                float qx = (float)Math.Round((tile.X + (tile.Width - side) / 2) * scale) / scale, qy = (float)Math.Round((tile.Y + (tile.Height - side) / 2) * scale) / scale;
                DrawBaked(qr, qx, qy);
            }
            // Ring top meets the tile top
            float x = tile.Right + 18, right = w - 16, cy = 27;
            string title = inboxDraining ? Lang.T("Menyelesaikan kiriman") : Lang.T("Terima berkas");
            p.Text(title, Ink.Semi(14f), p.T.Text, x, cy, right - x - (inboxDraining ? 0 : 66), StringAlignment.Near);
            p.Text(box.Bind + ":" + box.Port, Ink.Text(12f), p.T.Sub, x, cy + 20, right - x, StringAlignment.Near);
            if (!inboxDraining)
            {
                terimaRingAt = new RectangleF(right - 64, cy - 14, 64, 28);
                if (terimaRing == null) terimaRing = PaintTerimaRing;
                LiveRect(terimaRingAt, terimaRing);
            }
            float ry = 82;
            if (inboxFiles.Count == 0)
            {
                ry = 86;
                p.Text(Lang.T("Pindai dengan kamera HP"), Ink.Text(12.5f), p.T.Text, x, ry + 2, right - x, StringAlignment.Near);
                p.Text(Lang.T("Satu Wi-Fi dengan laptop"), Ink.Small(11.5f), p.T.Sub, x, ry + 22, right - x, StringAlignment.Near);
                p.Text(Lang.F("Masuk ke {0} dan Rak", Path.GetFileName(TerimaDir().TrimEnd('\\'))), Ink.Small(11.5f), p.T.Sub, x, ry + 40, right - x, StringAlignment.Near);
            }
            for (int i = 0; i < inboxFiles.Count && i < 3; i++)
            {
                var t = inboxFiles[i];
                float rcy = ry + i * 26;
                string state = t.Failed ? Lang.T("Gagal") : t.Done ? (ShelfOn ? Lang.T("Di Rak") : Lang.T("Tersimpan")) : (int)(100 * Math.Min(1.0, (double)t.Got / t.Size)) + "%";
                float sw = p.Measure(state, Ink.Small(11f)) + 4;
                p.TextRight(state, Ink.Small(11f), t.Failed ? p.T.Negative : p.T.Sub, right, rcy - (t.Done ? 0 : 3));
                p.Text(t.Name, Ink.Text(12.5f), p.T.Text, x, rcy - (t.Done ? 0 : 3), right - sw - x - 6, StringAlignment.Near);
                if (t.Done) continue;
                var bar = new RectangleF(x, rcy + 8, right - x, 3);
                p.FillRound(bar, 1.5f, p.T.Quaternary);
                p.FillRound(new RectangleF(bar.X, bar.Y, Math.Max(3, bar.Width * Math.Min(1f, (float)t.Got / t.Size)), bar.Height), 1.5f, p.T.Accent);
            }
            float by = h - 16 - 30;
            string close = Lang.T("Tutup"), keep = Lang.T("Tetap buka");
            float px = 13f;
            while (px > 10.5f && p.Measure(close + keep, Ink.Semi(px)) + 89 > right - x) px -= 0.5f;
            float cw = p.Measure(close, Ink.Semi(px)) + 32, kw = p.Measure(keep, Ink.Semi(px)) + 49;
            Pill(new RectangleF(right - cw, by, cw, 30), "terimaClose", close, PillKind.Secondary, CloseTerima);
            var kr = new RectangleF(right - cw - 8 - kw, by, kw, 30);
            bool on = box.KeepOpen;
            Pill(kr, "terimaKeep", "", on ? PillKind.Primary : PillKind.Secondary, TerimaKeep, !inboxDraining);
            Color ink = on ? p.T.OnAccent : p.T.Text;
            if (on) p.Symbol(Sym.Check, kr.X + 21.5f, kr.Y + 15, 11f, ink);
            else p.Circle(kr.X + 21.5f, kr.Y + 15, 5f, Ink.A(p.T.Text, 0.25f));
            p.Text(keep, Ink.Semi(px), inboxDraining ? p.T.Faint : ink, kr.X + 33, kr.Y + 15, kw - 38, StringAlignment.Near);
        }

        // Countdown ring, redrawn once a second
        double PaintTerimaRing(DateTime now)
        {
            var box = inbox;
            if (box == null) return 0;
            var left = inboxUntilUtc - now;
            if (left.Ticks < 0) left = TimeSpan.Zero;
            int secs = (int)Math.Ceiling(left.TotalSeconds);
            if (secs != terimaLeftKey) { terimaLeftKey = secs; terimaLeftText = (secs / 60) + ":" + (secs % 60).ToString("00"); }
            var r = terimaRingAt;
            float rcx = r.Right - 11.1f, rcy = r.Y + r.Height / 2;
            Ring(rcx, rcy, 10, (float)(left.TotalSeconds / 300), p.T.Accent, 2.2f);
            p.TextRight(terimaLeftText, Ink.Semi(12.5f), p.T.Sub, rcx - 16, rcy);
            if (secs <= 0) return 0;
            return left.TotalSeconds - Math.Floor(left.TotalSeconds) + 0.02;
        }

        // Tray: shown while the feature is on
        ToolStripMenuItem TerimaTrayItem()
        {
            var item = new ToolStripMenuItem(Lang.T("Terima berkas lewat QR"), null, delegate { ToggleTerima(); }) { Visible = false };
            menu.Opening += delegate
            {
                item.Visible = TerimaFeature;
                item.Checked = inbox != null;
            };
            return item;
        }

        // Rak cell beside Tambah
        void DrawShelfTerima(RectangleF cell)
        {
            var hit = RectangleF.Inflate(cell, -4, -4);
            AddHit(hit, "shelfTerima", ToggleTerima);
            bool hover = Hover("shelfTerima");
            if (hover) p.FillRound(hit, 16, Pressed("shelfTerima") ? p.T.FillHover : p.T.Fill);
            var box = new RectangleF(cell.X + cell.Width / 2 - ShelfThumbPx / 2, cell.Y + ShelfThumbTop, ShelfThumbPx, ShelfThumbPx);
            using (var pen = new Pen(Ink.A(p.T.Text, (hover ? 0.6f : 0.35f) * p.Alpha), 1.4f) { DashPattern = new[] { 4f, 3f } })
            using (var path = Ink.Round(box, 12)) g.DrawPath(pen, path);
            p.Icon(IcoTerima, 20f, hover ? p.T.Text : p.T.Sub, box.X + box.Width / 2, box.Y + box.Height / 2);
            p.Text(Lang.T("Terima"), Ink.Small(11f), hover ? p.T.Text : p.T.Sub, cell.X + cell.Width / 2, cell.Y + ShelfLabelY, cell.Width - 12, StringAlignment.Center);
        }

        partial class PrefsWindow
        {
            // Terima berkas lewat QR sub page
            void TerimaRows(Action<string> cap, Action<KitRow> add)
            {
                var main = Row(Lang.T("Terima berkas lewat QR"), Lang.T("HP satu Wi-Fi memindai QR di island, lalu mengunggah lewat browser"),
                    Switch("terima", false, on =>
                    {
                        island.SetFlag("terima", on);
                        if (!on) island.CloseTerima();
                        Relayout();
                    }));
                main.Glyph = IcoTerima;
                add(main);
                bool on2 = settings.GetBool("terima", false);
                if (!on2 && !listing) { add(Turunan("Mulai terima", "Folder tujuan", "Batas per berkas", "Tetap buka sesudah kiriman selesai")); return; }
                var open = Button(Lang.T("Tampilkan QR"), false, delegate { island.OpenTerima(); });
                open.Enabled = on2;
                var openRow = Row(Lang.T("Mulai terima"), Lang.T("Port terbuka selama QR tampil, paling lama 5 menit. Juga dari tray dan Rak"), open);
                openRow.Glyph = IcoTerima;
                add(openRow);
                string own = settings.Get("terima.dir", "");
                var pick = Button(own.Length > 0 ? Lang.T("Kembalikan") : Lang.T("Pilih folder…"), false, delegate
                {
                    if (settings.Get("terima.dir", "").Length > 0) settings.Set("terima.dir", "");
                    else
                    {
                        using (var d = new FolderBrowserDialog { Description = Lang.T("Folder untuk berkas dari HP"), SelectedPath = island.TerimaDir() })
                        {
                            if (FocusHome.Ask(d, this) != DialogResult.OK || d.SelectedPath.StartsWith(@"\\")) return;
                            settings.Set("terima.dir", d.SelectedPath);
                        }
                    }
                    settings.Save();
                    Relayout();
                });
                pick.Enabled = on2;
                var dirRow = Row(Lang.T("Folder tujuan"), island.TerimaDir(), pick);
                dirRow.Glyph = (char)0xE8B7;
                add(dirRow);
                int mb = settings.GetInt("terima.max", 500);
                var sizes = Popup(new[] { "100 MB", "500 MB", "1 GB", "2 GB" }, Math.Max(0, Array.IndexOf(TerimaSizes, mb)), i => { settings.Set("terima.max", TerimaSizes[i]); settings.Save(); });
                sizes.Enabled = on2;
                var sizeRow = Row(Lang.T("Batas per berkas"), Lang.T("Satu sesi menerima paling banyak 50 berkas dan 2 GB"), sizes);
                sizeRow.Glyph = (char)0xE7B8;
                var keep = Switch("terima.keep", false, v => { settings.Set("terima.keep", v); settings.Save(); });
                keep.Enabled = on2;
                var keepRow = Row(Lang.T("Tetap buka sesudah kiriman selesai"), Lang.T("Kalau mati, QR tertutup begitu HP selesai mengirim"), keep);
                keepRow.Glyph = (char)0xE8A7;
                add(keepRow);
                cap(Lang.T("Lanjutan"));
                add(sizeRow);
            }
        }
    }
}
