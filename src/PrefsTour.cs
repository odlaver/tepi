using System;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    partial class Island
    {
        partial class PrefsWindow
        {
            // First visit: each step opens the real page, the sidebar shows where it lives
            static readonly string[][] TourSteps =
            {
                new[] { "cat:0", "Umum", "Bahasa, format jam, pembaruan, layanan AI, sambungan HP, serta tugas dan jadwal dari Kulia, Notion, Todoist, atau iCal. Baru pasang? Buka Siapkan suara dan AI di sini." },
                new[] { "cat:1", "Tampilan", "Tema terang atau gelap, kaca atau warna pekat, warna aksen, dan paket tema berisi gambar, sapaan, dan suara." },
                new[] { "cat:2", "Dynamic Island", "Letak island, kapan ia menyingkir, isi saat diam seperti jam, cuaca, atau hitung mundur ujian, kartu Ringkasan, dan urutan tab panel." },
                new[] { "dock", "Dock", "Dock di tepi bawah, pengganti taskbar, tampilan bar atas, widget, dan tombol Windows yang membuka Tepi Start." },
                new[] { "cat:4", "Fitur", "Lirik dan jendela lirik, notifikasi pesan, HUD sistem, rak berkas, agen AI, dikte, dan pengingat sholat, minum, atau mata." },
                new[] { "keys", "Pintasan", "Semua pintasan keyboard Tepi. Klik kolomnya lalu tekan kombinasi baru; kosongkan untuk mematikan." },
                new[] { "access", "Aksesibilitas", "Bacakan toast ke pembaca layar, kurangi gerak, dan mode Senyap." },
                new[] { "search", "Cari pengaturan", "Lupa letaknya? Ketik di kotak cari kiri atas, misalnya lirik, dock, atau pintasan." },
            };

            TourCard tour;
            int tourAt;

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
                if (id != "search")
                {
                    Go(id);
                    side.Selected = SideId(id);
                    side.Invalidate();
                }
                PlaceTour();
                tour.Show(tourAt, TourSteps.Length, Lang.T(TourSteps[tourAt][1]), Lang.T(TourSteps[tourAt][2]));
                Invalidate(new Rectangle(0, 0, (int)(220 * Ui), (int)(64 * Ui)));
            }

            void EndTour()
            {
                if (tour == null) return;
                settings.Set("prefs.tour", true);
                settings.Save();
                Controls.Remove(tour);
                tour.Dispose();
                tour = null;
                Invalidate();
            }

            void PlaceTour()
            {
                if (tour == null) return;
                float s = Ui;
                int w = (int)(400 * s), h = (int)(176 * s), m = (int)(20 * s);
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

                public void Show(int at, int total, string t, string b)
                {
                    count = Lang.F("{0} dari {1}", at + 1, total);
                    title = t;
                    body = b;
                    back.Enabled = at > 0;
                    next.Text = at + 1 >= total ? Lang.T("Selesai") : Lang.T("Lanjut");
                    next.Width = TextRenderer.MeasureText(next.Text, next.Font).Width + (int)(32 * owner.Ui);
                    float s = owner.Ui;
                    int y = Height - (int)(16 * s) - next.Height;
                    next.Location = new Point(Width - (int)(16 * s) - next.Width, y);
                    back.Location = new Point(next.Left - (int)(8 * s) - back.Width, y);
                    skip.Location = new Point((int)(16 * s), y);
                    Visible = true;
                    Invalidate();
                    next.Focus();
                }

                protected override void OnResize(EventArgs e) { base.OnResize(e); if (title.Length > 0) Show(owner.tourAt, TourSteps.Length, title, body); }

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
                        g.DrawString(body, Ink.Text(12.5f), br, new RectangleF(16, 58, w - 32, 64), f);
                }
            }
        }
    }
}
