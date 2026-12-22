using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using WinTimer = System.Windows.Forms.Timer;

namespace Tepi
{
    // Country, then its cities, under one button
    sealed class CityPick : Form
    {
        const int Pad = 10, HeadH = 30, HeadGap = 6, FieldH = 36, RowH = 46, NationH = 36, LabelH = 30, ListMax = RowH * 6, FootH = 34;
        const int Frame = Pad + HeadH + HeadGap + FieldH + Pad + FootH;
        const char Lens = (char)0xE721;

        // Place, country, or heading row
        sealed class Entry
        {
            public City City;
            public Nation Nation;
            public string Title, Sub = "", Right = "";

            public bool Heading { get { return City == null && Nation == null; } }

            public override string ToString()
            {
                string s = Sub.Length > 0 ? Title + ", " + Sub : Title;
                return Right.Length > 0 ? s + ", " + Right : s;
            }
        }

        readonly float ui;
        readonly KitText box = new KitText();
        readonly KitButton head = new KitButton();
        readonly PlaceList list;
        readonly Action<City> picked;
        readonly WinTimer wait = new WinTimer { Interval = 320 };
        Atlas atlas;
        List<City> places = new List<City>();
        City current, preset;
        string code, note = "", hint = "";
        bool countries, loading, broken, several, online, done, keyed;
        int asked, loads, listH = ListMax;

        sealed class PlaceList : ListBox
        {
            public CityPick Owner;
            int hot = -1;

            public PlaceList()
            {
                DrawMode = DrawMode.OwnerDrawVariable;
                BorderStyle = BorderStyle.None;
                IntegralHeight = false;
                BackColor = KitInk.Window;
                HandleCreated += delegate { Native.ThemeScroll(this); };
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                int at = IndexFromPoint(e.Location);
                if (at == hot || at < 0 || at >= Items.Count || ((Entry)Items[at]).Heading) return;
                hot = at;
                Owner.keyed = false;
                SelectedIndex = at;
            }

            protected override void OnMeasureItem(MeasureItemEventArgs e)
            {
                if (e.Index < 0 || e.Index >= Items.Count) return;
                var x = (Entry)Items[e.Index];
                e.ItemHeight = Owner.S(x.Heading ? LabelH : x.Nation != null ? NationH : RowH);
            }

            protected override void OnDrawItem(DrawItemEventArgs e)
            {
                if (e.Index < 0 || e.Index >= Items.Count || e.Bounds.Width <= 0 || e.Bounds.Height <= 0) return;
                Owner.DrawEntry(e, (Entry)Items[e.Index], (e.State & DrawItemState.Selected) != 0);
            }
        }

        public CityPick(float ui, City current, Action<City> picked, bool countries = false)
        {
            this.ui = ui;
            this.current = current;
            this.picked = picked;
            this.countries = countries;
            code = current != null && current.Country.Length == 2 ? current.Country : World.Home();
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            FocusHome.Guard(this);
            TopMost = true;
            KeyPreview = true;
            BackColor = KitInk.Window;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);

            head.Font = new Font(Ink.MenuFamily, 13f * ui, GraphicsUnit.Pixel);
            head.TabIndex = 0;
            head.Click += delegate { ShowCountries(); };
            Controls.Add(head);

            box.BorderStyle = BorderStyle.None;
            box.MaxLength = 80;
            box.Font = new Font(Ink.MenuFamily, 13.5f * ui, GraphicsUnit.Pixel);
            box.BackColor = KitInk.Line;
            box.ForeColor = KitInk.Text;
            box.TabIndex = 1;
            box.TextChanged += delegate { Typed(); };
            box.GotFocus += delegate { Invalidate(); };
            box.LostFocus += delegate { Invalidate(); };
            Controls.Add(box);

            list = new PlaceList { Owner = this, TabIndex = 2 };
            list.MouseClick += (s, e) => { if (list.IndexFromPoint(e.Location) >= 0) Choose(); };
            list.GotFocus += delegate { list.Invalidate(); };
            list.LostFocus += delegate { list.Invalidate(); };
            Controls.Add(list);

            wait.Tick += delegate { wait.Stop(); Ask(box.Text); };
            Arrange();
            Titles();
        }

        int S(float v) { return (int)Math.Round(v * ui); }

        int FieldTop { get { return countries ? S(Pad) : S(Pad + HeadH + HeadGap); } }

        // Window height stays put across both steps
        void Arrange()
        {
            ClientSize = new Size(S(340), S(Frame) + S(listH));
            head.Location = new Point(S(Pad), S(Pad));
            int h = box.PreferredHeight;
            box.SetBounds(S(Pad + 34), FieldTop + (S(FieldH) - h) / 2, ClientSize.Width - S(Pad * 2 + 46), h);
            int y = FieldTop + S(FieldH + Pad);
            list.SetBounds(S(Pad), y, ClientSize.Width - S(Pad * 2), ClientSize.Height - S(FootH) - y);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ClassStyle |= 0x20000;
                cp.ExStyle |= 0x80;
                return cp;
            }
        }

        // Under the anchor, above it when there is no room
        public void ShowAt(Rectangle anchor, IWin32Window owner)
        {
            var area = Screen.FromRectangle(anchor).WorkingArea;
            int gap = S(6), room = (int)((area.Height - 2 * gap) / ui) - Frame;
            if (room < ListMax)
            {
                listH = Math.Max(RowH * 2, room);
                Arrange();
            }
            int y = anchor.Bottom + gap;
            if (y + Height > area.Bottom) y = anchor.Top - gap - Height;
            // Past the window's edge it lines up on the right
            var home = owner as Form;
            int x = home != null && anchor.Left + Width > home.Bounds.Right ? anchor.Right - Width : anchor.Left;
            Location = new Point(Math.Max(area.Left + gap, Math.Min(x, area.Right - gap - Width)), Math.Max(area.Top + gap, Math.Min(y, area.Bottom - gap - Height)));
            if (owner == null) Show(); else Show(owner);
            Activate();
            box.Focus();
            LoadPlaces(code, false);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.RoundCorners(Handle);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (!done && IsHandleCreated) BeginInvoke(new Action(Close));
        }

        protected override void Dispose(bool disposing)
        {
            asked++;
            loads++;
            done = true;
            if (disposing)
            {
                wait.Dispose();
                box.Font.Dispose();
                head.Font.Dispose();
                list.Items.Clear();
                atlas = null;
                places = null;
            }
            base.Dispose(disposing);
        }

        // UI thread, unless closed meanwhile
        void Post(Action then)
        {
            if (done) return;
            try { BeginInvoke(then); }
            catch (InvalidOperationException) { }
        }

        // Header once, then one country's block
        void LoadPlaces(string want, bool choose)
        {
            int turn = ++loads;
            var have = atlas;
            string language = Lang.Code;
            bool headerOnly = countries && !choose, fresh = current == null;
            loading = true;
            if (have == null || choose) Say(headerOnly ? Lang.T("Memuat daftar negara…") : Lang.T("Memuat daftar kota…"), "");
            ThreadPool.QueueUserWorkItem(delegate
            {
                Atlas a = have;
                List<City> found = null;
                City suggest = null;
                int capital = 0;
                try
                {
                    if (a == null) { a = Atlas.Open(); World.Label(a, language); }
                    if (!headerOnly)
                    {
                        found = a.Places(want, out capital);
                        if (fresh) suggest = a.Suggest(found, capital);
                    }
                }
                catch (Exception ex) { Log.Write("kota: " + ex.GetType().Name); a = null; }
                Post(delegate
                {
                    if (turn != loads || done) return;
                    loading = false;
                    atlas = a;
                    broken = a == null;
                    Loaded(want, found, capital, suggest, choose);
                });
            });
        }

        void Loaded(string want, List<City> found, int capital, City suggest, bool choose)
        {
            if (broken)
            {
                countries = false;
                Arrange();
                Titles();
                Typed();
                return;
            }
            if ((countries && !choose) || found == null || found.Count == 0) { ShowCountries(); return; }
            code = want;
            places = found;
            preset = suggest;
            // A new country starts at its capital
            if (choose && (current == null || current.Country != want))
            {
                current = found[capital];
                picked(current);
            }
            ShowCities();
        }

        Nation Here { get { return atlas == null ? null : atlas.Find(code); } }

        string NameOf(string iso)
        {
            var n = atlas == null ? null : atlas.Find(iso);
            return n != null ? n.Name : World.CountryName(iso, Lang.Code) ?? iso;
        }

        // Header, cue, and accessible names
        void Titles()
        {
            string name = code.Length == 2 ? NameOf(code) : "";
            head.Visible = !countries && !broken && name.Length > 0;
            const string chevron = "  \u25BE";
            int most = ClientSize.Width - S(Pad * 2);
            string shown = name;
            while (shown.Length > 2 && TextRenderer.MeasureText(shown + chevron, head.Font).Width + S(28) > most)
                shown = shown.Substring(0, shown.Length - (shown.EndsWith("…", StringComparison.Ordinal) ? 2 : 1)).TrimEnd() + "…";
            head.Text = shown + chevron;
            head.Size = new Size(Math.Min(most, TextRenderer.MeasureText(head.Text, head.Font).Width + S(28)), S(HeadH));
            head.AccessibleName = Lang.F("Negara: {0}. Ganti negara", name);
            string cue = countries ? Lang.T("Cari negara") : name.Length > 0 ? Lang.F("Cari kota di {0}", name) : Lang.T("Kota");
            box.Cue = box.AccessibleName = cue;
            list.AccessibleName = countries ? Lang.T("Negara") : Lang.T("Kota");
            AccessibleName = Text = countries ? Lang.T("Pilih negara") : Lang.T("Pilih kota");
        }

        void Turn(bool toCountries)
        {
            countries = toCountries;
            asked++;
            wait.Stop();
            Arrange();
            Titles();
            box.Focus();
        }

        void ShowCountries()
        {
            if (atlas == null) return;
            Turn(true);
            if (box.TextLength > 0) box.Clear(); else Typed();
            Speak(Lang.T("Pilih negara"));
        }

        void ShowCities()
        {
            Turn(false);
            var offsets = new List<double>();
            var zones = new List<string>();
            foreach (var c in places)
            {
                if (zones.Contains(c.Zone)) continue;
                zones.Add(c.Zone);
                double o = c.OffsetOn(DateTime.Today);
                if (!offsets.Contains(o)) offsets.Add(o);
            }
            several = offsets.Count > 1;
            Typed();
            Speak(box.AccessibleName);
        }

        Entry Of(City c)
        {
            return new Entry { City = c, Title = c.Name, Sub = c.Area, Right = several ? c.Tag(DateTime.Today) : "" };
        }

        // Country rows: home first, then by name
        List<Entry> Countries(string query)
        {
            var found = new List<Entry>();
            if (atlas == null) return found;
            string q = Cities.Fold(query), home = World.Home();
            var rank = new Dictionary<Entry, int>();
            foreach (var n in atlas.Nations)
            {
                int r = q.Length == 0 ? (n.Code == home ? 0 : 1) : World.Rank(n, q);
                if (r >= 9) continue;
                var e = new Entry { Nation = n, Title = n.Name };
                rank[e] = r;
                found.Add(e);
            }
            var order = CultureInfo.CurrentCulture.CompareInfo;
            found.Sort((a, b) => rank[a] != rank[b] ? rank[a] - rank[b] : order.Compare(a.Title, b.Title));
            return found;
        }

        // Offline places matching name or second spelling
        List<Entry> Local(string query)
        {
            var found = new List<Entry>();
            string q = Cities.Fold(query);
            if (q.Length == 0)
            {
                var seed = current ?? preset;
                if (query.Length == 0 && seed != null && seed.Country == code && places.Count > 0 && !places.Exists(p => p.Same(seed))) found.Add(Of(seed));
                if (query.Length == 0) foreach (var p in places) found.Add(Of(p));
                return found;
            }
            var rank = new[] { new List<Entry>(), new List<Entry>(), new List<Entry>(), new List<Entry>() };
            foreach (var p in places)
            {
                int r = 9;
                foreach (var k in p.Keys) r = Math.Min(r, World.Match(k, q));
                if (r < 9) rank[r].Add(Of(p));
            }
            foreach (var g in rank) found.AddRange(g);
            return found;
        }

        // Offline first, online after a pause
        void Typed()
        {
            asked++;
            wait.Stop();
            online = false;
            string q = box.Text.Trim();
            if (countries)
            {
                var rows = Countries(q);
                var at = Here;
                Fill(rows, q.Length == 0 ? rows.Find(e => e.Nation == at) : null);
                if (rows.Count > 0 || loading) Say("", "");
                else Say(Lang.F("Tidak ada negara bernama \"{0}\"", q), Lang.T("Coba nama lain atau kode dua huruf, misalnya JP"));
                return;
            }
            var typed = City.FromNumbers(q);
            if (typed != null) { Fill(new List<Entry> { Of(typed) }, null); Say("", ""); return; }
            var local = Local(q);
            var keep = q.Length == 0 ? current ?? preset : null;
            Fill(local, keep == null ? null : local.Find(e => e.City.Same(keep)));
            if (q.Length == 0)
            {
                if (broken) Say(Lang.T("Daftar kota tidak terbaca"), Lang.T("Cari dengan internet, atau ketik koordinat seperti -6.2, 106.8"));
                else if (!loading) Say("", "");
                return;
            }
            if (q.Length < 2) { Say(local.Count > 0 ? "" : Lang.T("Minimal dua huruf"), ""); return; }
            Say(Lang.T("Mencari di internet…"), "");
            wait.Start();
        }

        void Ask(string text)
        {
            string q = text.Trim(), iso = code;
            int turn = asked;
            bool english = Lang.English;
            ThreadPool.QueueUserWorkItem(delegate
            {
                var near = iso.Length == 2 ? Cities.Search(q, english, iso) : new List<City>();
                var far = near == null ? null : Cities.Search(q, english);
                if (far != null) far.RemoveAll(c => c.Country == iso);
                Post(delegate { if (turn == asked && !done) Found(q, near, far); });
            });
        }

        static bool Twin(City a, City b)
        {
            return Cities.Fold(a.Name) == Cities.Fold(b.Name) && Math.Abs(a.Lat - b.Lat) < 0.5 && Math.Abs(a.Lon - b.Lon) < 0.5;
        }

        // Region part of an online hit
        static string RegionOf(City c)
        {
            int cut = c.Area.LastIndexOf(", ", StringComparison.Ordinal);
            return cut > 0 ? c.Area.Substring(0, cut) : "";
        }

        void Found(string q, List<City> near, List<City> far)
        {
            var rows = Local(q);
            online = near != null && far != null;
            if (near != null)
                foreach (var c in near)
                {
                    if (rows.Exists(e => Twin(e.City, c))) continue;
                    var x = Of(c);
                    x.Sub = RegionOf(c);
                    rows.Add(x);
                }
            if (far != null && far.Count > 0)
            {
                rows.Add(new Entry { Title = Lang.T("Negara lain") });
                foreach (var c in far.GetRange(0, Math.Min(5, far.Count)))
                {
                    string region = RegionOf(c), country = c.Country.Length == 2 ? NameOf(c.Country) : "";
                    var x = Of(c);
                    x.Sub = region.Length == 0 || region == country ? country : region + ", " + country;
                    x.Right = c.Tag(DateTime.Today);
                    rows.Add(x);
                }
            }
            var was = list.SelectedItem as Entry;
            Fill(rows, was == null || was.City == null ? null : rows.Find(e => e.City != null && e.City.Same(was.City)));
            if (!online)
            {
                if (rows.Count > 0) Say(Lang.T("Tidak tersambung. Daftar GeoNames saja."), "");
                else Say(Lang.T("Tidak tersambung ke pencarian kota"), Lang.T("Koordinat tetap bisa dipakai, misalnya -6.2, 106.8"));
                return;
            }
            if (rows.Count > 0) Say("", "");
            else Say(Lang.F("Tidak ada kota bernama \"{0}\"", q), Lang.T("Coba ejaan lain, atau koordinat seperti -6.2, 106.8"));
        }

        void Fill(List<Entry> rows, Entry select)
        {
            list.BeginUpdate();
            list.Items.Clear();
            foreach (var r in rows) list.Items.Add(r);
            int at = select == null ? rows.FindIndex(r => !r.Heading) : rows.IndexOf(select);
            if (at >= 0) list.SelectedIndex = at;
            list.EndUpdate();
            list.Visible = rows.Count > 0;
            if (at >= 0) list.TopIndex = select == null ? 0 : Math.Max(0, at - 2);
        }

        // Foot line, or empty list message
        void Say(string text, string more)
        {
            note = text;
            hint = more;
            Invalidate();
            if (text.Length > 0) Speak(more.Length > 0 ? text + ". " + more : text);
        }

        void Speak(string text)
        {
            if (!box.IsHandleCreated) return;
            box.AccessibilityObject.RaiseAutomationNotification(System.Windows.Forms.Automation.AutomationNotificationKind.Other,
                System.Windows.Forms.Automation.AutomationNotificationProcessing.MostRecent, text);
        }

        void Choose()
        {
            var x = list.SelectedItem as Entry;
            if (x == null || x.Heading || done || loading) return;
            if (x.City != null)
            {
                done = true;
                picked(x.City);
                Close();
                return;
            }
            string want = x.Nation.Code;
            if (want == code && places.Count > 0 && current != null && current.Country == want)
            {
                countries = false;
                box.Clear();
                ShowCities();
                return;
            }
            code = want;
            places = new List<City>();
            preset = null;
            countries = false;
            list.Items.Clear();
            list.Visible = false;
            box.Clear();
            Turn(false);
            LoadPlaces(want, true);
        }

        void Walk(int by)
        {
            int n = list.Items.Count;
            if (n == 0) return;
            keyed = true;
            int to = Math.Max(0, Math.Min(n - 1, list.SelectedIndex + by));
            // Headings are never selected
            if (((Entry)list.Items[to]).Heading) to = Math.Max(0, Math.Min(n - 1, to + Math.Sign(by)));
            list.SelectedIndex = to;
            list.Invalidate();
            Speak(list.Items[to].ToString());
        }

        void Back()
        {
            if (!countries && atlas != null) ShowCountries();
            else Close();
        }

        protected override bool ProcessCmdKey(ref Message m, Keys key)
        {
            int page = Math.Max(1, list.Height / S(RowH) - 1);
            switch (key)
            {
                case Keys.Escape: Back(); return true;
                case Keys.Enter:
                    if (head.Focused) head.PerformClick(); else Choose();
                    return true;
                case Keys.Down: Walk(1); return true;
                case Keys.Up: Walk(-1); return true;
                case Keys.PageDown: Walk(page); return true;
                case Keys.PageUp: Walk(-page); return true;
                case Keys.Tab:
                case Keys.Tab | Keys.Shift:
                    keyed = true;
                    list.Invalidate();
                    break;
                case Keys.Back:
                    // Held Backspace stops here
                    if (box.Focused && box.TextLength == 0 && !countries && atlas != null)
                    {
                        if (((long)m.LParam & 0x40000000) == 0) ShowCountries();
                        return true;
                    }
                    break;
            }
            return base.ProcessCmdKey(ref m, key);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (list.Focused) return;
            list.TopIndex = Math.Max(0, list.TopIndex - Math.Sign(e.Delta) * 2);
        }

        // Current offset, or the range across zones
        string Range(Nation n)
        {
            double low = double.MaxValue, high = double.MinValue;
            foreach (int z in n.Zones)
            {
                double o = new City("-", "", n.Code, 0, 0, atlas.Zones[z], atlas.Standard[z]).OffsetOn(DateTime.Today);
                low = Math.Min(low, o);
                high = Math.Max(high, o);
            }
            return low == high ? Zones.Utc(low) : Lang.F("{0} sampai {1}", Zones.Utc(low), Zones.Signed(high));
        }

        void DrawEntry(DrawItemEventArgs e, Entry x, bool on)
        {
            if (x.Nation != null && x.Right.Length == 0 && atlas != null) x.Right = Range(x.Nation);
            using (var buf = BufferedGraphicsManager.Current.Allocate(e.Graphics, e.Bounds))
            using (var name = new Font(Ink.MenuFamily, 13.5f * ui, GraphicsUnit.Pixel))
            using (var small = new Font(Ink.MenuFamily, 12f * ui, GraphicsUnit.Pixel))
            {
                // GDI text ignores the buffer's offset
                var g = buf.Graphics;
                g.ResetTransform();
                g.Clear(KitInk.Window);
                KitInk.Smooth(g);
                var r = new RectangleF(0, 0, e.Bounds.Width, e.Bounds.Height);
                float left = 12 * ui, right = r.Width - 12 * ui;
                if (x.Heading)
                {
                    using (var pen = new Pen(KitInk.Line)) g.DrawLine(pen, left, 4 * ui, right, 4 * ui);
                    KitInk.Draw(g, x.Title, small, KitInk.Sub, new RectangleF(left, 7 * ui, right - left, r.Height - 7 * ui), ContentAlignment.MiddleLeft);
                    buf.Render();
                    return;
                }
                if (on)
                    using (var path = Ink.Round(new RectangleF(1, 1, r.Width - 3, r.Height - 3), 8 * ui))
                    {
                        using (var b = new SolidBrush(KitInk.Hover)) g.FillPath(b, path);
                        if (keyed || list.Focused)
                            using (var pen = new Pen(KitInk.Text, 1.4f * ui)) g.DrawPath(pen, path);
                    }
                var dim = on ? KitInk.Text : KitInk.Sub;
                if (x.Right.Length > 0)
                {
                    float w = TextRenderer.MeasureText(x.Right, small).Width;
                    KitInk.Draw(g, x.Right, small, dim, new RectangleF(right - w, 0, w, r.Height), ContentAlignment.MiddleRight);
                    right -= w + 8 * ui;
                }
                bool now = x.Nation != null ? current != null && current.Country == x.Nation.Code : x.City.Same(current);
                if (now)
                {
                    Check(g, right - 8 * ui, r.Height / 2);
                    right -= 24 * ui;
                }
                bool two = x.Sub.Length > 0;
                KitInk.Draw(g, x.Title, name, KitInk.Text, new RectangleF(left, two ? 4 * ui : 0, right - left, two ? 20 * ui : r.Height), ContentAlignment.MiddleLeft);
                if (two) KitInk.Draw(g, x.Sub, small, dim, new RectangleF(left, 23 * ui, right - left, 18 * ui), ContentAlignment.MiddleLeft);
                buf.Render();
            }
        }

        void Check(Graphics g, float x, float y)
        {
            float s = 5f * ui;
            using (var pen = new Pen(KitInk.Text, 1.7f * ui) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(pen, new[] { new PointF(x - s, y), new PointF(x - s * 0.25f, y + s * 0.75f), new PointF(x + s * 1.1f, y - s * 0.8f) });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(KitInk.Window);
            KitInk.Smooth(g);
            var well = new RectangleF(S(Pad) + 0.5f, FieldTop + 0.5f, ClientSize.Width - S(Pad * 2) - 1, S(FieldH) - 1);
            using (var path = Ink.Round(well, 9 * ui))
            {
                using (var b = new SolidBrush(KitInk.Line)) g.FillPath(b, path);
                using (var pen = new Pen(box.Focused ? KitInk.Text : KitInk.Sub, box.Focused ? 1.6f * ui : 1f)) g.DrawPath(pen, path);
            }
            using (var f = new Font(Ink.IconFamily, 13f * ui, GraphicsUnit.Pixel))
                KitInk.Draw(g, Lens.ToString(), f, KitInk.Sub, new RectangleF(well.X + 4 * ui, well.Y, 28 * ui, well.Height), ContentAlignment.MiddleCenter);
            bool empty = !list.Visible;
            using (var small = new Font(Ink.MenuFamily, 12f * ui, GraphicsUnit.Pixel))
            {
                string credit = online ? Lang.T("Data kota: GeoNames, pencarian lewat Open-Meteo") : Lang.T("Data kota: GeoNames (CC BY 4.0)");
                KitInk.Draw(g, note.Length > 0 && !empty ? note : credit, small, KitInk.Sub,
                    new RectangleF(S(Pad + 4), ClientSize.Height - S(FootH), ClientSize.Width - S(Pad * 2 + 4), S(FootH) - 2), ContentAlignment.MiddleLeft);
                if (empty)
                    using (var f = new Font(Ink.MenuFamily, 13.5f * ui, GraphicsUnit.Pixel))
                    {
                        const TextFormatFlags mid = TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
                        var r = Rectangle.Inflate(list.Bounds, -S(16), 0);
                        int y = r.Y + r.Height / 2 - S(36);
                        int used = TextRenderer.MeasureText(g, note, f, new Size(r.Width, S(60)), mid).Height;
                        TextRenderer.DrawText(g, note, f, new Rectangle(r.X, y, r.Width, used), KitInk.Text, mid);
                        TextRenderer.DrawText(g, hint, small, new Rectangle(r.X, y + used + S(6), r.Width, S(48)), KitInk.Sub, mid);
                    }
            }
            using (var pen = new Pen(KitInk.Line)) g.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }
    }
}
