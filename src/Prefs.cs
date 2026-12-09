using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tepi
{
    // Settings window; every change applies live
    partial class Island
    {
        PrefsWindow prefs;

        void OpenPrefs()
        {
            if (prefs != null && !prefs.IsDisposed) { prefs.Activate(); return; }
            prefs = new PrefsWindow(this);
            prefs.Show();
        }

        void OpenPrefs(string section)
        {
            OpenPrefs();
            prefs.Go(section);
        }

        void SetClock24(bool h24)
        {
            settings.Set("clock.24", h24);
            settings.Save();
            Fmt.H24 = h24;
            clockRoller.Set(Fmt.Clock(DateTime.Now));
            // Cached prayer strings follow at once
            if (prayToday != null)
            {
                for (int i = 0; i < 6; i++) prayHm[i] = Fmt.Hm(prayToday[i]);
                prayTomorrowHm = Fmt.Hm(prayTomorrow);
            }
            Kick();
        }

        // theme: gelap, terang, otomatis
        void SetThemeMode(string mode)
        {
            settings.Set("theme", mode);
            settings.Save();
            ApplyThemeMode();
        }

        bool ThemeLight()
        {
            string mode = settings.Get("theme", "gelap");
            return mode == "terang" || (mode == "otomatis" && !winDark);
        }

        void ApplyThemeMode()
        {
            bool light = ThemeLight();
            if (light == Ink.Light) return;
            Ink.Apply(light);
            ResetFrost();
            if (prefs != null && !prefs.IsDisposed) prefs.Relayout();
            if (chatWin != null && !chatWin.IsDisposed) chatWin.Relayout();
            if (dockWin != null) dockWin.Changed();
            Kick();
        }

        void SetAccentHex(string hex)
        {
            settings.Set("accent", hex);
            settings.Save();
            Ink.SetAccent(hex);
            albumAccentFor = null;
            albumTinted = false;
            AlbumAccent();
            Kick();
        }

        void SetFlag(string key, bool on)
        {
            settings.Set(key, on);
            settings.Save();
            if (key == "dock") ResetFrost();
            else if (key == "notif") notifWatcher.Enabled = NotifOn;
            else if (key == "lyrics.online") { lyrics = null; SyncLyrics(); }
            else if (key == "lyrics.win") { SyncLyricWin(); Kick(); }
            else if (key == "lyrics.latin") { if (lyricWin != null && !lyricWin.IsDisposed) lyricWin.Changed(); Kick(); }
            else if (key == "lyrics.translate") { if (on) MaybeTranslate(lyrics); if (lyricWin != null && !lyricWin.IsDisposed) lyricWin.Changed(); Kick(); }
            else if (key == "shots") ApplyClips();
            else if (key == "clipboard")
            {
                ApplyClips();
                if (on && Array.IndexOf(tabs, PageShelf) < 0) SetLayout("panel.tabs", TabIds(tabs) + ",shelf");
            }
            else if (key == "downloads") ApplyDownloads();
            else if (key == "tidy") ApplyTidy();
            else if (key == "capture.show") { ApplyGlass(); if (dockWin != null) dockWin.Changed(); }
            else if (key == "shelf" || key == "convert") InitShelfDrop();
            else if (key.StartsWith("dockbar.", StringComparison.Ordinal)) ApplyDock();
            else if (key == "screen.corners") ApplyCorners();
            else if (key == "power.follow") FollowPower();
            else if (key == "power.eco") EcoDormant();
            Kick();
        }

        void SetChoice(string key, string value)
        {
            settings.Set(key, value);
            settings.Save();
            if (key == "material") { ApplyGlass(); ResetFrost(); if (dockWin != null) dockWin.Changed(); }
            else if (key == "glass.clarity") { LiquidLook.SetClarity(value); GlassLookChanged(); }
            else if (key == "motion.reduce" || key == "motion.feel") { Anim.Read(settings); Retune(); }
            else if (key == "notif.tint") { AppTint.Mode = value; Kick(); }
            else if (key == "tabs.style") tabSnap = true;
            else if (key == "share.mode") ApplyShare();
            Kick();
        }

        void SetLanguage(string code)
        {
            settings.Set("lang", code);
            settings.Save();
            Lang.Use(code);
            Ink.Epoch++;
            BuildTray();
            if (chatWin != null && !chatWin.IsDisposed) chatWin.Relayout();
            Kick();
        }

        void SetLayout(string key, object value)
        {
            settings.Set(key, value);
            settings.Save();
            LoadLayout();
            ResetFrost();
            Kick();
        }

        // Open the panel while layout is being tuned
        void PreviewLayout(bool on)
        {
            if (on && !expanded) Expand(DefaultPage(false));
            else if (!on && expanded && !pointerOver) { expanded = false; Kick(); }
        }

        void PreviewPage(int pg)
        {
            if (!expanded) Expand(pg);
            else SetPage(pg, false);
        }

        // Corner inset or side height from settings
        void SetPlaceValue(string key, int v)
        {
            settings.Set(key, v);
            settings.Save();
            LoadPlace();
            if (GlassOn) NeedFrost(sh.Target);
            Kick();
        }

        // Random port; Claude's hook URL follows
        void MoveToRandomPort()
        {
            bool claude = HooksInstalled();
            int port = AgentHub.FreePort();
            if (hub != null) hub.Stop();
            settings.Set("agent.port", port);
            settings.Save();
            StartHub();
            if (claude)
            {
                string err = HookSetup.Install(port, settings.Get("agent.token", ""));
                if (err != null) ShowFail(Ink.IcoTerminal, Lang.T("Belum terhubung"), err, true);
            }
            CheckLinks();
            ShowInfo(Ink.IcoTerminal, Lang.F("Port {0}", port), Lang.T("sesi agen baru memakainya"), true);
        }

        static readonly string[][] Accents =
        {
            new[] { "Monokrom", "" }, new[] { "Biru", "#4C8DFF" }, new[] { "Hijau", "#3DD68C" }, new[] { "Kuning", "#FFD24A" },
            new[] { "Oranye", "#FF9F43" }, new[] { "Merah muda", "#FF6B9A" }, new[] { "Ungu", "#A78BFA" }, new[] { "Navy", "#7F8DC6" },
            new[] { "Dari sampul album", AccentAlbum },
        };

        partial class PrefsWindow : KitWindow
        {
            readonly Island island;
            readonly Settings settings;
            readonly Timer preview = new Timer { Interval = 2500 };
            // Opens on General's page list
            string section = "cat:0", beforeSearch = "cat:0";
            readonly TextBox search = new KitText();
            readonly SmoothPanel content = new SmoothPanel();
            KitVeil veil;
            bool builtLight;
            readonly Timer later = new Timer { Interval = 150 };
            const int Instant = 0, Slide = 1, Soft = 2;
            readonly SideList side = new SideList();
            bool building;

            // Sidebar: categories only; pages are listed inside
            static readonly string[][] Categories =
            {
                new[] { "Umum", "\uE713" }, new[] { "Tampilan", "\uE790" }, new[] { "Dynamic Island", "\uE737" },
                new[] { "Dock", "\uE90E" }, new[] { "Fitur", "\uE71D" }, new[] { "Bantuan", "\uE897" },
            };

            // Under each category title on its page list
            static readonly string[] CategoryNotes =
            {
                "Bahasa, jam, layanan AI, HP, dan integrasi", "Tema, warna, dan paket tema", "Letak, perilaku, isi, dan panel island",
                "Bar aplikasi dan widget, atau pengganti taskbar", "Musik, pesan, sistem, rak, agen, dikte, dan pengingat", "Aksesibilitas, pintasan, dan tentang Tepi",
            };

            // Help: a sidebar label over its own pages
            const int HelpCat = 5;

            // Sidebar row for a page or page list
            static string SideId(string id)
            {
                id = ParentOf(id) ?? id;
                int cat = CatOf(id);
                return cat == HelpCat ? "p" + id : "c" + cat;
            }

            static int PageCount(int cat)
            {
                int n = 0;
                foreach (var s in Sections) if (int.Parse(s[3]) == cat) n++;
                return n;
            }

            // "cat:2" is a category's page list
            static int CatOf(string id) { return id.StartsWith("cat:", StringComparison.Ordinal) ? int.Parse(id.Substring(4)) : CategoryOf(id); }

            static int CategoryOf(string id)
            {
                id = ParentOf(id) ?? id;
                foreach (var s in Sections) if (s[0] == id) return int.Parse(s[3]);
                return 0;
            }

            static string FirstIn(int cat)
            {
                foreach (var s in Sections) if (int.Parse(s[3]) == cat) return s[0];
                return "general";
            }

            static readonly string[][] Sections =
            {
                new[] { "general", "Dasar", "\uE713", "0" }, new[] { "siap", "Siapkan suara dan AI", "\uE9D5", "0" }, new[] { "ai", "AI","\uE8F2", "0" }, new[] { "phone", "HP", "\uE8EA", "0" }, new[] { "integrasi", "Integrasi", "\uE71B", "0" },
                new[] { "look", "Tema dan warna", "\uE790", "1" }, new[] { "packs", "Paket tema", "\uE771", "1" },
                new[] { "island", "Letak dan bentuk", "\uE737", "2" }, new[] { "behave", "Perilaku", "\uE8A7", "2" }, new[] { "idle", "Saat diam", "\uE890", "2" }, new[] { "home", "Ringkasan", "\uE80F", "2" }, new[] { "tabs", "Tab panel", "\uE8A9", "2" },
                new[] { "dock", "Dock dan taskbar", "\uE90E", "3" },
                new[] { "music", "Musik", "\uE8D6", "4" }, new[] { "messages", "Pesan", "\uE8BD", "4" }, new[] { "system", "Sistem", "\uE9D9", "4" }, new[] { "files", "Rak dan berkas", "\uE7B8", "4" },
                new[] { "agents", "Agen", "\uE756", "4" }, new[] { "dikte", "Dikte", "\uE720", "4" }, new[] { "remind", "Pengingat", "\uE823", "4" },
                new[] { "access", "Aksesibilitas", "\uE776", "5" }, new[] { "keys", "Pintasan", "\uE765", "5" }, new[] { "about", "Tentang", "\uE946", "5" },
            };

            // One line under each page title
            static readonly Dictionary<string, string> SectionNotes = new Dictionary<string, string>
            {
                { "general", "Bahasa, jam, pembaruan, dan data Tepi" }, { "siap", "Cek dan lengkapi yang dibutuhkan dikte, perintah suara, dan Suruh Tepi" },
                { "ai", "Layanan AI untuk dikte, ringkasan, dan Suruh Tepi" },
                { "phone", "Notifikasi, kode OTP, dan berkas dari HP" }, { "integrasi", "Tugas dan jadwal dari Kulia, Notion, Todoist, dan iCal" },
                { "look", "Tema, material kaca, dan warna aksen" }, { "packs", "Gambar, sapaan, dan suara dari paket tema" },
                { "island", "Di mana island tinggal dan bagaimana ia menempel" }, { "behave", "Kapan island menyingkir dan bagaimana panel terbuka" },
                { "idle", "Isi island saat tidak ada aktivitas" }, { "home", "Kartu yang tampil di Ringkasan dan urutannya" },
                { "tabs", "Tab di panel island dan urutannya" }, { "dock", "Bar aplikasi dan widget, atau pengganti taskbar" },
                { "music", "Lirik dan visualizer" }, { "messages", "Notifikasi pesan dan siapa yang menampilkannya" },
                { "system", "HUD keyboard, perangkat, dan aktivitas sistem" }, { "files", "Rak, ubah format, clipboard, dan screenshot" },
                { "agents", "Claude Code, Codex, dan agent lain" }, { "dikte", "Bicara, lalu teksnya ditempel" },
                { "remind", "Sholat, cuaca, minum, mata, dan peregangan" }, { "access", "Pembaca layar, gerak, dan Senyap" },
                { "keys", "Pintasan keyboard Tepi" }, { "about", "Versi, saran, dan pembuat Tepi" },
            };

            [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);
            [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr hwnd, string app, string idList);

            public PrefsWindow(Island island)
            {
                this.island = island;
                settings = island.settings;
                Text = Lang.T("Pengaturan Tepi");
                StartPosition = FormStartPosition.Manual;
                Icon = island.tray != null ? island.tray.Icon : null;
                preview.Tick += delegate { preview.Stop(); island.PreviewLayout(false); };
                FormClosed += delegate { preview.Stop(); island.PreviewLayout(false); };
                content.AutoScroll = true;
                search.BorderStyle = BorderStyle.None;
                search.TextChanged += delegate
                {
                    if (building) return;
                    bool typing = search.Text.Trim().Length > 0;
                    // Clearing the field returns to where it started
                    if (typing && section != "search") beforeSearch = section;
                    section = typing ? "search" : section == "search" ? beforeSearch : section;
                    Fill();
                };
                search.GotFocus += delegate { Invalidate(new Rectangle(0, 0, (int)(220 * Ui), (int)(60 * Ui))); };
                search.LostFocus += delegate { Invalidate(new Rectangle(0, 0, (int)(220 * Ui), (int)(60 * Ui))); };
                side.Picked += id =>
                {
                    // Help rows are pages; categories open their list
                    if (id[0] == 'p') section = id.Substring(1);
                    else
                    {
                        int cat = int.Parse(id.Substring(1));
                        section = PageCount(cat) == 1 ? FirstIn(cat) : "cat:" + cat;
                    }
                    building = true;
                    search.Text = "";
                    building = false;
                    Fill(Slide);
                };
                later.Tick += delegate { later.Stop(); if (!IsDisposed && IsHandleCreated) Fill(Soft); };
                FormClosed += delegate { later.Stop(); later.Dispose(); };
                Controls.Add(search);
                Controls.Add(side);
                Controls.Add(content);
            }

            protected override void OnShown(EventArgs e)
            {
                base.OnShown(e);
                BeginInvoke(new Action(delegate { island.OfferWhatsNew(this); MaybeTour(); MaybeSupport(); }));
            }

            // Back from Windows settings: recheck
            protected override void OnActivated(EventArgs e)
            {
                base.OnActivated(e);
                if (section == "siap" && IsHandleCreated && SiapSig() != siapSig) Rebuild();
            }

            public void Go(string id)
            {
                section = id;
                building = true;
                search.Text = "";
                building = false;
                if (IsHandleCreated) { Fill(Slide); side.RevealSelected(); }
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                var area = Screen.FromHandle(Handle).WorkingArea;
                // Tall enough that the whole sidebar shows
                int chromeW = Width - ClientSize.Width, chromeH = Height - ClientSize.Height;
                float wantH = 700;
                Size = new Size((int)Math.Min(980 * Ui + chromeW, area.Width - 40), (int)Math.Min(wantH * Ui + chromeH, area.Height - 40));
                MinimumSize = new Size((int)(640 * Ui), (int)(420 * Ui));
                Location = new Point(area.X + (area.Width - Width) / 2, area.Y + (area.Height - Height) / 2);
                Relayout();
            }

            protected override void OnResize(EventArgs e) { base.OnResize(e); if (IsHandleCreated) { Place(); Fill(); } }

            public override void Relayout()
            {
                BackColor = KitInk.Window;
                Native.DarkFrame(Handle, !Ink.Light);
                // Scrollbar follows the theme
                try { SetWindowTheme(content.Handle, Ink.Light ? "Explorer" : "DarkMode_Explorer", null); } catch (Exception) { }
                Text = Lang.T("Pengaturan Tepi");
                side.Items = new List<string[]>();
                for (int i = 0; i < Categories.Length; i++)
                {
                    if (i != HelpCat) { side.Items.Add(new[] { "c" + i, Lang.T(Categories[i][0]), Categories[i][1], "0" }); continue; }
                    foreach (var s in Sections) if (int.Parse(s[3]) == i) side.Items.Add(new[] { "p" + s[0], Lang.T(s[1]), s[2], "1" });
                }
                side.Headers = new[] { "", Lang.T(Categories[HelpCat][0]) };
                side.Selected = SideId(section);
                bool restyled = builtLight != Ink.Light;
                search.Font = UiFont(13f);
                search.BackColor = KitInk.Line;
                search.ForeColor = KitInk.Text;
                // Hint stays while focused
                SendMessage(search.Handle, 0x1501, (IntPtr)1, Lang.T("Cari pengaturan"));
                TourText(false);
                Place();
                // A toggle's own motion plays out before the page is rebuilt
                later.Stop();
                if (restyled || content.Controls.Count == 0 || !Visible || Anim.Reduced) Fill(Soft);
                else later.Start();
                Invalidate(true);
            }

            void Place()
            {
                float s = Ui;
                int sideW = (int)(220 * s);
                // Text centred on the well, by its real height
                int h = search.PreferredHeight;
                search.SetBounds((int)(40 * s), (int)Math.Round(SearchWell().Y + SearchWell().Height / 2 - h / 2f + 1 * s), sideW - (int)(62 * s), h);
                side.SetBounds(0, (int)(58 * s), sideW, ClientSize.Height - (int)(58 * s));
                content.SetBounds(sideW, 0, Math.Max(10, ClientSize.Width - sideW), ClientSize.Height);
                content.BackColor = KitInk.Window;
                side.Invalidate();
                PlaceTour();
            }

            RectangleF SearchWell() { return new RectangleF(12 * Ui, 16 * Ui, 220 * Ui - 24 * Ui, 32 * Ui); }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                e.Graphics.Clear(KitInk.Window);
                int sideW = (int)(220 * Ui);
                using (var b = new SolidBrush(KitInk.Side)) e.Graphics.FillRectangle(b, 0, 0, sideW, ClientSize.Height);
                // Search field: a rounded well
                var r = SearchWell();
                KitInk.Smooth(e.Graphics);
                using (var path = Ink.Round(r, 10 * Ui))
                {
                    using (var b = new SolidBrush(KitInk.Line)) e.Graphics.FillPath(b, path);
                    if (search.Focused) using (var pen = new Pen(KitInk.Sub, 1.2f)) e.Graphics.DrawPath(pen, path);
                    // Tour points at the search field
                    if (TourOnSearch) using (var pen = new Pen(KitInk.Accent, 2f * Ui)) e.Graphics.DrawPath(pen, path);
                }
                // Magnifier leads the field
                using (var icons = new Font(Ink.IconFamily, 13f * Ui, GraphicsUnit.Pixel))
                    KitInk.Draw(e.Graphics, "\uE721", icons, KitInk.Sub, new RectangleF(r.X + 5 * Ui, r.Y, 24 * Ui, r.Height), ContentAlignment.MiddleCenter);
            }

            // Page builder: title, then groups of rows

            float y;
            int rowW;

            void Fill(int mode = Instant)
            {
                if (!IsHandleCreated) return;
                var keep = content.AutoScrollPosition;
                KitVeil cover = null;
                if (mode != Instant && content.Controls.Count > 0) cover = KitVeil.Begin(content, veil);
                else if (veil != null) veil.Finish();
                veil = cover;
                builtLight = Ink.Light;
                building = true;
                content.SuspendLayout();
                var old = new List<Control>();
                foreach (Control c in content.Controls) old.Add(c);
                content.Controls.Clear();
                foreach (var c in old) c.Dispose();
                content.AutoScrollPosition = Point.Empty;
                // Outer width: the old page's scrollbar must not narrow rows
                rowW = content.Width - (int)(56 * Ui) - SystemInformation.VerticalScrollBarWidth;
                y = 22 * Ui;
                if (section == "search")
                {
                    string q = search.Text.Trim();
                    Heading(Lang.F("Hasil untuk \"{0}\"", q));
                    int found = 0;
                    foreach (var id in SearchPages())
                    {
                        var rows = new List<KitRow>();
                        Build(id, rows, false);
                        var hits = rows.FindAll(r => r.Title.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0 || r.Detail.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0);
                        foreach (var r in rows) if (!hits.Contains(r)) r.Dispose();
                        if (hits.Count == 0) continue;
                        found += hits.Count;
                        Caption(PlaceName(id));
                        Group(hits);
                    }
                    if (found == 0) Caption(Lang.T("Tidak ada yang cocok"));
                }
                else
                {
                    // Help has no page list
                    if (section == "cat:" + HelpCat) section = FirstIn(HelpCat);
                    int cat = CatOf(section);
                    side.Selected = SideId(section);
                    side.Invalidate();
                    if (section.StartsWith("cat:", StringComparison.Ordinal)) { Head(cat, null); Offer(); PageList(cat); }
                    else
                    {
                        Head(cat, section);
                        Offer();
                        Build(section, new List<KitRow>(), true);
                    }
                }
                // Room under the group, or tour card
                int room = tour != null ? tour.Height + (int)(40 * Ui) : (int)(16 * Ui);
                var spacer = new Panel { Location = new Point(0, (int)y), Size = new Size(1, room), BackColor = KitInk.Window };
                content.Controls.Add(spacer);
                content.ResumeLayout();
                if (mode == Soft) content.AutoScrollPosition = new Point(-keep.X, -keep.Y);
                LightTour();
                building = false;
                if (cover != null) cover.Play(mode == Slide ? 0.3f : 0.18f, mode == Slide ? 12 * Ui : 0);
            }

            SupportWindow support;

            // Asked once, in its own window
            void MaybeSupport()
            {
                if (IsDisposed || !Visible || tour != null || OwnedForms.Length > 0 || settings.GetBool("support.asked", false)) return;
                settings.Set("support.asked", true);
                settings.Save();
                ShowSupport(false);
            }

            void ShowSupport(bool code)
            {
                if (support != null && !support.IsDisposed) support.Close();
                support = new SupportWindow(code);
                support.Accepted += HideOffer;
                support.Show(this);
            }

            void HideOffer()
            {
                if (settings.GetBool("support.row", false)) return;
                settings.Set("support.row", true);
                settings.Save();
                Rebuild();
            }

            // Row stays until answered from the row or accepted
            void Offer()
            {
                if (tour != null || settings.GetBool("support.row", false)) return;
                Action<bool> answer = yes =>
                {
                    HideOffer();
                    if (yes) ShowSupport(true);
                };
                Group(new List<KitRow> { Row(Lang.T("Mau dukung pembuat Tepi?"), Lang.T("Tepi gratis. Dukungan lewat QRIS."),
                    Pair(Button(Lang.T("Nanti saja"), false, delegate { answer(false); }), Button(Lang.T("Mau"), true, delegate { answer(true); }))) });
            }

            // Blank a Label draws before its first letter
            static int LabelPad(Label l)
            {
                var size = l.PreferredSize;
                if (size.Width <= 0 || size.Height <= 0) return 0;
                using (var bmp = new Bitmap(size.Width, size.Height))
                {
                    l.Size = size;
                    l.DrawToBitmap(bmp, new Rectangle(Point.Empty, size));
                    var back = l.BackColor;
                    for (int x = 0; x < size.Width; x++)
                        for (int y = 0; y < size.Height; y++)
                        {
                            var c = bmp.GetPixel(x, y);
                            if (Math.Abs(c.R - back.R) + Math.Abs(c.G - back.G) + Math.Abs(c.B - back.B) > 90) return x;
                        }
                }
                return 0;
            }

            void Heading(string text)
            {
                var l = new Label { Text = text, Font = UiFont(24f), ForeColor = KitInk.Text, BackColor = KitInk.Window, AutoSize = true };
                // Ink on the group's edge
                l.Location = new Point((int)(28 * Ui) - LabelPad(l), (int)y);
                content.Controls.Add(l);
                y += 52 * Ui;
            }

            // Head: the category, or "Category > Page" with a way back
            void Head(int cat, string page)
            {
                string note = null;
                string[] sec = null;
                foreach (var s in Sections) if (s[0] == page) sec = s;
                if (page != null) SectionNotes.TryGetValue(page, out note);
                if (page == "keys") note = KeysHint;
                // Sub page: its parent is the crumb
                var sub = SubPage(page);
                if (sub != null) { sec = sub; note = sub[4]; }
                bool crumb = sub != null || (sec != null && PageCount(cat) > 1 && cat != HelpCat);
                var head = new PageHeader
                {
                    Glyph = sec != null ? sec[2][0] : Categories[cat][1][0],
                    Title = sec != null ? Lang.T(sec[1]) : Lang.T(Categories[cat][0]),
                    Crumb = crumb ? (sub != null ? PageName(sub[3]) : Lang.T(Categories[cat][0])) : null,
                    Note = note != null ? Lang.T(note) : Lang.T(CategoryNotes[cat]),
                };
                head.AccessibleName = crumb ? head.Crumb + ", " + head.Title : head.Title;
                head.AccessibleDescription = head.Note;
                head.Back += delegate { GoUp(); };
                head.SetBounds((int)(28 * Ui), (int)y, rowW, (int)(60 * Ui));
                content.Controls.Add(head);
                tabFocus["head"] = head;
                y += 78 * Ui;
            }

            // A category's pages: one row each, chevron right
            void PageList(int cat)
            {
                var rows = new List<KitRow>();
                foreach (var s in Sections)
                {
                    if (int.Parse(s[3]) != cat) continue;
                    string id = s[0], note;
                    SectionNotes.TryGetValue(id, out note);
                    var row = new NavRow { Title = Lang.T(s[1]), Detail = note != null ? Lang.T(note) : "", Glyph = s[2][0], Height = (int)(64 * Ui) };
                    row.AccessibleName = row.Title;
                    row.AccessibleDescription = row.Detail;
                    row.AccessibleRole = AccessibleRole.Link;
                    row.Open += delegate { Open(id); };
                    rows.Add(row);
                }
                Group(rows);
            }

            // Into a page; keyboard lands on its head
            void Open(string id)
            {
                bool keys = !KitInk.ByMouse;
                section = id;
                Fill(Slide);
                Control head;
                if (keys && tabFocus.TryGetValue("head", out head)) head.Focus();
            }

            // From a page back to its category's list
            void GoUp()
            {
                if (section.StartsWith("cat:", StringComparison.Ordinal) || section == "search") return;
                string parent = ParentOf(section);
                if (parent != null) { section = parent; Fill(Slide); return; }
                int cat = CatOf(section);
                if (PageCount(cat) < 2 || cat == HelpCat) return;
                string from = PageName(section);
                section = "cat:" + cat;
                Fill(Slide);
                // Back on the row it came from
                foreach (Control c in content.Controls)
                    foreach (Control r in c.Controls)
                    {
                        var nav = r as NavRow;
                        if (nav != null && nav.AccessibleName == from) { nav.Focus(); return; }
                    }
            }

            static string PageName(string id)
            {
                foreach (var s in Sections) if (s[0] == id) return Lang.T(s[1]);
                return "";
            }

            protected override bool ProcessCmdKey(ref Message msg, Keys keys)
            {
                if (keys == (Keys.Alt | Keys.Left)) { GoUp(); return true; }
                return base.ProcessCmdKey(ref msg, keys);
            }

            // Page head; a breadcrumb's first part leads back
            class PageHeader : KitControl
            {
                public char Glyph;
                public string Title = "", Note = "", Crumb;
                public event Action Back;
                RectangleF parentAt;
                bool overParent;
                readonly Glide over = new Glide(0.07f);
                readonly Func<float, bool> step;

                public PageHeader() { TabStop = false; step = Step; }

                bool Step(float dt)
                {
                    if (IsDisposed) return false;
                    bool more = over.Step(dt);
                    Invalidate();
                    return more;
                }

                void Fade()
                {
                    over.Target = overParent ? 1 : 0;
                    if (Anim.Reduced) { over.Snap(over.Target); Invalidate(); }
                    else KitMotion.Run(step);
                }

                // Focusable only when there is a way back
                protected override void OnCreateControl() { base.OnCreateControl(); TabStop = Crumb != null; }

                protected override void OnMouseMove(MouseEventArgs e)
                {
                    base.OnMouseMove(e);
                    bool inside = Crumb != null && parentAt.Contains(e.Location);
                    if (inside == overParent) return;
                    overParent = inside;
                    Cursor = inside ? Cursors.Hand : Cursors.Default;
                    Fade();
                }

                protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); overParent = false; Fade(); }
                protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (e.Button == MouseButtons.Left && overParent) Fire(); }
                protected override bool IsInputKey(Keys k) { return k == Keys.Enter || k == Keys.Space || base.IsInputKey(k); }

                protected override void OnKeyDown(KeyEventArgs e)
                {
                    base.OnKeyDown(e);
                    if (Crumb == null || (e.KeyCode != Keys.Enter && e.KeyCode != Keys.Space)) return;
                    e.Handled = true;
                    Fire();
                }

                void Fire() { var h = Back; if (h != null) h(); }

                protected override void OnPaint(PaintEventArgs e)
                {
                    var g = e.Graphics;
                    KitInk.Smooth(g);
                    g.Clear(KitInk.Under(this));
                    float s = Ui;
                    // The page's mark, in the accent
                    var tile = new RectangleF(0, 4 * s, 52 * s, 52 * s);
                    Fill(g, tile, 15 * s, KitInk.Group);
                    using (var icons = new Font(Ink.IconFamily, 22f * s, GraphicsUnit.Pixel)) KitInk.Draw(g, Ink.Str(Glyph), icons, KitInk.Accent, tile, ContentAlignment.MiddleCenter);
                    float px = 24f;
                    // Long crumb and title: shrink to fit
                    if (Crumb != null)
                        using (var big = new Font(Ink.MenuFamily, 24f * s, GraphicsUnit.Pixel))
                        {
                            var flags = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
                            float words = TextRenderer.MeasureText(g, Crumb, big, Size.Empty, flags).Width + TextRenderer.MeasureText(g, Title, big, Size.Empty, flags).Width;
                            // GDI+ draws wider than GDI measures
                            float room = (Width - 68 * s - 40 * s) / 1.12f;
                            if (words > room) px = Math.Max(16f, 24f * room / words);
                        }
                    using (var tf = new Font(Ink.MenuFamily, px * s, GraphicsUnit.Pixel))
                    {
                        float x = 68 * s;
                        var line = new RectangleF(x, 2 * s, Width - x, 32 * s);
                        if (Crumb != null)
                        {
                            // Category in grey, then the page in full ink
                            int pw = TextRenderer.MeasureText(g, Crumb, tf, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width;
                            parentAt = new RectangleF(x - 6 * s, line.Y, pw + 10 * s, line.Height);
                            if (over.Value > 0.01f) Fill(g, parentAt, 8 * s, Ink.A(KitInk.Hover, over.Value));
                            KitInk.Draw(g, Crumb, tf, Ink.Mix(KitInk.Sub, KitInk.Text, over.Value), new RectangleF(x - 2 * s, line.Y, pw + 4 * s, line.Height), ContentAlignment.MiddleLeft);
                            x += pw + 6 * s;
                            using (var icons = new Font(Ink.IconFamily, 14f * s, GraphicsUnit.Pixel)) KitInk.Draw(g, "\uE76C", icons, KitInk.Sub, new RectangleF(x, line.Y, 20 * s, line.Height), ContentAlignment.MiddleCenter);
                            x += 26 * s;
                            Ring(g, parentAt, 8 * s);
                        }
                        KitInk.Draw(g, Title, tf, KitInk.Text, new RectangleF(x - 2 * s, line.Y, Width - x, line.Height), ContentAlignment.MiddleLeft);
                    }
                    using (var nf = new Font(Ink.MenuFamily, 13f * s, GraphicsUnit.Pixel)) KitInk.Draw(g, Note, nf, KitInk.Sub, new RectangleF(68 * s, 34 * s, Width - 68 * s, 22 * s), ContentAlignment.MiddleLeft);
                }
            }

            // Tepi 2.0 big, build digits tiny
            KitRow VersionRow(Control field)
            {
                var r = Row("Tepi " + AppVersion, Lang.T("Dynamic island untuk Windows · MIT"), field);
                string[] ver = AppVersion.Split('.');
                if (ver.Length > 2) { r.Title = "Tepi " + ver[0] + "." + ver[1]; r.Suffix = "." + string.Join(".", ver, 2, ver.Length - 2); }
                return r;
            }

            void Caption(string text)
            {
                var l = new Label { Text = text, Font = UiFont(12f), ForeColor = KitInk.Sub, BackColor = KitInk.Window, AutoSize = true };
                // Ink lines up with the row icons
                l.Location = new Point((int)(42 * Ui) - LabelPad(l), (int)y);
                content.Controls.Add(l);
                y += 24 * Ui;
            }

            // Rows into one rounded group
            void Group(List<KitRow> rows)
            {
                if (rows.Count == 0) return;
                var g = new KitGroup { Left = (int)(28 * Ui), Top = (int)y, Width = rowW };
                int top = 0;
                foreach (var r in rows)
                {
                    r.Width = rowW;
                    r.Top = top;
                    r.Left = 0;
                    PlaceField(r);
                    g.Controls.Add(r);
                    top += r.Height;
                }
                g.Height = top;
                content.Controls.Add(g);
                y += top + 22 * Ui;
            }

            void PlaceField(KitRow r)
            {
                if (r.Field == null) return;
                r.Field.Left = r.Width - r.Field.Width - (int)(16 * Ui);
                r.Field.Top = (r.Height - r.Field.Height) / 2;
                if (!r.Controls.Contains(r.Field)) r.Controls.Add(r.Field);
            }

            // Row icons by source title
            static readonly string[][] RowGlyphs =
            {
                new[] { "Bahasa", "\uE774" }, new[] { "Mulai bersama Windows", "\uE7E8" }, new[] { "Cek versi baru", "\uE72C" },
                new[] { "Folder data", "\uE8B7" }, new[] { "Folder paket", "\uE8B7" }, new[] { "Tema", "\uE706" }, new[] { "Material", "\uE81E" },
                new[] { "Aksen", "\uE790" }, new[] { "Paket", "\uE7B8" }, new[] { "Suara sapaan paket tema", "\uE767" },
                new[] { "Mode", "\uE8A0" }, new[] { "Notifikasi saat mini", "\uEA8F" }, new[] { "Mata", "\uE890" }, new[] { "Ikuti kursor", "\uE7C9" }, new[] { "Saat diam", "\uE890" }, new[] { "Buka panel", "\uE8A7" }, new[] { "Jeda buka", "\uE916" },
                new[] { "Menempel di tepi atas", "\uE840" }, new[] { "Menempel di tepi layar", "\uE840" }, new[] { "Sisakan ruang di tepi atas", "\uE73F" },
                new[] { "Dock", "\uE90E" }, new[] { "Sisakan ruang untuk dock", "\uE73F" }, new[] { "Perbesar ikon", "\uE71E" }, new[] { "Ganti taskbar Windows", "\uE90E" },
                new[] { "Letak", "\uE759" }, new[] { "Geser", "\uE759" }, new[] { "Jarak dari pojok", "\uE759" }, new[] { "Tinggi", "\uE759" }, new[] { "Urutan kartu", "\uE8CB" }, new[] { "Garis cahaya", "\uE781" }, new[] { "Posisi", "\uE759" }, new[] { "Lebar panel", "\uE740" }, new[] { "Layar", "\uE7F4" },
                new[] { "Gaya tab", "\uECA5" }, new[] { "Dibuka di", "\uE8A7" }, new[] { "Pindah tab", "\uE8A9" },
                new[] { "Lirik di island", "\uE8D6" }, new[] { "Cari lirik online", "\uE721" }, new[] { "Visualizer", "\uE9E9" }, new[] { "Lagu favorit", "\uE734" },
                new[] { "Notifikasi pesan", "\uE8BD" }, new[] { "Tampilkan isi pesan", "\uE8BD" }, new[] { "Caps Lock", "\uE765" }, new[] { "Ingatkan cabut charger", "\uE83E" }, new[] { "Cuaca dan hujan", "\uE753" }, new[] { "Mode rapat", "\uE720" },
                new[] { "Num Lock, Scroll Lock", "\uE765" }, new[] { "Bahasa input", "\uE765" }, new[] { "Kelas yang berlangsung", "\uE7BE" },
                new[] { "Progres unduhan", "\uE896" }, new[] { "Riwayat clipboard", "\uE77F" }, new[] { "Flashdisk", "\uE88E" },
                new[] { "Preview screenshot", "\uE91B" }, new[] { "Rak berkas", "\uE7B8" }, new[] { "Istirahat fokus", "\uE916" }, new[] { "Tahan notifikasi saat fokus", "\uE7E7" },
                new[] { "Claude Code", "\uE756" }, new[] { "Kuota agent", "\uEC4A" }, new[] { "Menahan izin", "\uE72E" },
                new[] { "Kulia", "\uE7BE" }, new[] { "Tugas dan jadwal", "\uE787" }, new[] { "Kolom tanggal", "\uE787" }, new[] { "Kolom selesai", "\uE73E" },
                new[] { "Belum ada database", "\uE8F1" }, new[] { "Pengingat sholat", "\uE708" }, new[] { "Sholat", "\uE708" }, new[] { "Suara adzan", "\uE767" }, new[] { "Suara sebelum waktu", "\uE767" }, new[] { "Suara minum", "\uE767" }, new[] { "Suara istirahat mata", "\uE767" }, new[] { "Suara peregangan", "\uE767" }, new[] { "Tambah ibadah", "\uE710" }, new[] { "Nama", "\uE8AC" }, new[] { "Jam", "\uE823" }, new[] { "Hari", "\uE787" }, new[] { "Kota", "\uE707" }, new[] { "Ingatkan sebelum", "\uEA8F" },
                new[] { "Minum air", "\uEB42" }, new[] { "Selang minum", "\uE916" }, new[] { "Target harian", "\uE73E" },
                new[] { "Istirahat mata 20-20-20", "\uE890" }, new[] { "Peregangan", "\uE805" }, new[] { "Selang peregangan", "\uE916" },
                new[] { "Tampil di rekaman layar", "\uE7F4" }, new[] { "Umumkan ke pembaca layar", "\uE7F5" }, new[] { "Kurangi gerak", "\uE7AD" }, new[] { "Gerak", "\uE7AD" },
                new[] { "Senyap", "\uE708" }, new[] { "Pembaruan", "\uE72C" }, new[] { "Layanan luar", "\uE774" }, new[] { "Traktir Tepi kopi", "\uEC32" }, new[] { "Mau dukung pembuat Tepi?", "\uEC32" },
                new[] { "Ringkasan", "\uE80F" }, new[] { "Musik", "\uE8D6" }, new[] { "Agen", "\uE756" }, new[] { "Kuliah", "\uE7BE" },
                new[] { "Pesan", "\uE8BD" }, new[] { "Rak", "\uE7B8" }, new[] { "Kontrol", "\uE9E9" }, new[] { "Pengingat", "\uEA8F" },
                new[] { "HP", "\uE8EA" }, new[] { "Ubah", "\uE8AB" }, new[] { "Ubah format", "\uE8AB" },
                new[] { "Hubungkan HP", "\uE8EA" }, new[] { "Notifikasi HP", "\uE8BD" }, new[] { "Kode OTP", "\uE8D7" },
                new[] { "Notion", "\uE8F1" }, new[] { "Todoist", "\uE73E" }, new[] { "Kalender iCal", "\uE787" },
                new[] { "Sembunyikan island", "\uED1A" }, new[] { "Navigasi keyboard", "\uE765" }, new[] { "Mini", "\uE898" }, new[] { "Mikrofon", "\uE720" },
                new[] { "Catatan kilat", "\uE70B" }, new[] { "Cermin kamera", "\uE714" }, new[] { "Jeda dan lanjut", "\uE769" }, new[] { "Ulang dari awal", "\uE72C" },
                new[] { "Mundur 5 detik", "\uE76B" }, new[] { "Maju 5 detik", "\uE76C" }, new[] { "Lebih cepat", "\uE710" }, new[] { "Lebih lambat", "\uE738" },
                new[] { "Buka jendela teleprompter", "\uE8A7" }, new[] { "Hentikan", "\uE71A" }, new[] { "Pintasan bawaan", "\uE765" }, new[] { "Tambah aplikasi", "\uE710" }, new[] { "Format jam", "\uE823" }, new[] { "Pakai warna sendiri", "\uE790" }, new[] { "Simpan jadi paket", "\uE74E" }, new[] { "Pembuat paket", "\uE774" }, new[] { "Pindai dari HP", "\uED14" }, new[] { "Aplikasi chat tambahan", "\uE8BD" }, new[] { "Pengirim prioritas", "\uE77B" }, new[] { "Senyap ikut Windows", "\uE708" }, new[] { "Suara", "\uE767" }, new[] { "Simpan isi rak", "\uE74E" }, new[] { "Kosongkan rak otomatis", "\uE916" }, new[] { "Ambil warna", "\uE790" }, new[] { "Ekspor pengaturan", "\uEDE1" }, new[] { "Dikte", "\uE720" }, new[] { "Dengarkan terus", "\uE720" }, new[] { "Wajib sebut Tepi", "\uE765" }, new[] { "Peredam gema", "\uE767" },new[] { "Tombol dikte", "\uE765" }, new[] { "Bahasa ucapan", "\uE774" }, new[] { "Mesin dikte", "\uE720" }, new[] { "Key Groq", "\uE8D7" }, new[] { "Buat key Groq", "\uE774" }, new[] { "Model offline", "\uE896" }, new[] { "Siap dipakai", "\uE73E" }, new[] { "Mengunduh", "\uE896" }, new[] { "Unduh model", "\uE896" }, new[] { "Kamus dan snippet", "\uE70B" }, new[] { "Buang kata pengisi", "\uE74D" }, new[] { "Perintah baris baru", "\uE751" }, new[] { "Gaya per aplikasi", "\uE71D" }, new[] { "Kecilkan musik", "\uE8D6" }, new[] { "Tempel dikte terakhir", "\uE77F" }, new[] { "Rekam rapat", "\uE7C8" }, new[] { "Ringkasan dan to-do", "\uE8A5" }, new[] { "Folder transkrip", "\uE8B7" }, new[] { "Apa yang baru", "\uE789" }, new[] { "Tur Tepi", "\uE7C1" }, new[] { "GitHub", "\uE943" }, new[] { "Kirim saran", "\uED15" }, new[] { "Bicara", "\uE720" }, new[] { "Suruh Tepi", "\uE765" }, new[] { "Instagram", "\uE722" }, new[] { "LinkedIn", "\uE716" }, new[] { "Impor pengaturan", "\uE8B5" }, new[] { "Setel ulang pengaturan", "\uE72C" },
                new[] { "Banner pesan", "\uE8BD" }, new[] { "Banner Windows masih nyala", "\uE7BA" }, new[] { "Tepi penerima utama", "\uEA8F" }, new[] { "Mode berbagi layar", "\uE7F4" }, new[] { "Isi kiri", "\uE8A0" }, new[] { "Isi kanan", "\uE8A0" },
                new[] { "Rapikan Downloads", "\uE8B7" }, new[] { "Susunan folder", "\uE8B7" }, new[] { "Tawarkan saat", "\uEA8F" }, new[] { "Rapikan sekarang", "\uE8B7" }, new[] { "Urungkan rapikan terakhir", "\uE7A7" },
                new[] { "Layanan teks", "\uE8F2" }, new[] { "Mesin suara", "\uE720" }, new[] { "Yang dikirim", "\uE72E" }, new[] { "Perbaiki teks terpilih", "\uE8AC" }, new[] { "Terjemahkan teks terpilih", "\uE8C1" },
            };

            static char GlyphFor(string title)
            {
                foreach (var g in RowGlyphs)
                    if (Lang.T(g[0]) == title || g[0] == title) return g[1][0];
                if (title.StartsWith("Tepi")) return KitRow.MarkGlyph;
                return '\uE713';
            }

            KitRow Row(string title, string detail, Control field)
            {
                var r = new KitRow { Title = title, Detail = detail ?? "", Field = field, Height = (int)((string.IsNullOrEmpty(detail) ? 52 : 62) * Ui), Glyph = GlyphFor(title) };
                if (field != null)
                {
                    field.AccessibleName = title;
                    if (!string.IsNullOrEmpty(detail)) field.AccessibleDescription = detail;
                }
                return r;
            }

            // Controls with settings plumbing

            KitSwitch Switch(string key, bool fallback, Action<bool> after)
            {
                var s = new KitSwitch { Checked = settings.GetBool(key, fallback), Size = new Size((int)(46 * Ui), (int)(26 * Ui)) };
                s.CheckedChanged += delegate { if (building) return; if (after != null) after(s.Checked); else island.SetFlag(key, s.Checked); };
                return s;
            }

            KitSegmented Seg(string[] items, int selected, Action<int> changed)
            {
                float w = 0;
                using (var f = UiFont(12.5f)) foreach (var it in items) w = Math.Max(w, TextRenderer.MeasureText(it, f).Width);
                var c = new KitSegmented { Items = items, Size = new Size((int)((w + 30 * Ui) * items.Length), (int)(30 * Ui)) };
                c.Selected = selected;
                c.Changed += i => { if (!building) changed(i); };
                return c;
            }

            KitSlider Slider(int min, int max, int step, int value, Func<int, string> fmt, Action<int> changed)
            {
                var c = new KitSlider { Minimum = min, Maximum = max, Step = step, Value = Math.Max(min, Math.Min(max, value)), Format = fmt, ShowValue = true, Size = new Size((int)(270 * Ui), (int)(30 * Ui)) };
                c.Changed += v => { if (!building) { changed(v); content.Invalidate(true); } };
                return c;
            }

            KitPopup Popup(string[] items, int selected, Action<int> changed)
            {
                var c = new KitPopup { Items = items, Font = UiFont(12.5f) };
                c.Selected = selected;
                float w = 0;
                using (var f = UiFont(12.5f)) foreach (var it in items) w = Math.Max(w, TextRenderer.MeasureText(it + "  ▾", f).Width);
                c.Size = new Size((int)Math.Min(260 * Ui, w + 30 * Ui), (int)(30 * Ui));
                c.Changed += i => { if (!building) changed(i); };
                return c;
            }

            // YouTube link opened by "lagu biasa" or "lagu favoritku"
            KitRow FavRow()
            {
                string detail = Lang.T("Ucapkan \"lagu biasa\" atau \"lagu favoritku\", Tepi memutar tautan YouTube ini");
                var f = new KitField(Ui, false, "https://youtube.com/…", 500);
                f.Size = new Size((int)(300 * Ui), (int)(30 * Ui));
                f.Box.Text = settings.Get("fav.music", "");
                var row = Row(Lang.T("Lagu favorit"), detail, f);
                var back = new System.Windows.Forms.Timer { Interval = 2500 };
                back.Tick += delegate { back.Stop(); row.Detail = detail; row.Invalidate(); };
                f.Disposed += delegate { back.Dispose(); };
                Action save = delegate
                {
                    string text = f.Box.Text.Trim();
                    if (text == settings.Get("fav.music", "")) return;
                    bool ok = text.Length == 0 || Island.FavUrl(text) != null;
                    if (ok) { settings.Set("fav.music", text); settings.Save(); }
                    row.Detail = ok ? Lang.T("Tersimpan") : Lang.T("Tautan harus dari YouTube");
                    row.Invalidate();
                    back.Stop();
                    back.Start();
                };
                f.Submit = save;
                f.Box.LostFocus += delegate { save(); };
                return row;
            }

            // Comma list saved on Enter or leaving the box
            // Row says Tersimpan for a moment after a save
            KitRow ListRow(string title, string detail, string key, string cue)
            {
                var f = new KitField(Ui, false, cue, 300);
                f.Box.Text = settings.Get(key, "");
                var row = Row(title, detail, f);
                var back = new System.Windows.Forms.Timer { Interval = 2500 };
                back.Tick += delegate { back.Stop(); row.Detail = detail; row.Invalidate(); };
                f.Disposed += delegate { back.Dispose(); };
                Action save = delegate
                {
                    string clean = string.Join(", ", CommaList(f.Box.Text));
                    if (clean == settings.Get(key, "")) return;
                    settings.Set(key, clean);
                    settings.Save();
                    island.ApplyNotifLists();
                    row.Detail = Lang.T("Tersimpan");
                    row.Invalidate();
                    back.Stop();
                    back.Start();
                };
                f.Submit = save;
                f.Box.LostFocus += delegate { save(); };
                return row;
            }

            // Swatch row; a pick repaints island and window
            // Starting points that read well together
            static string[][] SwatchPresets(string key)
            {
                if (key == "bg") return new[] { new[] { "Hitam", "#000000" }, new[] { "Arang", "#1C1C1E" }, new[] { "Navy", "#0E1734" }, new[] { "Hijau tua", "#0F2A22" }, new[] { "Putih", "#FFFFFF" }, new[] { "Krem", "#F5EFE6" } };
                if (key == "text") return new[] { new[] { "Putih", "#FFFFFF" }, new[] { "Putih lembut", "#EEF4FF" }, new[] { "Hitam", "#111111" }, new[] { "Cokelat tua", "#3B2F2F" } };
                var list = new System.Collections.Generic.List<string[]>();
                foreach (var a in Accents) if (a[1].StartsWith("#")) list.Add(a);
                return list.ToArray();
            }

            KitRow ColorRow(string key, string title, string detail)
            {
                var sw = new KitSwatch { Font = UiFont(12.5f), Value = island.CustomColor(key), Presets = SwatchPresets(key) };
                sw.Size = new Size(TextRenderer.MeasureText("      #DDDDDD", sw.Font).Width + (int)(32 * Ui), (int)(30 * Ui));
                sw.Picked += c => { island.SetCustomColor(key, c); BeginInvoke(new Action(Relayout)); };
                var row = Row(title, detail, sw);
                row.Glyph = '\uE790';
                return row;
            }

            string ContrastNote()
            {
                double c = Contrast(island.CustomColor("text"), island.CustomColor("bg"));
                string v = c.ToString("0.0", Lang.English ? System.Globalization.CultureInfo.InvariantCulture : new System.Globalization.CultureInfo("id-ID"));
                return c >= 4.5 ? Lang.F("Kontras dengan latar {0}:1", v) : Lang.F("Kontras {0}:1, teks sulit dibaca", v);
            }

            // Shortcut row: detail shows default or the clash
            KitRow HotkeyRow(HotkeyDef d)
            {
                var field = new KitHotkey { Font = UiFont(12.5f) };
                var row = Row(Lang.T(d.Name), HotkeyDetail(d), field);
                field.Size = new Size(TextRenderer.MeasureText("Ctrl+Alt+Shift+PageDown", field.Font).Width + (int)(32 * Ui), (int)(30 * Ui));
                field.Combo = island.HotkeyText(d.Id);
                field.Begin = delegate { island.HoldHotkeys(true); };
                field.End = delegate { island.HoldHotkeys(false); };
                field.Commit = combo =>
                {
                    string error = island.SetHotkey(d.Id, combo);
                    field.Combo = island.HotkeyText(d.Id);
                    row.Detail = error ?? HotkeyDetail(d);
                    field.AccessibleDescription = row.Detail;
                    row.Invalidate();
                    return error == null;
                };
                return row;
            }

            string HotkeyDetail(HotkeyDef d)
            {
                if (island.HotkeyTaken(d.Id)) return Lang.T("Dipakai aplikasi lain");
                return d.Fallback.Length == 0 ? Lang.T("Tanpa pintasan bawaan") : Lang.F("Bawaan: {0}", d.Fallback);
            }

            KitButton Button(string text, bool primary, Action click)
            {
                var b = new KitButton { Text = text, Primary = primary, Font = UiFont(12.5f) };
                b.Size = new Size(TextRenderer.MeasureText(text, b.Font).Width + (int)(32 * Ui), (int)(30 * Ui));
                b.Click += delegate { click(); };
                return b;
            }

            void Preview()
            {
                island.PreviewLayout(true);
                preview.Stop();
                preview.Start();
            }

            // Open on one tab while tuning it
            void Preview(int page)
            {
                island.PreviewPage(page);
                preview.Stop();
                preview.Start();
            }

            // Search builds hidden rows too
            bool listing;

            // Switch whose rows below follow it
            KitSwitch ParentSwitch(string key, bool fallback)
            {
                return Switch(key, fallback, on => { island.SetFlag(key, on); Relayout(); });
            }

            // Sections; search only fills the list
            void Build(string id, List<KitRow> rows, bool show)
            {
                listing = !show;
                var group = new List<KitRow>();
                Action flush = delegate { if (show) Group(group); group = new List<KitRow>(); };
                Action<string> cap = c => { if (show) { flush(); Caption(c); } };
                Action<KitRow> add = r => { rows.Add(r); group.Add(r); };
                switch (id)
                {
                    case "general":
                        add(VersionRow(null));
                        add(SubRow("profil"));
                        cap(Lang.T("Bahasa dan jam"));
                        LanguageRows(add);
                        add(Row(Lang.T("Format jam"), null, Seg(new[] { "14.30", "2.30 pm" }, Fmt.H24 ? 0 : 1, i => island.SetClock24(i == 0))));
                        cap(Lang.T("Sistem"));
                        add(Row(Lang.T("Mulai bersama Windows"), null, StartupSwitch()));
                        add(Row(Lang.T("Cek versi baru"), Lang.T("Sekali sehari ke GitHub; unduhan hanya saat diminta"), Switch("update.check", true, on => { settings.Set("update.check", on); settings.Save(); })));
                        cap(Lang.T("Data"));
                        add(Row(Lang.T("Folder data"), Settings.Dir, Button(Lang.T("Buka"), false, delegate { try { Process.Start("explorer.exe", "\"" + Settings.Dir + "\""); } catch (Exception) { } })));
                        KitRow io = null;
                        io = Row(Lang.T("Ekspor pengaturan"), Lang.T("Tanpa token, port, dan pasangan HP"), Button(Lang.T("Simpan…"), false, delegate
                        {
                            using (var d = new SaveFileDialog { FileName = "tepi-pengaturan.ini", Filter = "INI|*.ini", RestoreDirectory = true })
                            {
                                if (d.ShowDialog(this) != DialogResult.OK) return;
                                try { io.Detail = Lang.F("{0} pengaturan disimpan", island.ExportSettings(d.FileName)); }
                                catch (Exception ex) { io.Detail = Lang.T("Gagal menyimpan"); Log.Write("export: " + ex.Message); }
                                io.Invalidate();
                            }
                        }));
                        add(io);
                        KitRow inRow = null;
                        inRow = Row(Lang.T("Impor pengaturan"), Lang.T("Tepi dibuka ulang sesudahnya"), Button(Lang.T("Buka…"), false, delegate
                        {
                            using (var d = new OpenFileDialog { Filter = "INI|*.ini|*.*|*.*", RestoreDirectory = true })
                            {
                                if (d.ShowDialog(this) != DialogResult.OK) return;
                                int n = 0;
                                try { n = island.ImportSettings(d.FileName); }
                                catch (Exception ex) { Log.Write("import: " + ex.Message); }
                                if (n == 0) { inRow.Detail = Lang.T("Tidak ada pengaturan Tepi di berkas itu"); inRow.Invalidate(); return; }
                                island.RestartTepi();
                            }
                        }));
                        add(inRow);
                        // Second click within 4 s confirms
                        KitButton resetBtn = null;
                        KitRow resetRow = null;
                        string resetNote = Lang.T("Integrasi, agen, dan HP tetap tersambung");
                        var armed = new System.Windows.Forms.Timer { Interval = 4000 };
                        armed.Tick += delegate { armed.Stop(); resetBtn.Text = Lang.T("Setel ulang"); resetRow.Detail = resetNote; resetBtn.Invalidate(); resetRow.Invalidate(); };
                        resetBtn = Button(Lang.T("Setel ulang"), false, delegate
                        {
                            if (!armed.Enabled)
                            {
                                armed.Start();
                                resetBtn.Text = Lang.T("Klik lagi");
                                resetRow.Detail = Lang.T("Klik sekali lagi dalam 4 detik untuk menyetel ulang");
                                resetBtn.Invalidate();
                                resetRow.Invalidate();
                                return;
                            }
                            armed.Stop();
                            island.ResetSettings();
                            island.RestartTepi();
                        });
                        resetBtn.Disposed += delegate { armed.Dispose(); };
                        resetRow = Row(Lang.T("Setel ulang pengaturan"), resetNote, resetBtn);
                        resetRow.Glyph = '\uE7A7';
                        add(resetRow);
                        break;
                    case "look":
                        string themeMode = settings.Get("theme", "gelap");
                        add(Row(Lang.T("Tema"), themeMode == "otomatis" ? Lang.T("Mengikuti mode aplikasi Windows") : null,
                            Seg(new[] { Lang.T("Gelap"), Lang.T("Terang"), Lang.T("Otomatis") }, themeMode == "terang" ? 1 : themeMode == "otomatis" ? 2 : 0, i =>
                            {
                                island.SetThemeMode(i == 1 ? "terang" : i == 2 ? "otomatis" : "gelap");
                                BeginInvoke(new Action(Relayout));
                            })));
                        AutoDarkRows(add);
                        cap(Lang.T("Material"));
                        string mat = island.MaterialChoice;
                        add(Row(Lang.T("Material"), island.winPlainGlass ? Lang.T("Windows meminta tanpa transparansi, Hitam dipakai") : Lang.T("Hitam paling hemat daya"),
                            Seg(new[] { "Liquid", "Frost", Lang.T("Hitam") }, mat == "frost" ? 1 : mat == "solid" ? 2 : 0, i =>
                            {
                                island.SetChoice("material", i == 1 ? "frost" : i == 2 ? "solid" : "liquid");
                                BeginInvoke(new Action(Relayout));
                            })));
                        GlassRows(add, mat);
                        MorphRows(add);
                        cap(Lang.T("Warna"));
                        var names = new List<string>();
                        int at = 0;
                        string accent = settings.Get("accent", "");
                        for (int i = 0; i < Accents.Length; i++) { names.Add(Lang.T(Accents[i][0])); if (Accents[i][1] == accent) at = i; }
                        bool custom = island.CustomOn;
                        var accentPick = Popup(names.ToArray(), at, i => island.SetAccentHex(Accents[i][1]));
                        accentPick.Enabled = !custom;
                        add(Row(Lang.T("Aksen"), custom ? Lang.T("Warna sendiri sedang dipakai") : settings.Get("theme.pack", "").Length > 0 ? Lang.T("Paket tema bisa menimpanya") : null, accentPick));
                        add(Row(Lang.T("Pakai warna sendiri"), Lang.T("Menimpa warna paket tema, gambarnya tetap"), Switch("look.custom", false, on =>
                        {
                            island.SetCustom(on);
                            BeginInvoke(new Action(Relayout));
                        })));
                        if (custom)
                        {
                            add(ColorRow("bg", Lang.T("Latar"), Lang.T("Klik untuk memilih atau ambil dari layar")));
                            add(ColorRow("text", Lang.T("Teks"), ContrastNote()));
                            add(ColorRow("accent", Lang.T("Aksen"), Lang.T("Klik untuk memilih atau ambil dari layar")));
                            KitRow saved = null;
                            saved = Row(Lang.T("Simpan jadi paket"), Lang.T("Ke folder themes, lalu bisa ditambah gambar"), Button(Lang.T("Simpan"), false, delegate
                            {
                                try { saved.Detail = Lang.F("Tersimpan sebagai {0}", island.SaveCustomPack()); }
                                catch (Exception ex) { saved.Detail = Lang.T("Gagal menyimpan"); Log.Write("save pack: " + ex.Message); }
                                saved.Invalidate();
                            }));
                            add(saved);
                        }
                        break;
                    case "packs":
                        var packs = new List<string> { Lang.T("Tanpa") };
                        packs.AddRange(ThemePacks());
                        int packAt = Math.Max(0, packs.IndexOf(settings.Get("theme.pack", "")));
                        add(Row(Lang.T("Paket"), Lang.T("Folder di themes, berisi theme.ini dan gambar"), Popup(packs.ToArray(), packAt, i =>
                        {
                            settings.Set("theme.pack", i == 0 ? "" : packs[i]);
                            settings.Save();
                            island.ApplyPack();
                            Relayout();
                        })));
                        add(Row(Lang.T("Suara sapaan paket tema"), null, Switch("theme.voice", true, null)));
                        add(Row(Lang.T("Folder paket"), null, Button(Lang.T("Buka"), false, delegate
                        {
                            string dir = System.IO.Path.Combine(Settings.Dir, "themes");
                            try { System.IO.Directory.CreateDirectory(dir); Process.Start("explorer.exe", "\"" + dir + "\""); } catch (Exception) { }
                        })));
                        add(Row(Lang.T("Pembuat paket"), Lang.T("Gambar, sapaan, dan suara, di situs Tepi"), Button(Lang.T("Buka"), false, delegate { OpenUrl("https://odlaver.github.io/tepi/pack/"); })));
                        break;
                    case "island":
                        add(Row(Lang.T("Island"), settings.GetBool("island.on", true) ? Lang.T("Mati: hanya Dock. Notifikasi dan pengingat tampil sebagai kartu di atas Dock; Dock ikut menyala")
                            : Lang.T("Mati. Island hanya muncul untuk izin agen, dikte, teleprompter, cermin kamera, dan ubah format"), Switch("island.on", true, on => { island.SetIslandOn(on); Relayout(); })));
                        add(PlaceRow());
                        int place = island.placeMode;
                        if (place == PlaceTop)
                            add(Row(Lang.T("Geser"), null, Slider(-40, 40, 5, settings.GetInt("position", 0), v => v == 0 ? Lang.T("tengah") : (v < 0 ? Lang.T("kiri") : Lang.T("kanan")) + " " + Math.Abs(v) + "%",
                                v => { island.SetLayout("position", v); Preview(); })));
                        else if (place == PlaceTopLeft || place == PlaceTopRight)
                            add(Row(Lang.T("Jarak dari pojok"), null, Slider(0, 240, 4, (int)island.placeInset, v => v + " px", v => island.SetPlaceValue("place.inset", v))));
                        else
                            add(Row(Lang.T("Tinggi"), Lang.T("Dari tepi atas layar"), Slider(0, 100, 2, (int)Math.Round(island.placeY * 100), v => v + "%", v => island.SetPlaceValue("place.y", v))));
                        cap(Lang.T("Bentuk"));
                        add(Row(Lang.T("Menempel di tepi layar"), Lang.T("Bentuk notch yang menyatu dengan tepi"), Switch("dock", true, null)));
                        add(Row(Lang.T("Garis cahaya"), Lang.T("Progres timer, unduhan, dan cas di tepi island; kilau saat pesan masuk"), Switch("edge.light", true, null)));
                        cap(Lang.T("Ukuran dan layar"));
                        add(Row(Lang.T("Lebar panel"), null, Slider(440, 640, 8, (int)island.PanelW, v => v + " px", v => { island.SetLayout("panel.width", v); Preview(); })));
                        var screens = Screen.AllScreens;
                        var labels = new string[screens.Length];
                        string chosen = settings.Get("monitor", "");
                        int screenAt = 0;
                        for (int i = 0; i < screens.Length; i++)
                        {
                            labels[i] = Lang.F("Layar {0}", i + 1) + (screens[i].Primary ? " · " + Lang.T("utama") : "");
                            if (chosen.Length > 0 ? screens[i].DeviceName == chosen : screens[i].Primary) screenAt = i;
                        }
                        var mon = Popup(labels, screenAt, i => island.UseMonitor(screens[i].Primary ? "" : screens[i].DeviceName));
                        mon.Enabled = screens.Length > 1;
                        add(Row(Lang.T("Layar"), null, mon));
                        var reserve = Switch("reserve.top", false, on => { settings.Set("reserve.top", on); settings.Save(); island.ApplyReserve(); });
                        bool sideNow = place == PlaceLeft || place == PlaceRight;
                        reserve.Enabled = !sideNow;
                        add(Row(Lang.T("Sisakan ruang di tepi atas"), sideNow ? Lang.T("Hanya untuk letak di atas") : Lang.T("Jendela yang dimaksimalkan mulai di bawah island"), reserve));
                        break;
                    case "behave":
                        string mode = settings.Get("mini", "auto");
                        add(Row(Lang.T("Mode"), Lang.T("Otomatis: mini saat tertutup atau diam"),
                            Seg(new[] { Lang.T("Normal"), Lang.T("Mini"), Lang.T("Otomatis") }, mode == "normal" ? 0 : mode == "mini" ? 1 : 2, i => island.SetMiniMode(i == 0 ? "normal" : i == 1 ? "mini" : "auto"))));
                        add(Row(Lang.T("Notifikasi saat mini"), null, Switch("mini.notif", true, null)));
                        cap(Lang.T("Panel"));
                        bool byClick = settings.Get("panel.open", "hover") == "click";
                        var delay = Slider(150, 800, 50, settings.GetInt("panel.delay", 330), v => v + " ms", v => { settings.Set("panel.delay", v); settings.Save(); });
                        delay.Enabled = !byClick;
                        add(Row(Lang.T("Buka panel"), null, Seg(new[] { Lang.T("Arahkan kursor"), Lang.T("Klik") }, byClick ? 1 : 0, i =>
                        {
                            island.SetChoice("panel.open", i == 1 ? "click" : "hover");
                            Relayout();
                        })));
                        if (!byClick || listing) add(Row(Lang.T("Jeda buka"), Lang.T("Sebelum panel terbuka"), delay));
                        else delay.Dispose();
                        cap(Lang.T("Pengecualian aplikasi"));
                        var rules = island.ExceptRules();
                        foreach (var rule in rules)
                        {
                            var r = rule;
                            var modes = new[] { Lang.T("Sembunyikan island"), Lang.T("Tanpa notifikasi"), Lang.T("Hapus dari daftar") };
                            var appRow = Row(r.Name, r.Exe, Popup(modes, r.Mode == ExceptQuiet ? 1 : 0, i =>
                            {
                                if (i == 2) rules.Remove(r);
                                else r.Mode = i == 1 ? ExceptQuiet : ExceptHide;
                                island.SaveExceptRules(rules);
                                if (i == 2) BeginInvoke(new Action(Relayout));
                            }));
                            appRow.Glyph = '\uE71D';
                            add(appRow);
                        }
                        KitButton pick = null;
                        pick = Button(Lang.T("Pilih aplikasi"), false, delegate
                        {
                            var m = new ContextMenuStrip();
                            foreach (var app in island.OpenApps())
                            {
                                var a = app;
                                bool listed = rules.Exists(x => x.Exe == a.Exe);
                                m.Items.Add(new ToolStripMenuItem(a.Name, null, delegate
                                {
                                    rules.Add(a);
                                    island.SaveExceptRules(rules);
                                    BeginInvoke(new Action(Relayout));
                                }) { Enabled = !listed, ToolTipText = a.Exe });
                            }
                            if (m.Items.Count == 0) m.Items.Add(new ToolStripMenuItem(Lang.T("Tidak ada jendela aplikasi yang terbuka")) { Enabled = false });
                            MenuLook.Apply(m);
                            m.Closed += delegate { BeginInvoke(new Action(m.Dispose)); };
                            m.Show(pick, new Point(0, pick.Height));
                        });
                        add(Row(Lang.T("Tambah aplikasi"), Lang.T("Island menyingkir atau diam saat aplikasinya di depan"), pick));
                        break;
                    case "idle":
                        add(Row(Lang.T("Mata"), null, Switch("island.eyes", true, on => { island.SetFlag("island.eyes", on); BeginInvoke(new Action(Relayout)); })));
                        // Only means something while eyes show
                        bool eyesOn = settings.GetBool("island.eyes", true);
                        if (eyesOn || listing)
                        {
                            var follow = Switch("island.follow", true, null);
                            follow.Enabled = eyesOn;
                            add(Row(Lang.T("Ikuti kursor"), follow.Enabled ? Lang.T("Mata melirik ke arah kursor") : Lang.T("Nyalakan Mata dulu"), follow));
                            var beat = Switch("eyes.beat", false, on => { island.SetFlag("eyes.beat", on); island.Kick(); });
                            beat.Enabled = eyesOn;
                            add(Row(Lang.T("Ikut irama"), beat.Enabled ? Lang.T("Mata di Mini melompat kecil mengikuti ketukan lagu") : Lang.T("Nyalakan Mata dulu"), beat));
                            var face = Seg(new[] { Lang.T("Mata"), Lang.T("Jam") }, settings.Get("idle.face", "eyes") == "clock" ? 1 : 0, i => { island.SetChoice("idle.face", i == 1 ? "clock" : "eyes"); BeginInvoke(new Action(Relayout)); });
                            face.Enabled = eyesOn;
                            add(Row(Lang.T("Saat diam"), face.Enabled ? Lang.T("Isi island ketika tidak ada aktivitas") : Lang.T("Nyalakan Mata dulu"), face));
                            if (settings.Get("idle.face", "eyes") == "clock" || listing)
                            {
                                var weight = Seg(new[] { Lang.T("Normal"), Lang.English ? "Bold" : "Tebal" }, settings.Get("idle.clock.weight", "normal") == "bold" ? 1 : 0, i => island.SetChoice("idle.clock.weight", i == 1 ? "bold" : "normal"));
                                weight.Enabled = eyesOn;
                                add(Row(Lang.T("Bobot jam"), null, weight));
                            }
                        }
                        add(Row(Lang.T("Layar santai"), Lang.T("Jam besar, tanggal, dan lagu yang diputar saat laptop lama tidak disentuh. Hilang saat mouse bergerak; tidak muncul selama video, rapat, atau aplikasi layar penuh"), Switch("idle.screen", false, on => { island.SetFlag("idle.screen", on); BeginInvoke(new Action(Relayout)); })));
                        bool idleOn = settings.GetBool("idle.screen", false);
                        if (idleOn || listing)
                        {
                            int idleMin = settings.GetInt("idle.screen.min", 5);
                            var idleAfter = Seg(new[] { "2 " + Lang.T("menit"), "5 " + Lang.T("menit"), "10 " + Lang.T("menit") }, idleMin <= 2 ? 0 : idleMin >= 10 ? 2 : 1, i => island.SetChoice("idle.screen.min", (i == 0 ? 2 : i == 1 ? 5 : 10).ToString()));
                            idleAfter.Enabled = idleOn;
                            add(Row(Lang.T("Muncul setelah"), null, idleAfter));
                        }
                        cap(Lang.T("Isi samping"));
                        var slotNames = Array.ConvertAll(SlotNames, n => Lang.T(n));
                        foreach (var side in new[] { new[] { "idle.left", "Isi kiri" }, new[] { "idle.right", "Isi kanan" } })
                        {
                            string sk = side[0];
                            add(Row(Lang.T(side[1]), Lang.T("Di samping mata atau jam saat island diam"), Popup(slotNames, Math.Max(0, Array.IndexOf(SlotIds, settings.Get(sk, ""))), i => island.SetChoice(sk, SlotIds[i]))));
                        }
                        break;
                    case "tabs":
                        string style = settings.Get("tabs.style", "auto");
                        add(Row(Lang.T("Gaya tab"), Lang.T("Otomatis: titik bila tab banyak"),
                            Seg(new[] { Lang.T("Otomatis"), Lang.T("Ikon"), Lang.T("Titik") }, style == "icons" ? 1 : style == "dots" ? 2 : 0, i => island.SetChoice("tabs.style", i == 1 ? "icons" : i == 2 ? "dots" : "auto"))));
                        bool tabHoverOn = settings.Get("tabs.trigger", "click") == "hover";
                        add(Row(Lang.T("Pindah tab"), Lang.T("Gulir roda mouse selalu bisa"),
                            Seg(new[] { Lang.T("Klik"), Lang.T("Arahkan kursor") }, tabHoverOn ? 1 : 0, i => island.SetChoice("tabs.trigger", i == 1 ? "hover" : "click"))));
                        var openNames = new List<string> { Lang.T("Tab pertama") };
                        foreach (var n in PageNames) openNames.Add(Lang.T(n));
                        int openAt = Array.IndexOf(PageIds, settings.Get("panel.first", "")) + 1;
                        add(Row(Lang.T("Dibuka di"), null, Popup(openNames.ToArray(), Math.Max(0, openAt), i => island.SetLayout("panel.first", i > 0 ? PageIds[i - 1] : ""))));
                        cap(Lang.T("Tab yang tampil"));
                        // Shown in panel order, hidden after
                        var order = new List<int>(island.tabs);
                        for (int pg = 0; pg < PageNames.Length; pg++) if (!order.Contains(pg)) order.Add(pg);
                        tabFocus.Clear();
                        foreach (int pg in order) add(TabRow(pg));
                        break;
                    case "dock":
                        DockRows(cap, add);
                        break;
                    case "dock-look":
                        DockLookRows(add);
                        break;
                    case "dock-behave":
                        DockBehaveRows(cap, add);
                        break;
                    case "dock-items":
                        DockItemRows(cap, add);
                        break;
                    case "dock-widgets":
                        DockWidgetRows(add);
                        break;
                    case "dock-taskbar":
                        DockTaskbarRows(add);
                        break;
                    case "dock-bar":
                        DockBarRows(add);
                        break;
                    case "dock-corners":
                        DockCornerRows(add);
                        break;
                    case "profil":
                        ProfileRows(add, cap);
                        break;
                    case "dikte-hasil":
                        DictateResultRows(add);
                        break;
                    case "home":
                        add(Row(Lang.T("Urutan kartu"), Lang.T("Otomatis: yang sedang berjalan naik ke atas"),
                            Seg(new[] { Lang.T("Otomatis"), Lang.T("Sesuai daftar") }, island.HomeAuto ? 0 : 1, i => { island.SetChoice("home.sort", i == 1 ? "list" : "auto"); Preview(PageHome); })));
                        cap(Lang.T("Kartu yang tampil"));
                        // Shown in order, hidden after
                        var cards = new List<HomeCard>(island.homeCards);
                        foreach (HomeCard c in Enum.GetValues(typeof(HomeCard))) if (!cards.Contains(c)) cards.Add(c);
                        tabFocus.Clear();
                        foreach (var c in cards) add(CardRow(c));
                        break;
                    case "music":
                        add(Row(Lang.T("Lirik di island"), null, Switch("lyrics", true, null)));
                        add(Row(Lang.T("Jendela lirik"), Lang.T("Lirik di jendela sendiri yang bisa digeser dan diubah ukurannya"), ParentSwitch("lyrics.win", false)));
                        if (settings.GetBool("lyrics.win", false) || listing)
                        {
                            string lk = island.LyricLook;
                            string[] looks = { "album", "kaca", "liquid", "live", "tembus" };
                            add(Row(Lang.T("Latar jendela lirik"), null, Popup(new[] { Lang.T("Sampul album"), Lang.T("Kaca"), Lang.T("Liquid glass"), Lang.T("Liquid hidup"), Lang.T("Tembus") }, Math.Max(0, Array.IndexOf(looks, lk)), i => island.SetLyricLook(looks[i]))));
                            add(Row(Lang.T("Terjemahan lirik"), Lang.T("Di bawah tiap baris jendela lirik, lewat layanan teks AI pilihanmu; sekali per lagu, lalu disimpan"), Switch("lyrics.translate", false, null)));
                        }
                        add(Row(Lang.T("Huruf latin"), Lang.T("Bacaan latin untuk lirik Korea dan Jepang; kanji tetap"), Switch("lyrics.latin", false, null)));
                        add(Row(Lang.T("Cari lirik online"), Lang.T("Judul, artis, dan durasi ke LRCLIB, cadangannya NetEase"), Switch("lyrics.online", true, null)));
                        cap(Lang.T("Lainnya"));
                        add(Row(Lang.T("Visualizer"), null, Switch("visualizer", true, null)));
                        add(FavRow());
                        break;
                    case "messages":
                        add(Row(Lang.T("Notifikasi pesan"), null, Switch("notif", true, on => { island.SetFlag("notif", on); Relayout(); })));
                        // The rest only while messages show
                        if (!settings.GetBool("notif", true) && !listing) break;
                        var body = Switch("notif.content", true, null);
                        body.Enabled = settings.GetBool("notif", true);
                        add(Row(Lang.T("Tampilkan isi pesan"), body.Enabled ? null : Lang.T("Ikut notifikasi pesan"), body));
                        string tint = settings.Get("notif.tint", "penuh");
                        add(Row(Lang.T("Warna aplikasi"), Lang.T("Lingkaran pengirim memakai warna aplikasinya, misalnya hijau untuk WhatsApp"),
                            Seg(new[] { Lang.T("Penuh"), Lang.T("Lembut"), Lang.T("Mati") }, tint == "lembut" ? 1 : tint == "mati" ? 2 : 0, i => island.SetChoice("notif.tint", i == 1 ? "lembut" : i == 2 ? "mati" : "penuh"))));
                        string share = settings.Get("share.mode", "auto");
                        add(Row(Lang.T("Mode berbagi layar"), Lang.T("Zoom, Meet, Teams: isi pesan disamarkan saat berbagi layar"),
                            Seg(new[] { Lang.T("Otomatis"), Lang.T("Nyala"), Lang.T("Mati") }, share == "on" ? 1 : share == "off" ? 2 : 0, i => island.SetChoice("share.mode", i == 1 ? "on" : i == 2 ? "off" : "auto"))));
                        cap(Lang.T("Banner"));
                        bool tepiBanner = settings.Get("notif.banner", "auto") == "tepi";
                        add(Row(Lang.T("Banner pesan"), tepiBanner ? Lang.T("Tepi selalu muncul; matikan banner Windows supaya tidak dobel") : Lang.T("Tepi muncul hanya untuk aplikasi yang banner Windows-nya mati"),
                            Seg(new[] { Lang.T("Otomatis"), "Tepi" }, tepiBanner ? 1 : 0, i => { settings.Set("notif.banner", i == 1 ? "tepi" : "auto"); settings.Save(); Relayout(); })));
                        // Tepi first: one click turns Windows banners off, one click brings them back
                        int muted = settings.Get("notif.muted", "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).Length;
                        if (muted == 0)
                            add(Row(Lang.T("Tepi penerima utama"), Lang.T("Matikan banner Windows untuk chat, panggilan, dan screenshot"),
                                Button(Lang.T("Jadikan utama"), true, delegate
                                {
                                    int n = island.MakeTepiPrimary();
                                    island.ShowOk('\uE73E', n > 0 ? Lang.F("Banner Windows dimatikan untuk {0} aplikasi", n) : Lang.T("Banner Windows sudah mati"), Lang.T("Semua notifikasi lewat Tepi"), true);
                                    Relayout();
                                })));
                        else
                            add(Row(Lang.T("Tepi penerima utama"), Lang.F("Banner Windows dimatikan untuk {0} aplikasi", muted),
                                Button(Lang.T("Kembalikan banner Windows"), false, delegate { island.RestoreWindowsBanners(); Relayout(); })));
                        var doubled = island.DoubledApps();
                        if (tepiBanner && doubled.Count > 0)
                            add(Row(Lang.T("Banner Windows masih nyala"), string.Join(", ", doubled.ToArray()), Button(Lang.T("Buka pengaturan Windows"), false, delegate { try { ShellApp.Open("ms-settings:notifications"); } catch (Exception ex) { Log.Write("ms-settings: " + ex.Message); } })));
                        cap(Lang.T("Aplikasi dan pengirim"));
                        add(ListRow(Lang.T("Aplikasi chat tambahan"), Lang.T("Nama aplikasi dipisah koma, Enter menyimpan"), "notif.apps", "Element, Zalo"));
                        add(ListRow(Lang.T("Pengirim prioritas"), Lang.T("Tetap muncul saat Senyap, Enter menyimpan"), "notif.vip", Lang.T("Ibu, dosen")));
                        break;
                    case "system":
                        cap(Lang.T("Keyboard"));
                        add(Row("Caps Lock", Lang.T("HUD saat ditekan, penanda selama nyala"), Switch("keys.caps", true, null)));
                        add(Row("Num Lock, Scroll Lock", Lang.T("HUD saat ditekan"), Switch("keys.num", false, null)));
                        add(Row(Lang.T("Bahasa input"), Lang.T("HUD saat layout keyboard berganti"), Switch("keys.lang", true, null)));
                        cap(Lang.T("Perangkat"));
                        int[] unplugAt = { 0, 80, 85, 90 };
                        add(Row(Lang.T("Ingatkan cabut charger"), Lang.T("Menjaga umur baterai"), Popup(new[] { Lang.T("Mati"), "80%", "85%", "90%" }, Math.Max(0, Array.IndexOf(unplugAt, settings.GetInt("battery.unplug", 0))), i => { settings.Set("battery.unplug", unplugAt[i]); settings.Save(); })));
                        add(Row(Lang.T("Flashdisk"), Lang.T("Saat dicolok, dengan tombol Buka dan Keluarkan"), Switch("drives", true, null)));
                        cap(Lang.T("Aktivitas"));
                        add(Row(Lang.T("Kelas yang berlangsung"), null, Switch("class.island", true, null)));
                        add(Row(Lang.T("Progres unduhan"), null, Switch("downloads", true, null)));
                        add(Row(Lang.T("Mode rapat"), Lang.T("Mikrofon dipakai lebih dari 20 detik: durasi tampil, notifikasi biasa ditahan"), Switch("meeting", true, null)));
                        break;
                    case "files":
                        add(Row(Lang.T("Rak berkas"), Lang.T("Jalur berkas saja, hanya di memori"), ParentSwitch("shelf", true)));
                        bool shelfOn = settings.GetBool("shelf", true);
                        if (shelfOn || listing)
                        {
                            var keepSw = Switch("shelf.keep", false, on => { settings.Set("shelf.keep", on); settings.Save(); island.SaveShelf(); });
                            keepSw.Enabled = shelfOn;
                            add(Row(Lang.T("Simpan isi rak"), Lang.T("Jalur berkas tetap ada setelah Tepi dibuka lagi"), keepSw));
                            int[] expireAt = { 0, 24, 72 };
                            var expire = Popup(new[] { Lang.T("Tidak"), Lang.T("Setelah 1 hari"), Lang.T("Setelah 3 hari") },
                                Math.Max(0, Array.IndexOf(expireAt, settings.GetInt("shelf.expire", 0))), i => { settings.Set("shelf.expire", expireAt[i]); settings.Save(); });
                            expire.Enabled = shelfOn;
                            add(Row(Lang.T("Kosongkan rak otomatis"), null, expire));
                        }
                        add(Row(Lang.T("Ubah format"), Lang.T("Kotak di samping Rak saat berkas diseret ke island"), Switch("convert", true, null)));
                        cap(Lang.T("Clipboard"));
                        add(Row(Lang.T("Riwayat clipboard"), Lang.T("Teks, gambar, dan berkas; kata sandi dan token dilewati"), ParentSwitch("clipboard", false)));
                        bool clipOn = settings.GetBool("clipboard", false);
                        if (clipOn || listing)
                        {
                            var clipKeep = Switch("clip.save", false, on => island.SetClipSave(on));
                            clipKeep.Enabled = clipOn;
                            add(Row(Lang.T("Simpan riwayat"), Lang.T("Tetap ada setelah Tepi dibuka lagi, terenkripsi untuk akun Windows ini"), clipKeep));
                        }
                        CaptureRows(cap, add);
                        cap(Lang.T("Lainnya"));
                        add(SubRow("files-rec", settings.GetBool("screenrec", false) ? Lang.T("Nyala") : Lang.T("Mati")));
                        add(SubRow("files-terima", settings.GetBool("terima", false) ? Lang.T("Nyala") : Lang.T("Mati")));
                        add(SubRow("files-tidy", settings.GetBool("tidy", false) ? Lang.T("Nyala") : Lang.T("Mati")));
                        break;
                    case "files-rec":
                        ScreenRecRows(add);
                        break;
                    case "files-terima":
                        TerimaRows(add);
                        break;
                    case "files-tidy":
                        add(Row(Lang.T("Rapikan Downloads"), Lang.T("Berkas lepas dipindah ke folder per jenis; bisa diurungkan 1 jam"), Switch("tidy", false, on => { island.SetFlag("tidy", on); Relayout(); })));
                        bool tidyOn = settings.GetBool("tidy", false);
                        if (tidyOn || listing)
                        {
                            int[] nudgeAt = { 0, 5, 15, 30 };
                            var nudge = Popup(new[] { Lang.T("Tidak pernah"), Lang.F("{0} berkas", 5), Lang.F("{0} berkas", 15), Lang.F("{0} berkas", 30) },
                                Math.Max(0, Array.IndexOf(nudgeAt, settings.GetInt("tidy.nudge", 15))), i => { settings.Set("tidy.nudge", nudgeAt[i]); settings.Save(); });
                            nudge.Enabled = tidyOn;
                            add(Row(Lang.T("Tawarkan saat"), Lang.T("Jumlah berkas lepas sebelum Tepi bertanya"), nudge));
                        }
                        add(Row(Lang.T("Susunan folder"), Lang.T("Folder lama tidak diubah"), Seg(new[] { Lang.T("Per jenis"), Lang.T("Tahun, lalu jenis") }, settings.Get("tidy.layout", "type") == "year" ? 1 : 0, i => { settings.Set("tidy.layout", i == 1 ? "year" : "type"); settings.Save(); })));
                        add(Row(Lang.T("Rapikan sekarang"), Lang.T("Berkas yang masih diunduh atau dipakai dilewati"), Button(Lang.T("Rapikan"), false, delegate { island.RunTidy(); })));
                        int undoLeft = island.TidyUndoLeft();
                        if (undoLeft > 0) add(Row(Lang.T("Urungkan rapikan terakhir"), Lang.F("Masih bisa {0} menit lagi", undoLeft), Button(Lang.T("Urungkan"), false, delegate { island.UndoTidy(); Relayout(); })));
                        break;
                    case "agents":
                        island.HooksInstalled();
                        add(Row("Claude Code", island.hookProfiles == 0 ? Lang.T("tidak ditemukan") : island.hooksOn ? Lang.F("terhubung · {0} profil", island.hookProfiles) : Lang.T("belum terhubung"),
                            AgentButton(island.hookProfiles > 0, island.hooksOn, delegate { island.ToggleHooks(); Relayout(); })));
                        foreach (var agentId in AgentSetup.Ids)
                        {
                            string aid = agentId;
                            bool present = AgentSetup.Present(aid), on = false;
                            try { on = present && AgentSetup.Installed(aid); } catch (Exception) { }
                            var agentRow = Row(AgentSetup.Label(aid), !present ? Lang.T("tidak ditemukan") : on ? Lang.T("terhubung") : Lang.T("belum terhubung"),
                                AgentButton(present, on, delegate { island.ToggleAgent(aid); Relayout(); }));
                            agentRow.Glyph = '\uE756';
                            add(agentRow);
                        }
                        cap(Lang.T("Saat agen bekerja"));
                        // One switch: every agent's quota
                        var quota = new KitSwitch { Checked = island.QuotaOn, Size = new Size((int)(46 * Ui), (int)(26 * Ui)) };
                        quota.CheckedChanged += delegate { if (building) return; island.SetQuota(quota.Checked); Relayout(); };
                        add(Row(Lang.T("Kuota agent"), island.QuotaNote(), quota));
                        add(Row(Lang.T("Suara"), Lang.T("Saat agen minta izin atau selesai, dan saat --run selesai"), Switch("sound.agent", false, null)));
                        AgentHistoryRows(add);
                        cap(Lang.T("Lainnya"));
                        add(SubRow("agents-skrip"));
                        add(SubRow("agents-hook"));
                        add(SubRow("agents-remote"));
                        break;
                    case "agents-skrip":
                        var actRow = Row(Lang.T("Aktivitas dari skrip"), Lang.T("Tepi.exe --activity menaruh judul, progres, dan tombol di island sampai selesai atau habis waktunya"), Switch("activity.on", false, on => island.SetScriptActs(on)));
                        actRow.Glyph = '\uE756';
                        add(actRow);
                        var itemRow = Row(Lang.T("Butir dari skrip"), Lang.T("Tepi.exe --item menaruh teks dan ikon di bar atas atau Dock, paling banyak 3"), Switch("items.on", false, on => island.SetScriptItems(on)));
                        itemRow.Glyph = '\uE8EC';
                        add(itemRow);
                        cap(Lang.T("MCP"));
                        var mcpRow = Row(Lang.T("Server MCP"), Lang.T("Agent yang mendukung MCP memakai toast, progres, pertanyaan bertombol, timer, dan pengingat; tiap agent menjalankan Tepi.exe --mcp, sekitar 28 MB"), Switch("mcp.on", false, on => { island.SetMcp(on); Relayout(); }));
                        mcpRow.Glyph = '\uE943';
                        add(mcpRow);
                        if (settings.GetBool("mcp.on", false) || listing)
                        {
                            var mcpCopy = Row(Lang.T("Konfigurasi MCP"), Lang.T("Perintah Tepi.exe dengan argumen --mcp, dalam format JSON untuk pengaturan agent"), Button(Lang.T("Salin konfigurasi"), false, delegate { island.CopyMcpConfig(); }));
                            mcpCopy.Glyph = '\uE8C8';
                            add(mcpCopy);
                        }
                        break;
                    case "agents-hook":
                        int port = island.hub != null ? island.hub.Port : settings.GetInt("agent.port", 47821);
                        add(Row(Lang.F("Port {0}", port), port == 47821 ? Lang.T("Port bawaan lama; port acak lebih sulit ditebak") : Lang.T("Hanya bisa dijangkau dari laptop ini"),
                            Button(Lang.T("Ganti port acak"), false, delegate { island.MoveToRandomPort(); Relayout(); })));
                        add(Row(Lang.T("Menahan izin"), Lang.T("Lewat batas ini, izin dijawab di terminal"), Slider(30, 300, 10, settings.GetInt("agent.wait", 110), v => v + Lang.T(" dtk"), v => { settings.Set("agent.wait", v); settings.Save(); })));
                        break;
                    case "agents-remote":
                        AgentRemoteRows(add);
                        break;
                    case "dikte":
                        DictateRows(add, cap);
                        break;
                    case "ai":
                        AiRows(add, cap);
                        break;
                    case "siap":
                        SiapRows(add, cap);
                        break;
                    case "phone":
                        var phoneSw = Switch("phone", false, on =>
                        {
                            // Saved so it starts with Tepi
                            settings.Set("phone", on);
                            settings.Save();
                            if (on) island.StartPhone(); else island.StopPhone();
                            BeginInvoke(new Action(Relayout));
                        });
                        if (island.phone != null) phoneSw.Checked = true;
                        add(Row(Lang.T("Hubungkan HP"), Lang.T("Tepi di Android, lewat Wi-Fi yang sama"), phoneSw));
                        if (island.phone != null)
                        {
                            if (island.phone.Error != null) add(Row(island.phone.Error, null, null));
                            string pc = PhoneLink.Address() + ":" + island.phone.Port;
                            string pair = island.phone.Code;
                            add(Row(pair != null ? pair : island.phone.IsPaired ? Lang.F("Tersambung ke {0}", island.phone.Device) : Lang.T("Belum ada HP"),
                                pair != null ? Lang.F("Alamat {0} · berlaku 5 menit", pc) : Lang.F("Alamat {0}", pc),
                                Button(island.phone.IsPaired ? Lang.T("Ganti HP") : Lang.T("Buat kode"), false, delegate { island.phone.Forget(); island.phone.NewCode(); Relayout(); })));
                            if (pair != null)
                            {
                                var link = island.phone;
                                var qr = new KitQr(PhoneLink.PairLink(link.Port, pair)) { Size = new Size((int)(168 * Ui), (int)(168 * Ui)), AccessibleName = Lang.T("Kode QR pasangan") };
                                // Paired, expired, or replaced: rebuild
                                qr.StillValid = () => link.Code == pair;
                                qr.Expired += () => BeginInvoke(new Action(Relayout));
                                var qrRow = Row(Lang.T("Pindai dari HP"), Lang.T("Di HP: Integrasi › Laptop › Pindai QR"), qr);
                                qrRow.Height = (int)(188 * Ui);
                                add(qrRow);
                            }
                        }
                        // Meaningless until a phone is linked
                        bool linked = island.phone != null;
                        if (!linked && !listing) break;
                        cap(Lang.T("Dari HP"));
                        var fromNotifs = Switch("phone.notifs", true, null);
                        var fromOtp = Switch("phone.otp", true, null);
                        fromNotifs.Enabled = fromOtp.Enabled = linked;
                        add(Row(Lang.T("Notifikasi HP"), linked ? Lang.T("Pesan dari HP ikut masuk ke Pesan") : Lang.T("Nyalakan Hubungkan HP dulu"), fromNotifs));
                        add(Row(Lang.T("Kode OTP"), linked ? Lang.T("Di island; hilang dari clipboard 1 menit kemudian") : Lang.T("Nyalakan Hubungkan HP dulu"), fromOtp));
                        break;
                    case "kulia":
                    case "integrasi":
                        Integrations(add, cap, show);
                        break;
                    case "remind":
                        var cities = new List<string>();
                        int cityAt = 0;
                        string city = settings.Get("pray.city", "");
                        foreach (var c in Cities.List) { if ((string)c[0] == city) cityAt = cities.Count; cities.Add((string)c[0]); }
                        bool prayOn = settings.GetBool("pray", false);
                        add(Row(Lang.T("Kota"), Lang.T("Untuk sholat dan cuaca"), Popup(cities.ToArray(), cityAt, i => { settings.Set("pray.city", cities[i]); settings.Save(); island.prayToday = null; island.Kick(); Relayout(); })));
                        add(Row(Lang.T("Sholat"), Lang.T("Dihitung di laptop ini, metode Kemenag"), Switch("pray", false, on =>
                        {
                            if (on && city.Length == 0) settings.Set("pray.city", cities[cityAt]);
                            settings.Set("pray", on);
                            settings.Save();
                            island.prayToday = null;
                            island.Kick();
                            BeginInvoke(new Action(Relayout));
                        })));
                        if (prayOn || listing)
                        {
                            var before = Slider(0, 30, 5, settings.GetInt("pray.before", 10), v => v == 0 ? Lang.T("tidak") : v + Lang.T(" menit"), v => { settings.Set("pray.before", v); settings.Save(); });
                            before.Enabled = prayOn;
                            add(Row(Lang.T("Ingatkan sebelum"), null, before));
                        }
                        // Adzan rows only once Sholat is on
                        if (prayOn)
                        {
                            add(Row(Lang.T("Suara adzan"), null, SoundSetting("sound.pray", Lang.T("Bawaan"))));
                            add(Row(Lang.T("Suara sebelum waktu"), null, SoundSetting("sound.pray.before", Lang.T("Bawaan"))));
                        }
                        var weatherSw = Switch("weather", false, null);
                        weatherSw.Enabled = island.PrayCity() != null;
                        add(Row(Lang.T("Cuaca dan hujan"), weatherSw.Enabled ? Lang.T("Suhu di Ringkasan dan peringatan hujan, dari Open-Meteo") : Lang.T("Pilih kota dulu"), weatherSw));
                        IbadahRows(add, cap);
                        cap(Lang.T("Kesehatan"));
                        add(Row(Lang.T("Minum air"), null, ParentSwitch("drink", false)));
                        if (settings.GetBool("drink", false) || listing)
                        {
                            add(Row(Lang.T("Selang minum"), null, Slider(30, 120, 15, settings.GetInt("drink.every", 60), v => v + Lang.T(" menit"), v => { settings.Set("drink.every", v); settings.Save(); })));
                            add(Row(Lang.T("Target harian"), null, Slider(4, 12, 1, island.DrinkGoal, v => v + Lang.T(" gelas"), v => { settings.Set("drink.goal", v); settings.Save(); })));
                            add(Row(Lang.T("Suara minum"), null, SoundSetting("sound.drink", Lang.T("Bawaan"))));
                        }
                        add(Row(Lang.T("Istirahat mata 20-20-20"), Lang.T("Tiap 20 menit di layar, pandang jauh 20 detik"), ParentSwitch("eyes", false)));
                        if (settings.GetBool("eyes", false) || listing)
                            add(Row(Lang.T("Suara istirahat mata"), null, SoundSetting("sound.eyes", Lang.T("Bawaan"))));
                        add(Row(Lang.T("Peregangan"), null, ParentSwitch("stretch", false)));
                        if (settings.GetBool("stretch", false) || listing)
                        {
                            add(Row(Lang.T("Selang peregangan"), null, Slider(30, 120, 15, settings.GetInt("stretch.every", 60), v => v + Lang.T(" menit"), v => { settings.Set("stretch.every", v); settings.Save(); })));
                            add(Row(Lang.T("Suara peregangan"), null, SoundSetting("sound.stretch", Lang.T("Bawaan"))));
                        }
                        cap(Lang.T("Timer"));
                        add(Row(Lang.T("Tahan notifikasi saat fokus"), Lang.T("Dirangkum saat fokus selesai; pengirim prioritas tetap muncul"), Switch("focus.hold", true, null)));
                        add(Row(Lang.T("Istirahat fokus"), null, Slider(1, 30, 1, settings.GetInt("focus.break", 5), v => v + Lang.T(" menit"), v => { settings.Set("focus.break", v); settings.Save(); })));
                        break;
                    case "access":
                        add(Row(Lang.T("Tampil di rekaman layar"), Lang.T("Island, Dock, dan bar atas ikut screenshot dan screen share, tanpa efek kaca"), Switch("capture.show", false, null)));
                        add(Row(Lang.T("Umumkan ke pembaca layar"), null, Switch("a11y.announce", true, null)));
                        string motion = settings.Get("motion.reduce", "auto");
                        add(Row(Lang.T("Kurangi gerak"), Lang.T("Tanpa pantulan dan efek terbang"),
                            Seg(new[] { Lang.T("Otomatis"), Lang.T("Nyala"), Lang.T("Mati") }, motion == "1" ? 1 : motion == "0" ? 2 : 0, i => island.SetChoice("motion.reduce", i == 1 ? "1" : i == 2 ? "0" : "auto"))));
                        string feel = settings.Get("motion.feel", "bawaan");
                        add(Row(Lang.T("Gerak"), Lang.T("Kecepatan dan pantulan island"),
                            Seg(new[] { Lang.T("Tenang"), Lang.T("Bawaan"), Lang.T("Lincah") }, feel == "tenang" ? 0 : feel == "lincah" ? 2 : 1, i => island.SetChoice("motion.feel", i == 0 ? "tenang" : i == 2 ? "lincah" : "bawaan"))));
                        add(Row(Lang.T("Senyap"), Lang.T("Hanya izin, tenggat, sholat, dan timer yang muncul"), Switch("dnd", false, null)));
                        add(Row(Lang.T("Senyap ikut Windows"), Lang.T("Ikut menyala saat Jangan ganggu Windows aktif"), Switch("dnd.follow", false, null)));
                        cap(Lang.T("Daya"));
                        add(Row(Lang.T("Hemat saat pakai baterai"), Lang.T("Saat pakai baterai atau Penghemat Baterai: visualizer 12 kali per detik, piringan musik dan mata bergerak lebih jarang"), Switch("power.follow", true, on => island.SetFlag("power.follow", on))));
                        add(Row(Lang.T("Mode efisiensi saat terkunci"), Lang.T("Selama layar terkunci atau mati, Windows menjalankan Tepi dengan daya rendah; gerak pertama setelah buka kunci bisa tersendat"), Switch("power.eco", false, on => island.SetFlag("power.eco", on))));
                        break;
                    case "keys":
                        cap(Lang.T("Pintasan utama"));
                        foreach (int hk in KeysMain) add(HotkeyRow(HotkeyById(hk)));
                        cap(Lang.T("Teks"));
                        foreach (int hk in KeysText) add(HotkeyRow(HotkeyById(hk)));
                        cap(Lang.T("Lainnya"));
                        foreach (var d in Hotkeys)
                            if (!d.Prompter && !IsWindowHotkey(d.Id) && Array.IndexOf(KeysMain, d.Id) < 0 && Array.IndexOf(KeysText, d.Id) < 0) add(HotkeyRow(d));
                        add(SubRow("keys-win", BoundCount(false)));
                        add(SubRow("keys-prompter", BoundCount(true)));
                        flush();
                        add(Row(Lang.T("Pintasan bawaan"), null, Button(Lang.T("Kembalikan"), false, delegate { island.ResetHotkeys(); Relayout(); })));
                        break;
                    case "keys-win":
                        foreach (var d in Hotkeys) if (IsWindowHotkey(d.Id)) add(HotkeyRow(d));
                        break;
                    case "keys-prompter":
                        foreach (var d in Hotkeys) if (d.Prompter) add(HotkeyRow(d));
                        break;
                    case "about":
                        add(VersionRow(Button("GitHub", false, delegate { OpenUrl("https://github.com/odlaver/tepi"); })));
                        add(UpdateRow());
                        var notes = WhatsNew.For(AppVersion);
                        if (notes != null) add(Row(Lang.T("Apa yang baru"), Lang.F("Ringkasan Tepi {0}", AppVersion), Button(Lang.T("Lihat"), false, delegate { island.ShowWhatsNew(this, new List<WhatsNew.Note> { notes }); })));
                        add(Row(Lang.T("Tur Tepi"), Lang.T("Kenalan lagi dengan fitur utama Tepi"), Button(Lang.T("Mulai tur"), false, delegate { Close(); island.StartTour(); })));
                        add(Row(Lang.T("Tur Pengaturan"), Lang.T("Isi tiap bagian Pengaturan dan letaknya"), Button(Lang.T("Mulai tur"), false, StartPrefsTour)));
                        add(SubRow("beban"));
                        add(SubRow("sehat"));
                        var diag = Row(Lang.T("Info diagnostik"), Lang.T("Dock dan ikon tray, dalam bahasa Inggris. Tanpa path atau nama pengguna."), Button(Lang.T("Salin info diagnostik"), false, delegate
                        {
                            try { Clipboard.SetText(island.TrayDiagText()); }
                            catch (Exception ex) { Log.Write("salin diagnostik: " + ex.Message); }
                        }));
                        diag.Glyph = '\uE8C8';
                        add(diag);
                        add(Row(Lang.T("Layanan luar"), Lang.T("Lirik, Kulia, GitHub, cuaca, integrasi, dan layanan AI; semua bisa dimatikan"), null));
                        add(Row(Lang.T("Traktir Tepi kopi"), Lang.T("QRIS, dari bank atau e-wallet mana pun"), Button(Lang.T("Traktir"), false, delegate { ShowSupport(true); })));
                        // Hidden until the form is wired
                        if (Feedback.Ready) add(Row(Lang.T("Kirim saran"), Lang.T("Ide fitur atau masalah, langsung ke pembuat Tepi"), Button(Lang.T("Tulis…"), false, delegate { using (var f = new FeedbackWindow()) f.ShowDialog(this); })));
                        // Links as listed on the Tepi site
                        cap(Lang.T("Pembuat"));
                        var maker = Row("R. Revaldo Vabiansyah", Lang.T("Membuat dan merawat Tepi"), null);
                        maker.Glyph = '\uE77B';
                        add(maker);
                        add(Row("GitHub", "@odlaver · " + Lang.T("kode Tepi dan proyek lainnya"), Button(Lang.T("Buka profil"), false, delegate { OpenUrl("https://github.com/odlaver"); })));
                        add(Row("Instagram", "@odlavr", Button(Lang.T("Buka profil"), false, delegate { OpenUrl("https://www.instagram.com/odlavr"); })));
                        add(Row("LinkedIn", "revalaja", Button(Lang.T("Buka profil"), false, delegate { OpenUrl("https://www.linkedin.com/in/revalaja"); })));
                        break;
                    case "beban":
                        LoadRows(add, cap);
                        break;
                    case "sehat":
                        HealthRows(add, cap);
                        break;
                }
                flush();
            }

            // Check now; found build installs here
            KitRow UpdateRow()
            {
                KitRow row = null;
                KitButton b = null;
                Action show = delegate
                {
                    if (row.IsDisposed) return;
                    bool found = island.newVersion != null;
                    b.Text = found ? (island.newAsset != null ? Lang.T("Perbarui") : "GitHub") : Lang.T("Cek pembaruan");
                    b.Primary = found;
                    b.Enabled = !island.checking && !island.updating;
                    b.Width = TextRenderer.MeasureText(b.Text, b.Font).Width + (int)(32 * Ui);
                    row.Detail = island.UpdateText();
                    b.AccessibleDescription = row.Detail;
                    if (row.Parent != null) PlaceField(row);
                    b.Invalidate();
                    row.Invalidate();
                };
                b = Button(Lang.T("Cek pembaruan"), false, delegate
                {
                    if (island.newVersion != null) island.InstallUpdate();
                    else island.CheckUpdate(true);
                });
                row = Row(Lang.T("Pembaruan"), island.UpdateText(), b);
                show();
                island.UpdateChanged += show;
                row.Disposed += delegate { island.UpdateChanged -= show; };
                return row;
            }

            // Tab row: grip | icon, name, switch
            readonly Dictionary<string, Control> tabFocus = new Dictionary<string, Control>();

            KitRow TabRow(int page)
            {
                int at = Array.IndexOf(island.tabs, page);
                string name = Lang.T(PageNames[page]);
                var sw = new KitSwitch { Checked = at >= 0, Size = new Size((int)(46 * Ui), (int)(26 * Ui)) };
                sw.CheckedChanged += delegate
                {
                    if (building) return;
                    var list = new List<int>(island.tabs);
                    if (sw.Checked && !list.Contains(page)) list.Add(page);
                    else if (!sw.Checked && list.Count > 1) list.Remove(page);
                    island.SetLayout("panel.tabs", island.TabIds(list));
                    Preview();
                    RefillTabs(page + "sw", true, true);
                };
                tabFocus[page + "sw"] = sw;
                var r = Row(name, null, sw);
                r.Lead = 38;
                if (at < 0) return r;
                r.Divider = true;
                var grip = new TabGrip { Size = new Size((int)(30 * Ui), (int)(30 * Ui)), AccessibleName = Lang.F("Urutan {0}", name), AccessibleDescription = Lang.T("Seret, atau tekan panah atas dan bawah") };
                grip.Location = new Point((int)(5 * Ui), (r.Height - grip.Height) / 2);
                grip.Dropped = to => MoveTabTo(page, to);
                grip.Nudge = step => MoveTabTo(page, at + step);
                r.Controls.Add(grip);
                tabFocus[page + "grip"] = grip;
                return r;
            }

            // Screen sketch; the slider below follows the pick
            KitRow PlaceRow()
            {
                var picker = new PlacePicker { Selected = island.placeMode, Size = new Size((int)(212 * Ui), (int)(104 * Ui)) };
                var row = Row(Lang.T("Letak"), Lang.T(PlaceNames[island.placeMode]), picker);
                row.Height = (int)(128 * Ui);
                row.Glyph = '\uE759';
                picker.AccessibleName = Lang.T("Letak");
                picker.Changed += i =>
                {
                    if (building) return;
                    island.SetPlace(i);
                    row.Detail = Lang.T(PlaceNames[i]);
                    row.Invalidate();
                    RefillTabs("place", false, true);
                };
                tabFocus["place"] = picker;
                return row;
            }

            // Card row: grip | icon, name, note, switch
            KitRow CardRow(HomeCard card)
            {
                int at = Array.IndexOf(island.homeCards, card);
                string name = Lang.T(HomeNames[(int)card]), key = "h" + (int)card;
                var sw = new KitSwitch { Checked = at >= 0, Size = new Size((int)(46 * Ui), (int)(26 * Ui)) };
                sw.CheckedChanged += delegate
                {
                    if (building) return;
                    var list = new List<HomeCard>(island.homeCards);
                    if (sw.Checked && !list.Contains(card)) list.Add(card);
                    else if (!sw.Checked) list.Remove(card);
                    island.SetHomeCards(list);
                    Preview(PageHome);
                    RefillTabs(key + "sw", true, true);
                };
                tabFocus[key + "sw"] = sw;
                var r = Row(name, Lang.T(HomeNotes[(int)card]), sw);
                r.Glyph = HomeGlyphs[(int)card];
                r.Lead = 38;
                if (at < 0) return r;
                r.Divider = true;
                var grip = new TabGrip { Size = new Size((int)(30 * Ui), (int)(30 * Ui)), AccessibleName = Lang.F("Urutan {0}", name), AccessibleDescription = Lang.T("Seret, atau tekan panah atas dan bawah") };
                grip.Location = new Point((int)(5 * Ui), (r.Height - grip.Height) / 2);
                grip.Dropped = to => MoveCardTo(card, to);
                grip.Nudge = step => MoveCardTo(card, at + step);
                r.Controls.Add(grip);
                tabFocus[key + "grip"] = grip;
                return r;
            }

            void MoveCardTo(HomeCard card, int to)
            {
                var list = new List<HomeCard>(island.homeCards);
                int i = list.IndexOf(card);
                if (i < 0 || to < 0 || to >= list.Count || to == i) return;
                list.RemoveAt(i);
                list.Insert(to, card);
                island.SetHomeCards(list);
                Preview(PageHome);
                RefillTabs("h" + (int)card + "grip");
            }

            void MoveTabTo(int page, int to)
            {
                var list = new List<int>(island.tabs);
                int i = list.IndexOf(page);
                if (i < 0 || to < 0 || to >= list.Count || to == i) return;
                list.RemoveAt(i);
                list.Insert(to, page);
                island.SetLayout("panel.tabs", island.TabIds(list));
                Preview();
                RefillTabs(page + "grip");
            }

            // Rebuild rows; scroll and focus stay, moved rows glide
            void RefillTabs(string focusKey) { RefillTabs(focusKey, true, false); }

            Timer refill;

            void RefillTabs(string focusKey, bool glide, bool afterKnob)
            {
                bool refocus = ContainsFocus;
                Action run = delegate
                {
                    if (IsDisposed) return;
                    var at = content.AutoScrollPosition;
                    var tops = new Dictionary<string, int>();
                    foreach (Control c in content.Controls)
                    {
                        var g = c as KitGroup;
                        if (g == null) continue;
                        foreach (Control r in g.Controls) { var kr = r as KitRow; if (kr != null) tops[kr.Title + "|" + kr.Detail] = g.Top + kr.Top; }
                    }
                    Fill(glide ? Instant : Soft);
                    if (glide) content.AutoScrollPosition = new Point(-at.X, -at.Y);
                    var moved = new List<KitRow>();
                    var was = new List<int>();
                    if (glide)
                        foreach (Control c in content.Controls)
                        {
                            var g = c as KitGroup;
                            if (g == null) continue;
                            foreach (Control r in g.Controls)
                            {
                                var kr = r as KitRow;
                                int old;
                                if (kr != null && tops.TryGetValue(kr.Title + "|" + kr.Detail, out old) && old - g.Top != kr.Top) { moved.Add(kr); was.Add(old - g.Top); }
                            }
                        }
                    KitSlide.Rows(moved, was);
                    Control f;
                    if (refocus && tabFocus.TryGetValue(focusKey, out f) && f.Visible) f.Focus();
                };
                if (refill != null) { refill.Stop(); refill.Dispose(); refill = null; }
                if (!afterKnob || Anim.Reduced) { BeginInvoke(run); return; }
                // The switch finishes its slide first
                refill = new Timer { Interval = 150 };
                refill.Tick += delegate { refill.Stop(); refill.Dispose(); refill = null; run(); };
                refill.Start();
            }

            // Six-dot handle: drag, or arrow keys
            class TabGrip : KitControl
            {
                public Action<int> Dropped, Nudge;
                KitRow row;
                List<KitRow> peers;
                int grabY, startTop, baseTop, slot, target;
                bool dragging;

                readonly List<KitRow> glideRows = new List<KitRow>();
                readonly List<int> glideTo = new List<int>();
                readonly Func<float, bool> glide;
                Action settled;

                public TabGrip() { Cursor = Cursors.SizeNS; glide = Settle; }

                // Peers ease toward their slot instead of jumping
                void Aim(KitRow r, int top)
                {
                    if (Anim.Reduced) { r.Top = top; return; }
                    int i = glideRows.IndexOf(r);
                    if (i < 0) { glideRows.Add(r); glideTo.Add(top); } else glideTo[i] = top;
                    KitMotion.Run(glide);
                }

                bool Settle(float dt)
                {
                    float k = 1 - (float)Math.Exp(-dt / (0.045f * Anim.Pace));
                    for (int i = glideRows.Count - 1; i >= 0; i--)
                    {
                        var r = glideRows[i];
                        int d = glideTo[i] - (r.IsDisposed ? glideTo[i] : r.Top);
                        if (d == 0) { glideRows.RemoveAt(i); glideTo.RemoveAt(i); continue; }
                        int mv = (int)Math.Round(d * k);
                        if (mv == 0) mv = Math.Sign(d);
                        r.Top += mv;
                        if (r.Parent != null) r.Parent.Invalidate();
                    }
                    if (glideRows.Count > 0) return true;
                    var done = settled;
                    settled = null;
                    if (done != null) done();
                    return false;
                }

                protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }

                protected override void OnKeyDown(KeyEventArgs e)
                {
                    base.OnKeyDown(e);
                    if ((e.KeyCode != Keys.Up && e.KeyCode != Keys.Down) || Nudge == null) return;
                    e.Handled = true;
                    Nudge(e.KeyCode == Keys.Up ? -1 : 1);
                }

                static bool Shown(KitRow r)
                {
                    foreach (Control c in r.Controls) if (c is TabGrip) return true;
                    return false;
                }

                // Group space: scrolling keeps the row under the pointer
                int GroupY(MouseEventArgs e) { return row.Parent.PointToClient(PointToScreen(e.Location)).Y; }

                protected override void OnMouseDown(MouseEventArgs e)
                {
                    base.OnMouseDown(e);
                    if (e.Button != MouseButtons.Left || Parent == null) return;
                    row = Parent as KitRow;
                    if (row == null || row.Parent == null) return;
                    peers = new List<KitRow>();
                    foreach (Control c in row.Parent.Controls)
                    {
                        var r = c as KitRow;
                        if (r != null && Shown(r)) peers.Add(r);
                    }
                    peers.Sort((a, b) => a.Top.CompareTo(b.Top));
                    slot = target = peers.IndexOf(row);
                    baseTop = peers[0].Top;
                    startTop = row.Top;
                    grabY = GroupY(e);
                    dragging = true;
                    Capture = true;
                    row.BringToFront();
                    Lift(true);
                }

                protected override void OnMouseMove(MouseEventArgs e)
                {
                    base.OnMouseMove(e);
                    if (!dragging) return;
                    int h = row.Height, max = baseTop + (peers.Count - 1) * h;
                    int top = Math.Max(baseTop, Math.Min(max, startTop + GroupY(e) - grabY));
                    row.Top = top;
                    target = Math.Max(0, Math.Min(peers.Count - 1, (top - baseTop + h / 2) / h));
                    // Others close ranks around the gap
                    int k = 0;
                    foreach (var p in peers)
                    {
                        if (p == row) continue;
                        if (k == target) k++;
                        Aim(p, baseTop + k * h);
                        k++;
                    }
                    row.Parent.Invalidate();
                }

                protected override void OnMouseUp(MouseEventArgs e)
                {
                    base.OnMouseUp(e);
                    Drop();
                }

                protected override void OnMouseCaptureChanged(EventArgs e)
                {
                    base.OnMouseCaptureChanged(e);
                    if (!Capture) Drop();
                }

                void Drop()
                {
                    if (!dragging) return;
                    dragging = false;
                    Capture = false;
                    Lift(false);
                    int to = target;
                    bool moved = to != slot && Dropped != null;
                    if (Anim.Reduced) { row.Top = baseTop + to * row.Height; if (moved) Dropped(to); return; }
                    // The row settles into its slot, then the page rebuilds
                    settled = moved ? new Action(delegate { Dropped(to); }) : null;
                    Aim(row, baseTop + to * row.Height);
                }

                // Held row takes the hover tint
                void Lift(bool on)
                {
                    row.BackColor = on ? KitInk.Hover : Color.Transparent;
                    row.Invalidate(true);
                }

                protected override void OnPaint(PaintEventArgs e)
                {
                    var g = e.Graphics;
                    KitInk.Smooth(g);
                    g.Clear(KitInk.Under(this));
                    float s = Ui, cx = Width / 2f, cy = Height / 2f, d = 3f * s;
                    if (Hovered && !dragging) Fill(g, new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), Height / 2f, KitInk.Line);
                    using (var b = new SolidBrush(dragging || Hovered || Focused ? KitInk.Text : KitInk.Sub))
                        for (int x = -1; x <= 1; x += 2)
                            for (int y = -1; y <= 1; y++)
                                g.FillEllipse(b, cx + x * 3f * s - d / 2, cy + y * 5f * s - d / 2, d, d);
                    Ring(g, new RectangleF(1, 1, Width - 2, Height - 2), Height / 2f);
                }
            }

            Control StartupSwitch()
            {
                var s = new KitSwitch { Size = new Size((int)(46 * Ui), (int)(26 * Ui)) };
                try { s.Checked = AutoStart.Enabled; } catch (Exception) { }
                s.CheckedChanged += delegate { if (building) return; try { AutoStart.Enabled = s.Checked; } catch (Exception ex) { Log.Write("autostart: " + ex.Message); } };
                return s;
            }

            Control AgentButton(bool present, bool on, Action act)
            {
                var b = Button(on ? Lang.T("Lepas") : Lang.T("Hubungkan"), !on && present, act);
                b.Enabled = present;
                return b;
            }

            protected override void Dispose(bool disposing) { if (disposing) preview.Dispose(); base.Dispose(disposing); }
        }

        // Settings sidebar: icon, name; arrows move
        class SideList : KitControl
        {
            public List<string[]> Items = new List<string[]>();
            // One heading per group, above its first row
            public string[] Headers = new string[0];
            string selected = "";
            public string Selected { get { return selected; } set { if (selected == value) return; selected = value; Invalidate(); } }
            public event Action<string> Picked;
            int hover = -1;

            // The pill glides between rows; the hover pill follows the pointer
            readonly Spring pillY = new Spring(0, 1, 1, 0.01f), hoverY = new Spring(0, 1, 1, 0.01f);
            readonly Glide hoverA = new Glide(0.07f);
            readonly Func<float, bool> step;
            bool pillSet;
            float goal;

            public SideList() { step = Step; }

            void Go()
            {
                if (Anim.Reduced) { pillY.Snap(pillY.Target); hoverY.Snap(hoverY.Target); hoverA.Snap(hoverA.Target); scroll = goal; Invalidate(); }
                else KitMotion.Run(step);
            }

            bool Step(float dt)
            {
                if (IsDisposed) return false;
                pillY.Step(dt);
                hoverY.Step(dt);
                bool a = hoverA.Step(dt);
                scroll += (goal - scroll) * (1 - (float)Math.Exp(-dt / (0.07f * Anim.Pace)));
                bool b = Math.Abs(goal - scroll) > 0.5f;
                if (!b) scroll = goal;
                Invalidate();
                return a || b || !pillY.Settled || !hoverY.Settled;
            }

            float RowH { get { return 32 * Ui; } }

            static int GroupOf(string[] item) { return item.Length > 3 ? int.Parse(item[3]) : 0; }

            // Groups sit apart under their heading
            RectangleF Cell(int i)
            {
                float s = Ui;
                int group = GroupOf(Items[i]);
                return new RectangleF(10 * s, 6 * s + i * RowH + (group * GroupGap + HeadsThrough(group) * HeaderDip) * s - scroll, Width - 20 * s, RowH - 2 * s);
            }

            const float GroupGap = 8, HeaderDip = 26;

            string HeaderOf(int group) { return group < Headers.Length ? Headers[group] ?? "" : ""; }

            // Headings above this group, its own included
            int HeadsThrough(int group)
            {
                int n = 0;
                for (int g = 0; g <= group; g++) if (HeaderOf(g).Length > 0) n++;
                return n;
            }

            // Short screens: the list scrolls
            float scroll;

            float MaxScroll()
            {
                if (Items.Count == 0) return 0;
                return Math.Max(0, Cell(Items.Count - 1).Bottom + scroll + 14 * Ui - Height);
            }

            void ScrollTo(float v)
            {
                v = Math.Max(0, Math.Min(MaxScroll(), v));
                if (v == goal && v == scroll) return;
                goal = v;
                if (Anim.Reduced || !IsHandleCreated) { scroll = v; Invalidate(); }
                else Go();
            }

            // Arrow keys keep the pick in view
            void Reveal(int i)
            {
                if (i < 0 || i >= Items.Count) return;
                var c = Cell(i);
                float top = c.Top + scroll - goal, bottom = c.Bottom + scroll - goal;
                if (top < 0) ScrollTo(goal + top - 6 * Ui);
                else if (bottom > Height) ScrollTo(goal + bottom - Height + 6 * Ui);
            }

            protected override void OnMouseWheel(MouseEventArgs e)
            {
                base.OnMouseWheel(e);
                ScrollTo(goal - e.Delta / 120f * RowH * 1.5f);
            }

            protected override void OnResize(EventArgs e) { base.OnResize(e); ScrollTo(goal); RevealSelected(); }

            public void RevealSelected() { Reveal(IndexOf(Selected)); }

            int IndexOf(string id) { for (int i = 0; i < Items.Count; i++) if (Items[i][0] == id) return i; return -1; }

            void Pick(int i)
            {
                if (i < 0 || i >= Items.Count) return;
                Selected = Items[i][0];
                Reveal(i);
                Invalidate();
                AccessibilityNotifyClients(AccessibleEvents.Selection, i);
                var h = Picked;
                if (h != null) h(Selected);
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                int h = -1;
                for (int i = 0; i < Items.Count; i++) if (Cell(i).Contains(e.Location)) h = i;
                if (h != hover) { hover = h; Invalidate(); }
            }

            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = -1; Invalidate(); }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                base.OnMouseUp(e);
                for (int i = 0; i < Items.Count; i++) if (Cell(i).Contains(e.Location)) { Pick(i); return; }
            }

            protected override bool IsInputKey(Keys key) { return key == Keys.Up || key == Keys.Down || base.IsInputKey(key); }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                int at = IndexOf(Selected);
                if (e.KeyCode == Keys.Up) Pick(Math.Max(0, at - 1));
                else if (e.KeyCode == Keys.Down) Pick(Math.Min(Items.Count - 1, at + 1));
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                KitInk.Smooth(g);
                g.Clear(KitInk.Side);
                float s = Ui;
                int at = IndexOf(Selected);
                if (at >= 0)
                {
                    float want = Cell(at).Y + scroll;
                    if (!pillSet || Anim.Reduced) { pillY.Snap(want); pillSet = true; }
                    else if (pillY.Target != want) { Springs.Tune(pillY, 0.3f, 0.9f); pillY.Target = want; Go(); }
                }
                bool wantHover = hover >= 0 && hover != at;
                if (wantHover)
                {
                    float hy = Cell(hover).Y + scroll;
                    if (hoverA.Value < 0.03f || Anim.Reduced) hoverY.Snap(hy);
                    else if (hoverY.Target != hy) { Springs.Tune(hoverY, 0.2f, 1f); hoverY.Target = hy; Go(); }
                }
                float ha = wantHover ? 1 : 0;
                if (hoverA.Target != ha) { hoverA.Target = ha; Go(); }
                if (hoverA.Value > 0.01f) Fill(g, new RectangleF(10 * s, hoverY.Value - scroll, Width - 20 * s, RowH - 2 * s), 9 * s, Ink.A(Ink.Mix(KitInk.Side, KitInk.Hover, 0.5f), hoverA.Value));
                if (at >= 0) Fill(g, new RectangleF(10 * s, pillY.Value - scroll, Width - 20 * s, RowH - 2 * s), 9 * s, KitInk.Hover);
                using (var f = new Font(Ink.MenuFamily, 13.5f * s, GraphicsUnit.Pixel))
                using (var head = new Font(Ink.MenuFamily, 11.5f * s, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var icons = new Font(Ink.IconFamily, 14f * s, GraphicsUnit.Pixel))
                    for (int i = 0; i < Items.Count; i++)
                    {
                        var c = Cell(i);
                        int group = GroupOf(Items[i]);
                        // First row of a group: its heading above
                        if ((i == 0 || GroupOf(Items[i - 1]) != group) && HeaderOf(group).Length > 0)
                            KitInk.Draw(g, HeaderOf(group), head, KitInk.Sub, new RectangleF(c.X + 10 * s, c.Y - HeaderDip * s + 4 * s, c.Width - 10 * s, HeaderDip * s - 6 * s), ContentAlignment.MiddleLeft);
                        // Ink warms as the pill passes under it
                        float near = at >= 0 ? Ease.Clamp01(1 - Math.Abs(pillY.Value - (c.Y + scroll)) / RowH) : 0;
                        var ink = Ink.Mix(KitInk.Sub, KitInk.Text, near);
                        KitInk.Draw(g, Items[i][2], icons, ink, new RectangleF(c.X + 8 * s, c.Y, 22 * s, c.Height), ContentAlignment.MiddleCenter);
                        KitInk.Draw(g, Items[i][1], f, ink, new RectangleF(c.X + 38 * s, c.Y, c.Width - 44 * s, c.Height), ContentAlignment.MiddleLeft);
                    }
                if (at >= 0) Ring(g, Cell(at), 9 * s);
            }

            protected override AccessibleObject CreateAccessibilityInstance() { return new Access(this); }

            class Access : ControlAccessibleObject
            {
                readonly SideList owner;
                public Access(SideList owner) : base(owner) { this.owner = owner; }
                public override AccessibleRole Role { get { return AccessibleRole.PageTabList; } }
                public override int GetChildCount() { return owner.Items.Count; }
                public override AccessibleObject GetChild(int i) { return new Item(owner, i); }
            }

            class Item : AccessibleObject
            {
                readonly SideList owner;
                readonly int index;
                public Item(SideList owner, int index) { this.owner = owner; this.index = index; }
                public override string Name { get { return owner.Items[index][1]; } }
                // Readers hear the group's heading too
                public override string Description { get { return owner.HeaderOf(GroupOf(owner.Items[index])); } }
                public override AccessibleRole Role { get { return AccessibleRole.PageTab; } }
                public override AccessibleObject Parent { get { return owner.AccessibilityObject; } }
                public override AccessibleStates State { get { return AccessibleStates.Selectable | (owner.Items[index][0] == owner.Selected ? AccessibleStates.Selected : 0); } }
                public override Rectangle Bounds { get { return owner.RectangleToScreen(Rectangle.Round(owner.Cell(index))); } }
                public override void DoDefaultAction() { owner.Pick(index); }
            }
        }
    }
}
