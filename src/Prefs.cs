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
            // Lent to a tour: that ends first
            if (turRowWin != null || (prefs != null && prefs.StageAway)) CloseTour();
            if (prefs != null && !prefs.IsDisposed)
            {
                if (!prefs.Visible) prefs.Show();
                DeskPlace.Bring(prefs);
                return;
            }
            prefs = new PrefsWindow(this);
            prefs.Show();
            DeskPlace.Bring(prefs);
            if (stage != null) Kick();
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
            PrayText();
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
            if (prefs != null && !prefs.IsDisposed) prefs.Relayout();
            if (chatWin != null && !chatWin.IsDisposed) chatWin.Relayout();
            if (dockWin != null) dockWin.Changed();
            Repaint();
        }

        void SetAccentHex(string hex)
        {
            settings.Set("accent", hex);
            settings.Save();
            Ink.SetAccent(hex);
            albumAccentFor = null;
            albumTinted = false;
            AlbumAccent();
            Repaint();
        }

        void SetFlag(string key, bool on)
        {
            settings.Set(key, on);
            settings.Save();
            if (key == "notif") notifWatcher.Enabled = NotifOn;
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
            if (key == "material") GlassCameOrWent();
            else if (key == "glass.island" || key == "glass.dock") { LiquidLook.Read(settings); Repaint(); }
            else if (key.StartsWith("text.", StringComparison.Ordinal)) ApplyText();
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
            Kick();
        }

        // Open the panel while layout is being tuned
        void PreviewLayout(bool on)
        {
            if (StageOn) return;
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
            string section = "mulai", beforeSearch = "mulai";
            readonly KitText search = new KitText();
            readonly SmoothPanel content = new SmoothPanel();
            KitVeil veil;
            bool builtLight;
            readonly Timer later = new Timer { Interval = 150 };
            const int Instant = 0, Slide = 1, Soft = 2;
            readonly SideList side = new SideList();
            bool building;

            [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);
            [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr hwnd, string app, string idList);

            public PrefsWindow(Island island)
            {
                this.island = island;
                settings = island.settings;
                Text = Lang.T("Pengaturan Tepi");
                StartPosition = FormStartPosition.Manual;
                Icon = island.tray != null ? island.tray.Icon : null;
                // Reopen on the last page
                section = beforeSearch = Resolve(settings.Get("prefs.last", "mulai"));
                FormClosed += delegate { settings.Save(); };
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
                    section = id;
                    building = true;
                    search.Text = "";
                    building = false;
                    guideFrom = null;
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
                // Opened by the tour: no offers
                if (staged) { StageDim(); return; }
                if (settings.GetInt("prefs.visits", 0) < SupportVisit) settings.Set("prefs.visits", settings.GetInt("prefs.visits", 0) + 1);
                BeginInvoke(new Action(delegate { island.OfferWhatsNew(this); MaybeSupport(); }));
            }

            // Back from Windows settings: recheck
            protected override void OnActivated(EventArgs e)
            {
                base.OnActivated(e);
                if (section == "siap" && IsHandleCreated && SiapSig() != siapSig) Rebuild();
            }

            public void Go(string id)
            {
                string spot;
                section = Resolve(id, out spot);
                if (id == "panduan") { guideQuery = ""; guideFeature = null; }
                building = true;
                search.Text = "";
                building = false;
                if (!IsHandleCreated) return;
                Fill(Slide);
                side.RevealSelected();
                if (spot != null) Spot(Lang.T(spot));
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

            protected override void OnResize(EventArgs e) { base.OnResize(e); jelasScroll = true; if (IsHandleCreated) { Place(); Fill(); } }

            // Layout must not move the page
            protected override void AdjustFormScrollbars(bool shown) { }

            public override void Relayout()
            {
                BackColor = KitInk.Window;
                Native.DarkFrame(Handle, !Ink.Light);
                // Scrollbar follows the theme
                try { SetWindowTheme(content.Handle, Ink.Light ? "Explorer" : "DarkMode_Explorer", null); } catch (Exception) { }
                Text = Lang.T("Pengaturan Tepi");
                side.Items = new List<string[]>();
                foreach (var p in Sections) side.Items.Add(new[] { p[0], Lang.T(p[1]), p[2], p[3] });
                side.Headers = Array.ConvertAll(SideHeads, h => h.Length > 0 ? Lang.T(h) : "");
                side.Selected = SideId(section);
                bool restyled = builtLight != Ink.Light;
                search.Font = UiFont(13f);
                search.BackColor = KitInk.Line;
                search.ForeColor = KitInk.Text;
                // Hint stays while focused
                search.Cue = Lang.T("Cari pengaturan");
                TeksJelas();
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
                PlaceJelas();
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
                    if (stageSearch) using (var pen = new Pen(KitInk.Accent, 2f * Ui)) e.Graphics.DrawPath(pen, path);
                }
                // Magnifier leads the field
                using (var icons = new Font(Ink.IconFamily, 13f * Ui, GraphicsUnit.Pixel))
                    KitInk.Draw(e.Graphics, "\uE721", icons, KitInk.Sub, new RectangleF(r.X + 5 * Ui, r.Y, 24 * Ui, r.Height), ContentAlignment.MiddleCenter);
            }

            // Page builder: title, then groups of rows

            float y;
            int rowW;

            // Up to three pages by name
            int PageHits(CariBaris look)
            {
                var rows = new List<KitRow>();
                Action<string, string[]> take = (id, p) =>
                {
                    if (rows.Count < 3 && look.Names(Lang.T(p[1]))) rows.Add(Link(Lang.T(p[1]), Lang.T(p[4]), p[2][0], delegate { BeginInvoke(new Action(delegate { Go(id); })); }));
                };
                foreach (var p in Sections) take(p[0], p);
                foreach (var p in SubPages) if (!Live(p[0])) take(p[0], p);
                if (rows.Count == 0) return 0;
                Caption(Lang.T("Halaman yang cocok"));
                Group(rows);
                return rows.Count;
            }

            // Row texts, kept while searching
            List<KeyValuePair<string, List<CariBaris.Teks>>> indeks;

            void ReadRows()
            {
                indeks = new List<KeyValuePair<string, List<CariBaris.Teks>>>();
                foreach (var id in SearchPages())
                {
                    var rows = new List<KitRow>();
                    Build(id, rows, false);
                    indeks.Add(new KeyValuePair<string, List<CariBaris.Teks>>(id, rows.ConvertAll(r => cariBaris.Read(r, id, PlaceName(id)))));
                    foreach (var r in rows) r.Dispose();
                }
            }

            // Best rows first, then wider
            int FindRows(string q)
            {
                GuideData();
                if (cariBaris == null) { cariBaris = new CariBaris(guideAll); indeks = null; }
                if (indeks == null) ReadRows();
                int named = PageHits(cariBaris.For(q, 0));
                var best = new List<KeyValuePair<int, int>>();
                var hits = new List<int>[indeks.Count];
                for (int level = 0; level < 3 && best.Count == 0; level++)
                {
                    var look = cariBaris.For(q, level);
                    for (int p = 0; p < indeks.Count; p++)
                    {
                        int top = 0;
                        hits[p] = new List<int>();
                        for (int i = 0; i < indeks[p].Value.Count; i++)
                        {
                            int v = look.Score(indeks[p].Value[i]);
                            if (v == 0) continue;
                            hits[p].Add(i);
                            top = Math.Max(top, v);
                        }
                        if (top > 0) best.Add(new KeyValuePair<int, int>(top * 100 - p, p));
                    }
                }
                best.Sort((a, b) => b.Key.CompareTo(a.Key));
                int found = 0;
                foreach (var b in best)
                {
                    string id = indeks[b.Value].Key;
                    var text = indeks[b.Value].Value;
                    var rows = new List<KitRow>();
                    Build(id, rows, false);
                    // Options appeared or left meanwhile
                    bool same = rows.Count == text.Count && hits[b.Value].TrueForAll(i => rows[i].Title == text[i].Title);
                    var show = same ? hits[b.Value].ConvertAll(i => rows[i]) : rows.FindAll(r => text.Exists(t => t.Title == r.Title) && hits[b.Value].Exists(i => text[i].Title == r.Title));
                    if (!same) indeks[b.Value] = new KeyValuePair<string, List<CariBaris.Teks>>(id, rows.ConvertAll(r => cariBaris.Read(r, id, PlaceName(id))));
                    foreach (var r in rows) if (!show.Contains(r)) r.Dispose();
                    if (show.Count == 0) continue;
                    found += show.Count;
                    Caption(PlaceName(id));
                    Group(show);
                }
                return found + named;
            }

            void Fill(int mode = Instant)
            {
                if (!IsHandleCreated) return;
                var keep = content.AutoScrollPosition;
                int below = mode == Soft && tail != null ? tail.Height : 0;
                KitVeil cover = null;
                if (mode != Instant && content.Controls.Count > 0) cover = Selubung(veil);
                else if (veil != null) veil.Finish();
                veil = cover;
                builtLight = Ink.Light;
                building = true;
                content.SuspendLayout();
                var old = new List<Control>();
                foreach (Control c in content.Controls) old.Add(c);
                var held = HoldFocus();
                content.Controls.Clear();
                foreach (var c in old) c.Dispose();
                content.AutoScrollPosition = Point.Empty;
                tabFocus.Clear();
                if (section != foldPage) { openFolds.Clear(); foldPage = section; }
                // Outer width: the old page's scrollbar must not narrow rows
                rowW = content.Width - (int)(56 * Ui) - SystemInformation.VerticalScrollBarWidth;
                if (section != "search") indeks = null;
                y = 22 * Ui;
                if (section == "search")
                {
                    string q = search.Text.Trim();
                    Heading(Lang.F("Hasil untuk \"{0}\"", q));
                    int found = FindRows(q);
                    found += GuideUnderSearch(q);
                    if (found == 0) Caption(Lang.T("Tidak ada yang cocok"));
                }
                else if (IsGuide(section)) GuidePage();
                else
                {
                    // Tour visits are not remembered
                    if (jelas == null && !staged) settings.Set("prefs.last", section);
                    side.Selected = SideId(section);
                    side.Invalidate();
                    Head(section);
                    Offer();
                    Build(section, new List<KitRow>(), true);
                    Kaki();
                }
                // Room under the group, or tour card
                int room = jelas == null ? (int)(16 * Ui) : Math.Max(below, jelas.Height + (int)(40 * Ui));
                var spacer = new Panel { Location = new Point(0, (int)y), Size = new Size(1, room), BackColor = KitInk.Window };
                content.Controls.Add(spacer);
                tail = spacer;
                content.ResumeLayout();
                // Rows without a handle never scroll
                if (!Visible) foreach (Control c in content.Controls) GC.KeepAlive(c.Handle);
                if (IsGuide(section)) GuideShown();
                if (mode == Soft) content.AutoScrollPosition = new Point(-keep.X, -keep.Y);
                LightJelas();
                if (staged) StageLight();
                building = false;
                ReturnFocus(held);
                if (cover != null) cover.Play(mode == Slide ? 0.3f : 0.18f, mode == Slide ? 12 * Ui : 0);
            }

            SupportWindow support;

            const int SupportVisit = 5;

            // Asked once, on the fifth visit
            void MaybeSupport()
            {
                if (Paket.Ada || IsDisposed || !Visible || jelas != null || OwnedForms.Length > 0 || settings.GetBool("support.asked", false) || settings.GetInt("prefs.visits", 0) < SupportVisit) return;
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
                if (Paket.Ada || jelas != null || staged || settings.GetBool("support.row", false)) return;
                if (!settings.GetBool("support.asked", false) && settings.GetInt("prefs.visits", 0) < SupportVisit) return;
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

            // Head: title, or "Parent > Page"
            void Head(string page)
            {
                var sub = SubPage(page);
                string[] sec = sub;
                if (sec == null) foreach (var p in Sections) if (p[0] == page) sec = p;
                var head = new PageHeader
                {
                    Glyph = sec[2][0],
                    Title = Lang.T(sec[1]),
                    Crumb = sub != null ? PageName(sub[3]) : null,
                    Note = Lang.T(sec[4]),
                };
                head.AccessibleName = sub != null ? head.Crumb + ", " + head.Title : head.Title;
                head.AccessibleDescription = head.Note;
                head.Back += delegate { GoUp(); };
                int more;
                using (var f = UiFont(13f))
                {
                    head.NoteLines = Math.Min(3, LinesIn(head.Note, f, (rowW - 68 * Ui) / 1.04f));
                    more = (head.NoteLines - 1) * f.Height;
                }
                using (var f = UiFont(14f))
                    head.Below = head.Crumb != null && head.Note.Length > 0 && TextRenderer.MeasureText(head.Crumb, f).Width + TextRenderer.MeasureText(head.Title, f).Width > (rowW - 108 * Ui) / 1.12f;
                if (head.Below) more += (int)(20 * Ui);
                head.SetBounds((int)(28 * Ui), (int)y, rowW, (int)(60 * Ui) + more);
                int extra = more + TombolJelas(head, page, more);
                content.Controls.Add(head);
                tabFocus["head"] = head;
                y += 78 * Ui + extra;
            }

            // Into a sub page; keyboard follows
            void Open(string id)
            {
                bool keys = !KitInk.ByMouse;
                section = id;
                Fill(Slide);
                Control head;
                if (keys && tabFocus.TryGetValue("head", out head)) head.Focus();
            }

            // Another page, at one row
            void OpenAt(string id, string spot)
            {
                section = id;
                Fill(Slide);
                side.RevealSelected();
                Spot(Lang.T(spot));
            }

            // Back to the parent page
            void GoUp()
            {
                string parent = ParentOf(section);
                if (parent == null || section == "search") return;
                string from = PageName(section);
                section = parent;
                Fill(Slide);
                // Back on the row it came from
                foreach (Control c in content.Controls)
                    foreach (Control r in c.Controls)
                    {
                        var nav = r as NavRow;
                        if (nav != null && nav.AccessibleName == from) { nav.Focus(); return; }
                    }
            }

            protected override bool ProcessCmdKey(ref Message msg, Keys keys)
            {
                if (keys == (Keys.Alt | Keys.Left)) { if (!GuideBack()) GoUp(); return true; }
                if (JelasEscape(keys) || GuideKey(keys)) return true;
                return base.ProcessCmdKey(ref msg, keys);
            }

            // Page head; a breadcrumb's first part leads back
            class PageHeader : KitControl
            {
                public char Glyph;
                public string Title = "", Note = "", Crumb;
                public int NoteLines = 1;
                // Narrow: the parent gets its own line
                public bool Below;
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
                    bool under = Below;
                    using (var big = new Font(Ink.MenuFamily, 24f * s, GraphicsUnit.Pixel))
                    {
                        var flags = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
                        float own = TextRenderer.MeasureText(g, Title, big, Size.Empty, flags).Width;
                        if (Crumb != null && !Below)
                        {
                            float words = own + TextRenderer.MeasureText(g, Crumb, big, Size.Empty, flags).Width;
                            // GDI+ draws wider than GDI measures
                            float room = (Width - 68 * s - 40 * s) / 1.12f;
                            if (words > room) px = Math.Max(14f, 24f * room / words);
                            // Too small: the parent goes below
                            under = px < 19f && Note.Length == 0;
                        }
                        if (Crumb == null || under) px = Math.Min(24f, Math.Max(16f, 24f * (Width - 68 * s) / 1.12f / own));
                    }
                    using (var tf = new Font(Ink.MenuFamily, px * s, GraphicsUnit.Pixel))
                    {
                        float x = 68 * s;
                        // Alone, the title centres on the tile
                        var line = new RectangleF(x, (Note.Length > 0 || under ? 2 : 14) * s, Width - x, 32 * s);
                        if (under)
                            using (var cf = new Font(Ink.MenuFamily, 13f * s, GraphicsUnit.Pixel))
                            {
                                int pw = TextRenderer.MeasureText(g, Crumb, cf, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width;
                                parentAt = new RectangleF(x - 6 * s, 34 * s, pw + 10 * s, 22 * s);
                                if (over.Value > 0.01f) Fill(g, parentAt, 6 * s, Ink.A(KitInk.Hover, over.Value));
                                KitInk.Draw(g, Crumb, cf, Ink.Mix(KitInk.Sub, KitInk.Text, over.Value), new RectangleF(x - 2 * s, 34 * s, pw + 4 * s, 22 * s), ContentAlignment.MiddleLeft);
                                Ring(g, parentAt, 6 * s);
                            }
                        else if (Crumb != null)
                        {
                            // Category in grey, then the page in full ink
                            int pw = TextRenderer.MeasureText(g, Crumb, tf, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width;
                            int own = TextRenderer.MeasureText(g, Title, tf, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width;
                            // The parent shortens before the page name
                            pw = Math.Min(pw, (int)Math.Max(40 * s, Width - x - 36 * s - own));
                            parentAt = new RectangleF(x - 6 * s, line.Y, pw + 10 * s, line.Height);
                            if (over.Value > 0.01f) Fill(g, parentAt, 8 * s, Ink.A(KitInk.Hover, over.Value));
                            KitInk.Draw(g, Crumb, tf, Ink.Mix(KitInk.Sub, KitInk.Text, over.Value), new RectangleF(x - 2 * s, line.Y - 2 * s, pw + 4 * s, line.Height + 4 * s), ContentAlignment.MiddleLeft);
                            x += pw + 6 * s;
                            using (var icons = new Font(Ink.IconFamily, 14f * s, GraphicsUnit.Pixel)) KitInk.Draw(g, "\uE76C", icons, KitInk.Sub, new RectangleF(x, line.Y, 20 * s, line.Height), ContentAlignment.MiddleCenter);
                            x += 26 * s;
                            Ring(g, parentAt, 8 * s);
                        }
                        // Taller box keeps descenders whole
                        KitInk.Draw(g, Title, tf, KitInk.Text, new RectangleF(x - 2 * s, line.Y - 2 * s, Width - x, line.Height + 4 * s), ContentAlignment.MiddleLeft);
                    }
                    float drop = Below ? 20 * s : 0;
                    using (var nf = new Font(Ink.MenuFamily, 13f * s, GraphicsUnit.Pixel))
                        if (NoteLines > 1) TextRenderer.DrawText(g, Note, nf, Rectangle.Round(new RectangleF(66 * s, 37 * s + drop, Width - 66 * s, NoteLines * nf.Height + 4 * s)), KitInk.Sub, TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                        else KitInk.Draw(g, Note, nf, KitInk.Sub, new RectangleF(68 * s, 34 * s + drop, Width - 68 * s, 22 * s), ContentAlignment.MiddleLeft);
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
                int wide = rowW - (int)(14 * Ui);
                var l = new Label { Text = text, Font = UiFont(12f), ForeColor = KitInk.Sub, BackColor = KitInk.Window, AutoSize = true, MaximumSize = new Size(wide, 0) };
                // Ink lines up with the row icons
                l.Location = new Point((int)(44 * Ui) - LabelPad(l), (int)y);
                content.Controls.Add(l);
                y += 24 * Ui + (LinesIn(text, l.Font, wide) - 1) * l.Font.Height;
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
                    Fit(r);
                    PlaceField(r);
                    g.Controls.Add(r);
                    top += r.Height;
                }
                g.Height = top;
                content.Controls.Add(g);
                y += top + 22 * Ui;
            }

            float TextLeft(KitRow r) { return ((r.Glyph != '\0' ? 56 : 16) + r.Lead) * Ui; }

            static int LinesIn(string t, Font f, float w)
            {
                if (TextRenderer.MeasureText(t, f, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width <= w) return 1;
                var box = TextRenderer.MeasureText(t, f, new Size(Math.Max(1, (int)w), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                // A single word can be too wide
                return box.Width > w ? 99 : (int)Math.Round(box.Height / (float)f.Height);
            }

            // Narrow window: wide control goes below
            void Fit(KitRow r)
            {
                bool two = r.Detail.Length > 0;
                var kind = r.GetType();
                var fold = r as KitLipat;
                if (kind != typeof(KitRow) && kind != typeof(NavRow) && kind != typeof(KitKaki) && (fold == null || fold.Guide) || r.Wraps) return;
                bool tall = r.Height != (int)((two ? 62 : 52) * Ui);
                float all = r.Width - TextLeft(r) - (16 + r.Trail) * Ui, beside = r.Field != null ? all - r.Field.Width + Slack(r.Field) + (r.Trail - 12) * Ui : all;
                using (var f = UiFont(13.5f))
                using (var d = UiFont(12f))
                {
                    int title = LinesIn(r.Title + r.Suffix, f, beside), detail = two ? LinesIn(r.Detail, d, beside) : 1;
                    if (title == 1 && detail == 1) return;
                    bool below = r.Field != null && r.Field.Width > 60 * Ui && (title > 1 || detail > 2);
                    if (below) { title = LinesIn(r.Title + r.Suffix, f, all); detail = two ? LinesIn(r.Detail, d, all) : 1; }
                    r.TitleLines = Math.Min(2, title);
                    // A long path stays on one line
                    r.DetailLines = detail > 9 ? 1 : Math.Min(4, detail);
                    if (tall && !below) return;
                    float band = (two ? below ? 56 : 62 : below ? 44 : 52) * Ui + (r.TitleLines - 1) * f.Height + (r.DetailLines - 1) * d.Height;
                    r.Height = (int)band;
                    if (!below) return;
                    r.Band = band;
                    Shrink(r.Field, (int)all);
                    r.Height = (int)(band + r.Field.Height + 12 * Ui);
                }
            }

            // Its text box gives way first
            void Shrink(Control f, int all)
            {
                int cut = f.Width - all;
                if (cut <= 0) return;
                if (f is KitSegmented || f is KitField || f is KitSlider) { f.Width = all; return; }
                Control part = null;
                foreach (Control c in f.Controls) if (part == null && (c is KitField || c is KitPopup)) part = c;
                int n = f.Controls.Count, each = n == 0 ? 0 : (cut + n - 1) / n;
                // Buttons only: each gives a little
                if (part == null && n > 1 && each <= 16 * Ui)
                {
                    for (int i = 0; i < n; i++) { f.Controls[i].Width -= each; f.Controls[i].Left -= i * each; }
                    f.Width -= n * each;
                }
                // Still too wide: the rest go below
                else if (part == null && n > 1)
                {
                    int gap = (int)(8 * Ui), x = 0, top = 0, line = f.Height;
                    foreach (Control c in f.Controls)
                    {
                        if (x > 0 && x + c.Width > all) { x = 0; top += line + gap; }
                        c.Location = new Point(x, top + (line - c.Height) / 2);
                        x += c.Width + gap;
                    }
                    f.Size = new Size(all, top + line);
                }
                if (part == null || part.Width - cut < 60 * Ui) return;
                part.Width -= cut;
                foreach (Control c in f.Controls) if (c.Left > part.Left) c.Left -= cut;
                f.Width = all;
            }

            // Empty edge right of the drawn control
            int Slack(Control f)
            {
                if (f is KitSwitch) return (int)(f.Width - 1 - 40 * f.Height / 24f);
                if (f is KitSlider) return (int)Math.Round(2 * Ui);
                if (f is PlacePicker) return (int)Math.Round(8 * Ui);
                Control last = null;
                if (f is Panel) foreach (Control c in f.Controls) if (last == null || c.Right > last.Right) last = c;
                return last != null && last.Right >= f.Width - 1 ? Slack(last) : 0;
            }

            void PlaceField(KitRow r)
            {
                if (r.Field == null) return;
                r.Field.Left = r.Band > 0 ? (int)TextLeft(r) : r.Width - r.Field.Width - (int)(16 * Ui) + Slack(r.Field);
                r.Field.Top = r.Band > 0 ? (int)r.Band : (r.Height - r.Field.Height) / 2;
                if (!r.Controls.Contains(r.Field)) r.Controls.Add(r.Field);
            }

            // Row icons by source title
            static readonly string[][] RowGlyphs =
            {
                new[] { "Gaya kaca", "\uE81E" }, new[] { "Jadwal gelap Windows", "\uE708" }, new[] { "Kepekatan island", "\uE81E" }, new[] { "Kepekatan Dock", "\uE81E" }, new[] { "Ukuran teks", "\uE8D2" }, new[] { "Ketebalan teks", "\uE8DD" }, new[] { "Kontras teks", "\uE7A1" }, new[] { "Warna aksen", "\uE790" }, new[] { "Ikuti transparansi Windows", "\uE7F4" }, new[] { "Kilau ikut kursor", "\uE781" }, new[] { "Bentuk cair", "\uEB42" }, new[] { "Mode mini", "\uE898" }, new[] { "Jeda sebelum panel terbuka", "\uE916" }, new[] { "Huruf jam", "\uE8D2" }, new[] { "Tampilan saat diam", "\uE823" }, new[] { "Geser posisi", "\uE759" }, new[] { "Monitor", "\uE7F4" }, new[] { "Lokasi", "\uE707" }, new[] { "Gelombang suara", "\uE9E9" }, new[] { "Cegah notifikasi ganda", "\uEA8F" }, new[] { "Suara agen", "\uE767" }, new[] { "Gaya gerak", "\uE7AD" }, new[] { "Tanda aplikasi terbuka", "\uE915" }, new[] { "Saat ikon membesar", "\uE71E" }, new[] { "Bar atas", "\uE737" }, new[] { "Yang ditampilkan", "\uE7F4" }, new[] { "Letak island", "\uE759" }, new[] { "Jendela lirik", "\uE8A7" }, new[] { "Latar jendela lirik", "\uE91B" }, new[] { "Terjemahan lirik", "\uE8C1" }, new[] { "Huruf latin", "\uE8D2" }, new[] { "Layar santai", "\uE823" }, new[] { "Muncul setelah", "\uE916" }, new[] { "Ikut irama", "\uE8D6" }, new[] { "Mode efisiensi saat terkunci", "\uE83E" }, new[] { "Hemat saat pakai baterai", "\uE83E" }, new[] { "Warna aplikasi", "\uE790" }, new[] { "Island", "\uE737" }, new[] { "Menu asli aplikasi", "\uE700" },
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
                new[] { "Progres download", "\uE896" }, new[] { "Riwayat clipboard", "\uE77F" }, new[] { "Flashdisk", "\uE88E" },
                new[] { "Preview screenshot", "\uE91B" }, new[] { "Rak file", "\uE7B8" }, new[] { "Istirahat fokus", "\uE916" }, new[] { "Tahan notifikasi saat fokus", "\uE7E7" },
                new[] { "Claude Code", "\uE756" }, new[] { "Kuota agen", "\uEC4A" }, new[] { "Menahan izin", "\uE72E" },
                new[] { "Kulia", "\uE7BE" }, new[] { "Tugas dan jadwal", "\uE787" }, new[] { "Kolom tanggal", "\uE787" }, new[] { "Kolom selesai", "\uE73E" },
                new[] { "Belum ada database", "\uE8F1" }, new[] { "Pengingat sholat", "\uE708" }, new[] { "Sholat", "\uE708" }, new[] { "Suara adzan", "\uE767" }, new[] { "Suara sebelum waktu", "\uE767" }, new[] { "Suara minum", "\uE767" }, new[] { "Suara istirahat mata", "\uE767" }, new[] { "Suara peregangan", "\uE767" }, new[] { "Tambah ibadah", "\uE710" }, new[] { "Nama", "\uE8AC" }, new[] { "Jam", "\uE823" }, new[] { "Hari", "\uE787" }, new[] { "Kota", "\uE707" }, new[] { "Metode waktu sholat", "\uE8EF" }, new[] { "Waktu Ashar", "\uE706" }, new[] { "Ingatkan sebelum", "\uEA8F" },
                new[] { "Minum air", "\uEB42" }, new[] { "Selang minum", "\uE916" }, new[] { "Target harian", "\uE73E" },
                new[] { "Istirahat mata 20-20-20", "\uE890" }, new[] { "Peregangan", "\uE805" }, new[] { "Selang peregangan", "\uE916" },
                new[] { "Tampil di rekaman layar", "\uE7F4" }, new[] { "Umumkan ke pembaca layar", "\uE7F5" }, new[] { "Kurangi gerak", "\uE7AD" }, new[] { "Gerak", "\uE7AD" },
                new[] { "Senyap", "\uE708" }, new[] { "Pembaruan", "\uE72C" }, new[] { "Layanan luar", "\uE774" }, new[] { "Traktir Tepi kopi", "\uEC32" }, new[] { "Mau dukung pembuat Tepi?", "\uEC32" },
                new[] { "Ringkasan", "\uE80F" }, new[] { "Musik", "\uE8D6" }, new[] { "Agen", "\uE756" }, new[] { "Kuliah", "\uE7BE" },
                new[] { "Pesan", "\uE8BD" }, new[] { "Rak", "\uE7B8" }, new[] { "Kontrol", "\uE9E9" }, new[] { "Pengingat", "\uEA8F" },
                new[] { "HP", "\uE8EA" }, new[] { "Ubah", "\uE8AB" }, new[] { "Ubah format", "\uE8AB" },
                new[] { "Hubungkan HP", "\uE8EA" }, new[] { "Aplikasi di HP", "\uE896" }, new[] { "Notifikasi HP", "\uE8BD" }, new[] { "Kode OTP", "\uE8D7" },
                new[] { "Notion", "\uE8F1" }, new[] { "Todoist", "\uE73E" }, new[] { "Kalender iCal", "\uE787" },
                new[] { "Sembunyikan island", "\uED1A" }, new[] { "Navigasi keyboard", "\uE765" }, new[] { "Mini", "\uE898" }, new[] { "Mikrofon", "\uE720" },
                new[] { "Catatan kilat", "\uE70B" }, new[] { "Cermin kamera", "\uE714" }, new[] { "Jeda dan lanjut", "\uE769" }, new[] { "Ulang dari awal", "\uE72C" },
                new[] { "Mundur 5 detik", "\uE76B" }, new[] { "Maju 5 detik", "\uE76C" }, new[] { "Lebih cepat", "\uE710" }, new[] { "Lebih lambat", "\uE738" },
                new[] { "Buka jendela teleprompter", "\uE8A7" }, new[] { "Hentikan", "\uE71A" }, new[] { "Shortcut default", "\uE765" }, new[] { "Tambah aplikasi", "\uE710" }, new[] { "Format jam", "\uE823" }, new[] { "Pakai warna sendiri", "\uE790" }, new[] { "Simpan jadi paket", "\uE74E" }, new[] { "Pembuat paket", "\uE774" }, new[] { "Scan dari HP", "\uED14" }, new[] { "Aplikasi chat tambahan", "\uE8BD" }, new[] { "Pengirim prioritas", "\uE77B" }, new[] { "Senyap ikut Windows", "\uE708" }, new[] { "Suara", "\uE767" }, new[] { "Simpan isi rak", "\uE74E" }, new[] { "Kosongkan rak otomatis", "\uE916" }, new[] { "Ambil warna", "\uE790" }, new[] { "Ekspor pengaturan", "\uEDE1" }, new[] { "Dikte", "\uE720" }, new[] { "Dengarkan terus", "\uE720" }, new[] { "Wajib sebut Tepi", "\uE765" }, new[] { "Peredam gema", "\uE767" },new[] { "Tombol dikte", "\uE765" }, new[] { "Bahasa ucapan", "\uE774" }, new[] { "Mesin dikte", "\uE720" }, new[] { "Key Groq", "\uE8D7" }, new[] { "Buat key Groq", "\uE774" }, new[] { "Model offline", "\uE896" }, new[] { "Siap dipakai", "\uE73E" }, new[] { "Men-download", "\uE896" }, new[] { "Download model", "\uE896" }, new[] { "Kamus dan snippet", "\uE70B" }, new[] { "Buang kata pengisi", "\uE74D" }, new[] { "Perintah baris baru", "\uE751" }, new[] { "Gaya per aplikasi", "\uE71D" }, new[] { "Kecilkan musik", "\uE8D6" }, new[] { "Tempel dikte terakhir", "\uE77F" }, new[] { "Rekam rapat", "\uE7C8" }, new[] { "Ringkasan dan to-do", "\uE8A5" }, new[] { "Folder transkrip", "\uE8B7" }, new[] { "Apa yang baru", "\uE789" }, new[] { "Tur Tepi", "\uE7C1" }, new[] { "Tur singkat", "\uE7C1" }, new[] { "Tur lengkap", "\uE8FD" }, new[] { "GitHub", "\uE943" }, new[] { "Kirim saran", "\uED15" }, new[] { "Bicara", "\uE720" }, new[] { "Suruh Tepi", "\uE765" }, new[] { "Instagram", "\uE722" }, new[] { "LinkedIn", "\uE716" }, new[] { "Impor pengaturan", "\uE8B5" }, new[] { "Reset pengaturan", "\uE72C" },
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
                string detail = Lang.T("Link YouTube untuk perintah \"lagu favoritku\"");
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
                    row.Detail = ok ? Lang.T("Tersimpan") : Lang.T("Link harus dari YouTube");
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
                field.Size = new Size(TextRenderer.MeasureText("Ctrl+Alt+Shift+PageDown", field.Font).Width + (int)(32 * Ui), (int)(30 * Ui));
                Control own = field;
                if (Array.IndexOf(KeysTry, d.Id) >= 0) own = Pair(Button(Lang.T("Coba"), false, delegate { island.BeginInvoke(new Action(delegate { island.RunHotkey(d.Id); })); }), field);
                var row = Row(Lang.T(d.Name), HotkeyDetail(d), own);
                field.AccessibleName = Lang.T(d.Name);
                field.AccessibleDescription = row.Detail;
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
                string use = HotkeyUse(d.Id), keys = d.Fallback.Length == 0 || (use.Length > 0 && island.HotkeyText(d.Id) == Canonical(d.Fallback)) ? "" : Lang.F("Default: {0}", d.Fallback);
                if (use.Length == 0) return keys.Length > 0 ? keys : Lang.T("Tanpa shortcut default");
                return keys.Length > 0 ? Lang.T(use) + ". " + keys : Lang.T(use);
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

            // Check now; found build installs here
            KitRow UpdateRow()
            {
                if (Paket.Ada) return Row(Lang.T("Pembaruan"), Lang.T("Otomatis lewat Microsoft Store"), Button(Lang.T("Buka Store"), false, delegate { island.OpenSettings("ms-windows-store://downloadsandupdates"); }));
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

            // Rows tighten on short screens
            bool Tight { get { return (20 + Items.Count * 32 + 3 * (8 + 26)) * Ui > Height; } }
            float RowH { get { return (Tight ? 28 : 32) * Ui; } }

            static int GroupOf(string[] item) { return item.Length > 3 ? int.Parse(item[3]) : 0; }

            // Groups sit apart under their heading
            RectangleF Cell(int i)
            {
                float s = Ui;
                int group = GroupOf(Items[i]);
                return new RectangleF(10 * s, 6 * s + i * RowH + (group * GroupGap + HeadsThrough(group) * HeaderDip) * s - scroll, Width - 20 * s, RowH - 2 * s);
            }

            float GroupGap { get { return Tight ? 4 : 8; } }
            float HeaderDip { get { return Tight ? 22 : 26; } }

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

            protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Focus(); }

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
