using System;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    partial class Island
    {
        partial class PrefsWindow
        {
            // Steps: page, group to light, title, text
            static readonly string[][] TourSteps =
            {
                new[] { "mulai", null, "Mulai cepat", "Pilihan yang paling sering diubah ada di halaman ini: yang ditampilkan, tema, kebiasaan, dan susunan siap pakai." },
                new[] { "look", null, "Tema dan warna", "Tema terang atau gelap, gaya kaca, warna aksen, dan paket tema berisi gambar, sapaan, dan suara." },
                new[] { "island", "Island", "Dynamic Island", "Letak island, cara membuka panel, isi saat diam, kartu Ringkasan, dan urutan tab panel. Sakelar Island paling atas: mati berarti hanya Dock, dan notifikasi pindah ke atas Dock." },
                new[] { "dock", "Dock", "Dock", "Nyalakan Dock di sini. Tampilan, perilaku, aplikasi, dan widget-nya masing-masing punya halaman sendiri." },
                new[] { "music", null, "Fitur", "Musik, notifikasi, pengingat, berkas, suara dan AI, akun, dan agen punya halaman masing-masing di daftar kiri. Pilihan tambahan baru muncul setelah sakelarnya dinyalakan." },
                new[] { "files", "Rekam layar", "Halaman di dalam halaman", "Baris berpanah membuka halaman di dalamnya, misalnya Rekam layar. Alt+← atau nama halaman di judul membawa kembali." },
                new[] { "keys", "Utama", "Pintasan utama", "@main" },
                new[] { "keys", "Teks", "Pasang pintasan", "@unset" },
                new[] { "dikte", "Dikte", "Dikte", "@dictate" },
                new[] { "general", null, "Umum", "Bahasa, jam, pembaruan, baterai, serta cadangan dan setel ulang." },
                new[] { "access", null, "Aksesibilitas", "Kurangi gerak, gaya gerak, dan pembacaan toast ke pembaca layar." },
                new[] { "bantuan", "Tur Pengaturan", "Bantuan", "Pemakaian CPU dan memori, cek kesehatan, dan tentang Tepi. Tur ini bisa diulang dari sini kapan saja." },
                new[] { "search", null, "Cari pengaturan", "Lupa letaknya? Ketik di kotak cari kiri atas; tiap hasil menyebut halaman tempat barisnya berada." },
            };

            TourCard tour;
            int tourAt;
            // Lit group's text; scroll once per step
            string tourSpot;
            bool tourScroll;

            bool TourOnSearch { get { return tour != null && TourSteps[tourAt][0] == "search"; } }

            void MaybeTour()
            {
                if (IsDisposed || settings.GetBool("prefs.tour", false)) return;
                StartPrefsTour();
            }

            public void StartPrefsTour()
            {
                if (tour == null)
                {
                    tour = new TourCard(this);
                    Controls.Add(tour);
                }
                tour.BringToFront();
                TourStep(0);
            }

            void TourStep(int i)
            {
                tourAt = Math.Max(0, Math.Min(TourSteps.Length - 1, i));
                string id = TourSteps[tourAt][0];
                tourSpot = TourSteps[tourAt][1];
                tourScroll = true;
                Unlight();
                // Card first: page leaves it room
                TourText(true);
                if (id != "search")
                {
                    Go(id);
                    side.Selected = SideId(id);
                    side.Invalidate();
                }
                Invalidate(new Rectangle(0, 0, (int)(220 * Ui), (int)(64 * Ui)));
            }

            // Card text in the current language
            void TourText(bool focus)
            {
                if (tour == null) return;
                tour.Show(tourAt, TourSteps.Length, Lang.T(TourSteps[tourAt][2]), TourBody(TourSteps[tourAt][3]), focus);
                PlaceTour();
            }

            // Shortcut steps read this install
            string TourBody(string text)
            {
                if (text == "@main")
                    return Lang.F("Navigasi keyboard ({0}): Tab pindah, Enter memilih, Esc keluar. Kapsul cari ({1}): aplikasi, berkas, dan baris Pengaturan dari satu kotak.",
                        TourCombo(KeysHotkey), TourCombo(SpotHotkey));
                if (text == "@unset")
                {
                    int open = 0;
                    HotkeyDef first = null;
                    foreach (int id in KeysText) { var d = HotkeyById(id); if (island.HotkeyText(id).Length == 0 && first == null) first = d; }
                    foreach (var d in Hotkeys) if (island.HotkeyText(d.Id).Length == 0) { open++; if (first == null) first = d; }
                    if (open == 0) return Lang.T("Semua pintasan sudah terpasang. Klik kolomnya lalu tekan kombinasi baru untuk mengganti; Backspace mengosongkan.");
                    return Lang.F("{0} dari {1} pintasan belum terpasang, misalnya {2}. Klik kolomnya lalu tekan kombinasi baru; Backspace mengosongkan.", open, Hotkeys.Length, Lang.T(first.Name));
                }
                if (text == "@dictate")
                {
                    string key = settings.Get("dictate.key", "rctrl") == "ralt" ? Lang.T("Alt kanan") : Lang.T("Ctrl kanan");
                    return Lang.F("Tahan {0}, bicara, lalu lepas; teksnya ditempel di aplikasi yang aktif. Nyalakan dulu di sini.", key);
                }
                return Lang.T(text);
            }

            string TourCombo(int id)
            {
                string combo = island.HotkeyText(id);
                return combo.Length > 0 ? combo : Lang.T("belum terpasang");
            }

            void EndTour()
            {
                if (tour == null) return;
                settings.Set("prefs.tour", true);
                settings.Save();
                Controls.Remove(tour);
                tour.Dispose();
                tour = null;
                tourSpot = null;
                Unlight();
                Invalidate();
                // Offer waited for the tour
                if (IsDisposed || !IsHandleCreated) return;
                if (!settings.GetBool("support.row", false)) Fill(Soft);
                MaybeSupport();
            }

            void Unlight()
            {
                foreach (Control c in content.Controls) { var g = c as KitGroup; if (g != null && g.Lit) { g.Lit = false; g.Invalidate(); } }
            }

            // Ring the step's group, after each build
            void LightTour()
            {
                if (tour == null || tourSpot == null || section != TourSteps[tourAt][0]) return;
                string want = Lang.T(tourSpot);
                int capTop = -1;
                foreach (Control c in content.Controls)
                {
                    var l = c as Label;
                    if (l != null && l.Text == want) { capTop = l.Top; break; }
                }
                KitGroup lit = null;
                foreach (Control c in content.Controls)
                {
                    var g = c as KitGroup;
                    if (g == null) continue;
                    if (capTop >= 0) { if (g.Top > capTop && (lit == null || g.Top < lit.Top)) lit = g; continue; }
                    foreach (Control r in g.Controls)
                    {
                        var row = r as KitRow;
                        if (row != null && row.Title == want) { lit = g; break; }
                    }
                    if (lit != null) break;
                }
                if (lit == null) return;
                lit.Lit = true;
                if (!tourScroll) return;
                tourScroll = false;
                content.AutoScrollPosition = new Point(0, Math.Max(0, lit.Top - content.AutoScrollPosition.Y - (int)(46 * Ui)));
            }

            // Escape ends the tour, not the window
            protected override bool ProcessDialogKey(Keys key)
            {
                if (key == Keys.Escape && tour != null) { EndTour(); return true; }
                return base.ProcessDialogKey(key);
            }

            void PlaceTour()
            {
                if (tour == null) return;
                float s = Ui;
                int w = (int)(400 * s), m = (int)(20 * s);
                int h = (int)((tour.BodyHeight(400 - 32) + 118) * s);
                tour.SetBounds(ClientSize.Width - w - m, ClientSize.Height - h - m, w, h);
            }

            // Floating step card; its buttons take Tab and Enter
            sealed class TourCard : Control
            {
                readonly PrefsWindow owner;
                readonly KitButton skip, back, next;
                readonly Painter p = new Painter();
                string count = "", title = "", body = "";

                public TourCard(PrefsWindow owner)
                {
                    this.owner = owner;
                    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
                    // Buttons are see-through: they show this colour
                    BackColor = KitInk.Group;
                    skip = owner.Button(Lang.T("Lewati"), false, delegate { owner.EndTour(); });
                    back = owner.Button(Lang.T("Kembali"), false, delegate { owner.TourStep(owner.tourAt - 1); });
                    next = owner.Button(Lang.T("Lanjut"), true, delegate
                    {
                        if (owner.tourAt + 1 >= TourSteps.Length) owner.EndTour();
                        else owner.TourStep(owner.tourAt + 1);
                    });
                    Controls.Add(skip);
                    Controls.Add(back);
                    Controls.Add(next);
                }

                public void Show(int at, int total, string t, string b, bool focus)
                {
                    count = Lang.F("{0} dari {1}", at + 1, total);
                    title = t;
                    body = b;
                    AccessibleName = t;
                    AccessibleDescription = count + ". " + b;
                    back.Enabled = at > 0;
                    // Labels follow a language switch
                    foreach (var k in new[] { skip, back })
                    {
                        k.Text = Lang.T(k == skip ? "Lewati" : "Kembali");
                        k.Width = TextRenderer.MeasureText(k.Text, k.Font).Width + (int)(32 * owner.Ui);
                    }
                    next.Text = at + 1 >= total ? Lang.T("Selesai") : Lang.T("Lanjut");
                    next.Width = TextRenderer.MeasureText(next.Text, next.Font).Width + (int)(32 * owner.Ui);
                    PlaceButtons();
                    Visible = true;
                    Invalidate();
                    if (focus) next.Focus();
                }

                // Body height in DIPs at this width
                public float BodyHeight(float w)
                {
                    using (var bmp = new Bitmap(1, 1))
                    using (var g = Graphics.FromImage(bmp))
                        return (float)Math.Ceiling(g.MeasureString(body, Ink.Text(12.5f), (int)w).Height);
                }

                void PlaceButtons()
                {
                    float s = owner.Ui;
                    int y = Height - (int)(16 * s) - next.Height;
                    next.Location = new Point(Width - (int)(16 * s) - next.Width, y);
                    back.Location = new Point(next.Left - (int)(8 * s) - back.Width, y);
                    skip.Location = new Point((int)(16 * s), y);
                }

                protected override void OnResize(EventArgs e) { base.OnResize(e); PlaceButtons(); Invalidate(); }

                protected override void OnPaint(PaintEventArgs e)
                {
                    var g = e.Graphics;
                    float s = owner.Ui;
                    KitInk.Smooth(g);
                    g.Clear(KitInk.Window);
                    BackColor = KitInk.Group;
                    p.G = g;
                    p.T = Ink.Base;
                    using (var path = Ink.Round(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), 12 * s))
                    {
                        using (var b = new SolidBrush(KitInk.Group)) g.FillPath(b, path);
                        using (var pen = new Pen(KitInk.Faint, 1f)) g.DrawPath(pen, path);
                    }
                    g.ScaleTransform(s, s);
                    float w = Width / s;
                    p.Text(count, Ink.Small(11.5f), KitInk.Sub, 16, 22, w - 32, StringAlignment.Near);
                    p.Text(title, Ink.Semi(15f), KitInk.Text, 16, 44, w - 32, StringAlignment.Near);
                    using (var f = new StringFormat { Trimming = StringTrimming.EllipsisWord })
                    using (var br = new SolidBrush(KitInk.Sub))
                        g.DrawString(body, Ink.Text(12.5f), br, new RectangleF(16, 58, w - 32, Height / s - 58 - 58), f);
                }
            }
        }
    }
}
