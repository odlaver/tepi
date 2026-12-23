using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Tepi
{
    // Send files or links by QR
    partial class Island
    {
        const char IcoKirim = (char)0xED14, IcoKirimHp = (char)0xE8EA;
        const float KirimW = 520, KirimH = 240, KirimTile = 208;
        // Files per card, bytes one QR holds
        const int KirimMax = 50, KirimTextMax = 213;
        // Seconds: card, silence, out of sight
        const int KirimLife = 300, KirimQuiet = 30, KirimCovered = 20;

        // Files with a server, or plain text
        class KirimCard : IDisposable
        {
            public QrOutbox Box;
            public readonly List<OutFile> Files = new List<OutFile>();
            public OutState[] States;
            public string Network, Text;
            public long Bytes;
            public int Folders, Gone, Remote, Told = -1;
            public bool Link, Help, Lost;
            public bool[,] Dark;
            public Bitmap Picture;
            public float PictureScale;
            public readonly Stopwatch Age = Stopwatch.StartNew();
            public DateTime SeenUtc = DateTime.UtcNow;

            public void Dispose() { if (Picture != null) Picture.Dispose(); }

            // Real local files only
            public void Look(IEnumerable<string> paths)
            {
                var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var raw in paths)
                {
                    try
                    {
                        string full = raw.StartsWith(@"\\") || raw.StartsWith("//") ? null : Path.GetFullPath(raw);
                        if (full == null || full.StartsWith(@"\\") || full.IndexOf(':', 2) >= 0) { Remote++; continue; }
                        if (!known.Add(full)) continue;
                        if (Directory.Exists(full)) { Folders++; continue; }
                        var info = new FileInfo(full);
                        if (!info.Exists) { Gone++; continue; }
                        Files.Add(new OutFile { Path = full, Name = info.Name, Size = info.Length });
                        Bytes += info.Length;
                    }
                    catch (Exception) { Gone++; }
                }
            }
        }

        KirimCard kirim;
        int kirimAsk;
        static readonly object KirimTag = new object();
        Func<DateTime, double> kirimRing, kirimRows;
        RectangleF kirimRingAt, kirimRowsAt;
        string kirimLeftText = "";
        int kirimLeftKey = -1;

        bool KirimFeature { get { return settings.GetBool("kirimqr", false); } }

        // Its own notices show over the card
        bool KirimShown() { return kirim != null && !(toast != null && ReferenceEquals(toast.Data, KirimTag)); }

        // Test copies: loopback and a fixed port
        static NetSpot KirimSpot()
        {
            if (Settings.TestMode && Environment.GetEnvironmentVariable("TEPI_KIRIM_LOOPBACK") == "1") return new NetSpot { Address = IPAddress.Loopback, Key = "loopback" };
            return NetSpot.Find();
        }

        static int KirimPort()
        {
            int port;
            return Settings.TestMode && int.TryParse(Environment.GetEnvironmentVariable("TEPI_KIRIM_PORT"), out port) ? port : 0;
        }

        // Open and close

        // Looked up off the UI thread
        void KirimFiles(IEnumerable<string> paths)
        {
            if (KirimBusy()) return;
            var list = new List<string>(paths);
            int ask = ++kirimAsk;
            ThreadPool.QueueUserWorkItem(delegate
            {
                var card = new KirimCard();
                card.Look(list);
                var spot = card.Files.Count > 0 ? KirimSpot() : null;
                Post(delegate { if (ask == kirimAsk) OpenKirim(card, spot); });
            });
        }

        void OpenKirim(KirimCard card, NetSpot spot)
        {
            if (!KirimFeature || KirimBusy()) return;
            int n = card.Files.Count;
            if (n == 0)
            {
                if (card.Folders > 0) KirimSay(2, Lang.T("Folder tidak bisa dikirim"), Lang.T("Jadikan ZIP dulu, lalu kirim ZIP itu"));
                else if (card.Remote > 0) KirimSay(2, Lang.T("Berkas jaringan tidak bisa dikirim"), Lang.T("Salin dulu ke laptop ini"));
                else KirimSay(2, Lang.T("Berkasnya sudah tidak ada"), Lang.T("Mungkin sudah dipindah atau dihapus"));
                return;
            }
            if (n > KirimMax) { KirimSay(2, Lang.T("Terlalu banyak berkas"), Lang.F("Paling banyak {0} sekali kirim. Jadikan satu ZIP dulu", KirimMax)); return; }
            if (spot == null) { KirimSay(3, Lang.T("Tidak ada jaringan lokal"), Lang.T("Sambungkan laptop ke Wi-Fi atau hotspot HP")); return; }
            // One session at a time
            CloseKirim();
            CloseTerima();
            var box = new QrOutbox(spot.Address, card.Files, Lang.English);
            box.Changed += () => Post(() => KirimChanged(box));
            if (!box.Start(KirimPort(), KirimLife * 1000)) { KirimSay(3, Lang.T("Port tidak bisa dibuka"), Lang.T("Coba lagi. Kalau tetap gagal, buka ulang Tepi")); return; }
            card.Box = box;
            card.Network = spot.Key;
            card.States = new OutState[n];
            card.Dark = Qr.Encode(box.Url);
            PlaceKirim(card);
        }

        // Link or short text, no network
        void KirimText(string text)
        {
            if (KirimBusy()) return;
            bool link = KirimIsLink(text);
            string raw = text.Trim();
            var dark = KirimFits(raw) ? Qr.Encode(raw) : null;
            if (dark == null) { KirimSay(3, Lang.T("Teks terlalu panjang untuk QR"), Lang.T("Potong dulu, atau kirim sebagai berkas")); return; }
            CloseKirim();
            CloseTerima();
            PlaceKirim(new KirimCard { Dark = dark, Link = link, Text = Fmt.OneLine(Fmt.Visible(raw), 400) });
        }

        static bool KirimFits(string text) { return Encoding.UTF8.GetByteCount(text) <= KirimTextMax; }

        static bool KirimIsLink(string text)
        {
            string t = text.Trim();
            Uri u;
            if (t.Length > 2000 || t.IndexOfAny(new[] { ' ', '\t', '\r', '\n' }) >= 0 || !Uri.TryCreate(t, UriKind.Absolute, out u)) return false;
            return u.Scheme == "http" || u.Scheme == "https" || u.Scheme == "mailto" || u.Scheme == "tel";
        }

        void PlaceKirim(KirimCard card)
        {
            kirim = card;
            WatchKirim(true, card.Box != null);
            expanded = false;
            if (keyboardMode) focusId = "kirimClose";
            Kick();
        }

        void CloseKirim()
        {
            var card = kirim;
            if (card == null) return;
            kirim = null;
            kirimAsk++;
            WatchKirim(false, card.Box != null);
            if (card.Box != null) card.Box.Close();
            card.Dispose();
            expanded = false;
            if (focusId == "kirimClose") ExitKeyboard();
            Kick();
        }

        // Switched off: text cards may stay
        void KirimOff()
        {
            if (kirim != null && kirim.Box != null) CloseKirim();
            Kick();
        }

        // A running transfer is never thrown away
        bool KirimBusy()
        {
            if (inbox != null && inbox.Busy > 0)
            {
                KirimSay(2, Lang.T("Masih ada kiriman masuk"), Lang.T("Tunggu selesai atau tutup kartunya dulu"));
                return true;
            }
            if (kirim == null || kirim.Box == null || kirim.Box.Sending == 0) return false;
            KirimSay(2, Lang.T("Masih ada unduhan berjalan"), Lang.T("Tunggu selesai atau tutup kartunya dulu"));
            return true;
        }

        void KirimSay(int kind, string title, string detail)
        {
            ShowKind(kind, IcoKirim, title, detail, true);
            if (toast != null && toast.View == View.Info && toast.Title == title) toast.Data = KirimTag;
            Kick();
        }

        // Watched only while a card shows
        void WatchKirim(bool on, bool network)
        {
            if (on)
            {
                SystemEvents.SessionSwitch += OnKirimSession;
                SystemEvents.PowerModeChanged += OnKirimPower;
                if (!network) return;
                NetworkChange.NetworkAddressChanged += OnKirimNetwork;
                NetworkChange.NetworkAvailabilityChanged += OnKirimNetwork;
                return;
            }
            SystemEvents.SessionSwitch -= OnKirimSession;
            SystemEvents.PowerModeChanged -= OnKirimPower;
            if (!network) return;
            NetworkChange.NetworkAddressChanged -= OnKirimNetwork;
            NetworkChange.NetworkAvailabilityChanged -= OnKirimNetwork;
        }

        void OnKirimSession(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason != SessionSwitchReason.SessionUnlock && e.Reason != SessionSwitchReason.SessionLogon) DropKirim();
        }

        void OnKirimPower(object sender, PowerModeChangedEventArgs e) { if (e.Mode == PowerModes.Suspend) DropKirim(); }

        // Port closes without the UI thread
        void DropKirim()
        {
            var card = kirim;
            Post(CloseKirim);
            if (card != null && card.Box != null) card.Box.Close();
        }

        // Another network: the QR points nowhere
        void OnKirimNetwork(object sender, EventArgs e)
        {
            var card = kirim;
            if (card == null || card.Box == null) return;
            var spot = KirimSpot();
            if (spot != null && spot.Key == card.Network) return;
            card.Lost = true;
            card.Box.Close();
            Post(delegate
            {
                if (!ReferenceEquals(card, kirim)) return;
                CloseKirim();
                KirimSay(2, Lang.T("Kirim ke HP ditutup"), Lang.T("Jaringan laptop berganti. Buat QR baru"));
            });
        }

        void KirimChanged(QrOutbox box)
        {
            var card = kirim;
            // Lost network closes with its reason
            if (card == null || card.Lost || !ReferenceEquals(card.Box, box)) return;
            if (!box.Accepting && box.Busy == 0) { CloseKirim(); return; }
            if (box.Seen && card.Told < 0) { card.Told = 0; card.Help = false; Announce(Lang.T("Halaman terbuka di HP")); }
            int n = box.Downloads;
            if (n > card.Told) { if (n > 0) Announce(KirimCount(n)); card.Told = n; }
            Kick();
        }

        // Once a second: help and endings
        void TickKirim()
        {
            var card = kirim;
            if (card == null) return;
            var box = card.Box;
            bool shown = current == View.Kirim && !hiddenByUser && !fullscreen;
            var now = DateTime.UtcNow;
            if (shown) card.SeenUtc = now;
            if (box == null ? card.Age.Elapsed.TotalSeconds >= KirimLife : !KirimFeature) { CloseKirim(); return; }
            if (!shown && (hiddenByUser || (now - card.SeenUtc).TotalSeconds > KirimCovered))
            {
                if (box == null || box.Sending == 0) { CloseKirim(); return; }
                if (box.Accepting) box.StopAccepting();
            }
            if (box == null || card.Help || box.Seen || !box.Accepting || box.Age < KirimQuiet) return;
            card.Help = true;
            Announce(Lang.T("Belum ada HP yang tersambung") + ". " + Lang.T(KirimHelp));
            Kick();
        }

        // Words

        const string KirimHelp = "HP harus memakai Wi-Fi yang sama dengan laptop. Wi-Fi kampus dan kantor sering memisahkan antar perangkat. Kalau begitu, nyalakan hotspot di HP, sambungkan laptop ke hotspot itu, lalu buat QR baru.";

        static string KirimCount(int n) { return n == 1 ? Lang.T("1 unduhan") : Lang.F("{0} unduhan", n); }

        static string KirimAbout(KirimCard card)
        {
            int n = card.Files.Count;
            return (n == 1 ? Lang.T("1 berkas") : Lang.F("{0} berkas", n)) + " · " + Fmt.Bytes(card.Bytes);
        }

        // Rest of the list, skipped items
        static string KirimRest(KirimCard card)
        {
            var parts = new List<string>();
            int more = card.Files.Count - 3, lost = card.Gone + card.Remote;
            if (more > 0) parts.Add(Lang.F("+{0} lainnya", more));
            if (card.Folders > 0) parts.Add(card.Folders == 1 ? Lang.T("1 folder dilewati") : Lang.F("{0} folder dilewati", card.Folders));
            if (lost > 0) parts.Add(lost == 1 ? Lang.T("1 berkas dilewati") : Lang.F("{0} berkas dilewati", lost));
            return string.Join(" · ", parts.ToArray());
        }

        string DescribeKirim()
        {
            var card = kirim;
            if (card == null) return "";
            return Lang.T("Kirim ke HP lewat QR") + ". " + (card.Box != null ? KirimAbout(card) : card.Link ? Lang.T("Tautan") : Lang.T("Teks")) + ". " + Lang.T("Pindai dengan kamera HP");
        }

        // Spoken names for this card
        string KirimLabel(string id)
        {
            if (id == "kirimClose") return Lang.T("Tutup");
            return id == "shelfKirim" || id == "shelfKirimBtn" ? Lang.T("Kirim ke HP lewat QR") : null;
        }

        // Island view

        float KirimHeight()
        {
            return kirim != null && kirim.Help ? KirimH + 58 + p.WrapHeight(Lang.T(KirimHelp), Ink.Text(12.5f), KirimW - 60) : KirimH;
        }

        // Whole pixels; the tile is margin
        Bitmap KirimPicture(KirimCard card)
        {
            if (card.Picture != null && card.PictureScale == scale) return card.Picture;
            if (card.Picture != null) card.Picture.Dispose();
            int n = card.Dark.GetLength(0), px = Math.Max(1, (int)Math.Floor(KirimTile * scale / (n + 8)));
            using (var whole = Qr.Render(card.Dark, px)) card.Picture = whole.Clone(new Rectangle(4 * px, 4 * px, n * px, n * px), whole.PixelFormat);
            card.PictureScale = scale;
            return card.Picture;
        }

        void DrawKirim(float w, float h, DateTime now)
        {
            var card = kirim;
            if (card == null) return;
            var box = card.Box;
            // The tour shows files without a server
            bool files = card.States != null, ending = box != null && !box.Accepting;
            var tile = new RectangleF(16, 16, KirimTile, KirimTile);
            p.FillRound(tile, 18, Color.White);
            var qr = KirimPicture(card);
            float side = qr.Width / scale;
            DrawBaked(qr, (float)Math.Round((tile.X + (tile.Width - side) / 2) * scale) / scale, (float)Math.Round((tile.Y + (tile.Height - side) / 2) * scale) / scale);
            // Port closed: the code no longer works
            if (ending) p.FillRound(tile, 18, Color.FromArgb(230, 255, 255, 255));
            // Ring top meets the tile top
            float x = tile.Right + 18, right = w - 16, cy = 27;
            p.Text(ending ? Lang.T("Menyelesaikan unduhan") : Lang.T("Kirim ke HP"), Ink.Semi(14f), p.T.Text, x, cy, right - x - (ending ? 0 : 66), StringAlignment.Near);
            if (!ending)
            {
                kirimRingAt = new RectangleF(right - 64, cy - 14, 64, 28);
                if (kirimRing == null) kirimRing = PaintKirimRing;
                LiveRect(kirimRingAt, kirimRing);
            }
            p.Text(files ? KirimAbout(card) : card.Link ? Lang.T("Tautan") : Lang.T("Teks"), Ink.Text(12f), p.T.Sub, x, cy + 20, right - x, StringAlignment.Near);
            string close = Lang.T("Tutup"), first, second;
            bool good = false;
            if (!files)
            {
                p.TextBox(card.Text, Ink.Text(12.5f), p.T.Text, new RectangleF(x, 72, right - x, 104));
                first = Lang.T("Pindai dengan kamera HP");
                second = Lang.T("Tidak memakai jaringan");
            }
            else
            {
                kirimRowsAt = new RectangleF(x, 72, right - x, 78);
                if (kirimRows == null) kirimRows = PaintKirimRows;
                LiveRect(kirimRowsAt, kirimRows);
                p.Text(KirimRest(card), Ink.Small(11.5f), p.T.Sub, x, 160, right - x, StringAlignment.Near);
                int n = box != null ? box.Downloads : 0;
                good = box != null && box.Seen;
                first = ending ? Lang.T("QR tidak berlaku lagi") : n > 0 ? KirimCount(n) : good ? Lang.T("Halaman terbuka di HP") : Lang.T("Pindai dengan kamera HP");
                second = ending ? Lang.T("Kartu tertutup setelah ini") : n > 0 ? (KirimAll(card) ? Lang.T("Semua sudah diunduh") : Lang.T("Sebagian belum diunduh")) : good ? Lang.T("Belum ada unduhan") : Lang.T("di Wi-Fi yang sama");
            }
            float cw = p.Measure(close, Ink.Semi(13f)) + 32, by = KirimH - 46, tx = good ? x + 14 : x;
            if (good) p.Circle(x + 4, by + 7, 4, p.T.Positive);
            p.Text(first, Ink.Semi(12.5f), p.T.Text, tx, by + 7, right - cw - 10 - tx, StringAlignment.Near);
            p.Text(second, Ink.Small(11.5f), p.T.Sub, tx, by + 24, right - cw - 10 - tx, StringAlignment.Near);
            Pill(new RectangleF(right - cw, by, cw, 30), "kirimClose", close, PillKind.Secondary, CloseKirim);
            if (!card.Help) return;
            var band = new RectangleF(16, KirimH, w - 32, h - KirimH - 16);
            p.FillRound(band, 14, p.T.Fill);
            p.Text(Lang.T("Belum ada HP yang tersambung"), Ink.Semi(13f), p.T.Text, band.X + 14, band.Y + 18, band.Width - 28, StringAlignment.Near);
            p.TextBox(Lang.T(KirimHelp), Ink.Text(12.5f), p.T.Sub, new RectangleF(band.X + 14, band.Y + 32, band.Width - 28, band.Height - 34));
        }

        static bool KirimAll(KirimCard card)
        {
            card.Box.Snapshot(card.States);
            return Array.TrueForAll(card.States, s => s.Times > 0);
        }

        // Countdown ring, once a second
        double PaintKirimRing(DateTime now)
        {
            var card = kirim;
            if (card == null) return 0;
            double left = card.Box != null ? card.Box.Left : Math.Max(0, KirimLife - card.Age.Elapsed.TotalSeconds);
            int secs = (int)Math.Ceiling(left);
            if (secs != kirimLeftKey) { kirimLeftKey = secs; kirimLeftText = (secs / 60) + ":" + (secs % 60).ToString("00"); }
            var r = kirimRingAt;
            float rcx = r.Right - 11.1f, rcy = r.Y + r.Height / 2;
            Ring(rcx, rcy, 10, (float)(left / KirimLife), p.T.Accent, 2.2f);
            p.TextRight(kirimLeftText, Ink.Semi(12.5f), p.T.Sub, rcx - 16, rcy);
            return secs <= 0 ? 0 : left - Math.Floor(left) + 0.02;
        }

        // Three rows; running downloads always among them
        double PaintKirimRows(DateTime now)
        {
            var card = kirim;
            if (card == null || card.States == null) return 0;
            if (card.Box != null) card.Box.Snapshot(card.States);
            var r = kirimRowsAt;
            int n = card.Files.Count, room = Math.Min(3, n), busy = 0, row = 0;
            foreach (var s in card.States) if (s.Live > 0) busy++;
            int idle = Math.Max(0, room - busy);
            for (int i = 0; i < n && row < room; i++)
            {
                var s = card.States[i];
                if (s.Live == 0 && idle-- <= 0) continue;
                bool live = s.Live > 0;
                float cy = r.Y + 12 + row++ * 26 - (live ? 3 : 0);
                string state = live ? (int)(100 * s.Part) + "%" : s.Times > 1 ? Lang.F("Diunduh {0}x", s.Times) : s.Times == 1 ? Lang.T("Diunduh") : Fmt.Bytes(card.Files[i].Size);
                p.TextRight(state, Ink.Small(11f), p.T.Sub, r.Right, cy);
                p.Text(card.Files[i].Name, Ink.Text(12.5f), p.T.Text, r.X, cy, r.Width - p.Measure(state, Ink.Small(11f)) - 10, StringAlignment.Near);
                if (!live) continue;
                var bar = new RectangleF(r.X, cy + 11, r.Width, 3);
                p.FillRound(bar, 1.5f, p.T.Quaternary);
                p.FillRound(new RectangleF(bar.X, bar.Y, Math.Max(3, bar.Width * Math.Min(1f, s.Part)), bar.Height), 1.5f, p.T.Accent);
            }
            return busy > 0 ? 0.25 : 0;
        }

        // Ways in

        // Tray: shown while the feature is on
        ToolStripMenuItem KirimTrayItem()
        {
            var item = new ToolStripMenuItem(Lang.T("Kirim ke HP lewat QR"), null, delegate { if (kirim != null) CloseKirim(); else BeginInvoke(new Action(PickKirim)); }) { Visible = false };
            menu.Opening += delegate
            {
                item.Visible = KirimFeature;
                item.Checked = kirim != null;
            };
            return item;
        }

        void PickKirim()
        {
            using (var d = new OpenFileDialog { Multiselect = true, Title = Lang.T("Pilih berkas untuk HP"), RestoreDirectory = true })
                if (FocusHome.Ask(d, this) == DialogResult.OK) KirimFiles(d.FileNames);
        }

        // Empty Rak: one more button
        bool KirimStart(float w, float y)
        {
            if (!KirimFeature) return false;
            bool three = shelfPaste || TerimaFeature;
            float bw = 144, x = w / 2 - (three ? bw * 1.5f + 12 : bw + 6);
            Button(new RectangleF(x, y, bw, 34), "shelfPick", Lang.T("Pilih berkas"), true, PickShelfFiles);
            if (shelfPaste) Button(new RectangleF(x += bw + 12, y, bw, 34), "shelfPasteBtn", Lang.T("Tempel"), false, PasteToShelf);
            else if (TerimaFeature) Button(new RectangleF(x += bw + 12, y, bw, 34), "shelfTerimaBtn", Lang.T("Terima dari HP"), false, ToggleTerima);
            Button(new RectangleF(x + bw + 12, y, bw, 34), "shelfKirimBtn", Lang.T("Kirim ke HP"), false, PickKirim);
            return true;
        }

        // Rak cell beside Tambah
        void DrawShelfKirim(RectangleF cell)
        {
            var hit = RectangleF.Inflate(cell, -4, -4);
            AddHit(hit, "shelfKirim", KirimShelf);
            bool hover = Hover("shelfKirim");
            if (hover) p.FillRound(hit, 16, Pressed("shelfKirim") ? p.T.FillHover : p.T.Fill);
            var box = new RectangleF(cell.X + cell.Width / 2 - ShelfThumbPx / 2, cell.Y + ShelfThumbTop, ShelfThumbPx, ShelfThumbPx);
            using (var pen = new Pen(Ink.A(p.T.Text, (hover ? 0.6f : 0.35f) * p.Alpha), 1.4f) { DashPattern = new[] { 4f, 3f } })
            using (var path = Ink.Round(box, 12)) g.DrawPath(pen, path);
            p.Icon(IcoKirimHp, 20f, hover ? p.T.Text : p.T.Sub, box.X + box.Width / 2, box.Y + box.Height / 2);
            int n = shelfPicked.Count;
            p.Text(n > 0 ? Lang.F("Ke HP ({0})", n) : Lang.T("Ke HP"), Ink.Small(11f), hover ? p.T.Text : p.T.Sub, cell.X + cell.Width / 2, cell.Y + ShelfLabelY, cell.Width - 12, StringAlignment.Center);
        }

        // Picked files, the only file, or ask
        void KirimShelf()
        {
            var some = shelf.FindAll(s => shelfPicked.Contains(s.Id));
            if (some.Count == 0 && shelf.Count == 1) some = shelf;
            if (some.Count > 0) { KirimFiles(some.ConvertAll(s => s.Path)); return; }
            var m = new ContextMenuStrip();
            m.Items.Add(Lang.F("Semua di Rak ({0} berkas)", shelf.Count), null, delegate { KirimFiles(shelf.ConvertAll(s => s.Path)); });
            m.Items.Add(Lang.T("Pilih berkas…"), null, delegate { PickKirim(); });
            PopMenu(m, "shelfKirim");
        }

        // Rak file or the whole selection
        void KirimMenu(ContextMenuStrip m, ShelfItem item)
        {
            if (!KirimFeature) return;
            var paths = ShelfDragPaths(item);
            m.Items.Add(paths.Length > 1 ? Lang.F("Kirim {0} berkas ke HP lewat QR", paths.Length) : Lang.T("Kirim ke HP lewat QR"), null, delegate { KirimFiles(paths); });
        }

        // Right click on a clipboard row
        void ClipMenu(ClipItem c, string id)
        {
            var m = new ContextMenuStrip();
            m.Items.Add(Lang.T("Salin"), null, delegate { CopyClip(c); });
            m.Items.Add(c.Pinned ? Lang.T("Lepas sematan") : Lang.T("Sematkan"), null, delegate { TogglePin(c); });
            string send = Lang.T("Kirim ke HP lewat QR");
            if (c.Kind == ClipKind.Files && KirimFeature) m.Items.Add(send, null, delegate { KirimFiles(c.Files); });
            else if (c.Kind == ClipKind.Text)
            {
                bool fits = KirimFits(c.Text.Trim()), secret = ClipGuard.Secret(c.Text);
                var item = new ToolStripMenuItem(secret ? Lang.T("Kirim ke HP lewat QR (isinya kata sandi atau token)") : fits ? send : Lang.T("Kirim ke HP lewat QR (teks terlalu panjang)"), null, delegate { KirimText(c.Text); });
                item.Enabled = fits && !secret;
                m.Items.Add(item);
            }
            PopMenu(m, id);
        }

        // At the pointer or focused item
        void PopMenu(ContextMenuStrip m, string id)
        {
            StyleMenu(m);
            m.Closed += delegate { BeginInvoke(new Action(m.Dispose)); };
            var hit = keyboardMode && focusId == id ? HitById(id) : null;
            MenuGuard.Watch(m);
            m.Show(hit == null ? Control.MousePosition : PointToScreen(new Point((int)((hit.Rect.X + 20) * scale), (int)(hit.Rect.Bottom * scale))));
            if (hit != null && m.Items.Count > 0) m.Items[0].Select();
        }

        // Menu key on the focused item
        bool FocusedMenu()
        {
            var hit = keyboardMode ? HitById(focusId) : null;
            if (hit == null || hit.Menu == null) return false;
            hit.Menu();
            return true;
        }

        partial class PrefsWindow
        {
            // One row beside Terima
            KitRow KirimRow()
            {
                var row = Row(Lang.T("Kirim ke HP lewat QR"), Lang.T("Klik kanan berkas di Rak. Port terbuka paling lama 5 menit, tanpa enkripsi"),
                    Switch("kirimqr", false, on => { island.SetFlag("kirimqr", on); island.KirimOff(); }));
                row.Glyph = IcoKirim;
                return row;
            }
        }
    }
}
