using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;
using WinTimer = System.Windows.Forms.Timer;

namespace Tepi
{
    // City search that opens under its button
    sealed class CityPick : Form
    {
        const int Pad = 10, FieldH = 36, RowH = 46, RowsShown = 6, FootH = 34;
        const char Lens = (char)0xE721;

        readonly float ui;
        readonly KitText box = new KitText();
        readonly CityList list;
        readonly Action<City> picked;
        readonly WinTimer wait = new WinTimer { Interval = 320 };
        List<City> last = new List<City>();
        string note = "", hint = "";
        int asked;
        bool done;

        // Rows with a name and its region
        sealed class CityList : ListBox
        {
            public City Current;
            readonly float ui;
            int hot = -1;

            public CityList(float ui)
            {
                this.ui = ui;
                DrawMode = DrawMode.OwnerDrawFixed;
                BorderStyle = BorderStyle.None;
                IntegralHeight = false;
                ItemHeight = (int)(RowH * ui);
                BackColor = KitInk.Window;
                HandleCreated += delegate { Native.ThemeScroll(this); };
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                int at = IndexFromPoint(e.Location);
                if (at == hot || at < 0 || at >= Items.Count) return;
                hot = at;
                SelectedIndex = at;
            }

            protected override void OnDrawItem(DrawItemEventArgs e)
            {
                if (e.Index < 0 || e.Index >= Items.Count || e.Bounds.Width <= 0) return;
                var p = (City)Items[e.Index];
                bool on = (e.State & DrawItemState.Selected) != 0;
                using (var buf = BufferedGraphicsManager.Current.Allocate(e.Graphics, e.Bounds))
                using (var name = new Font(Ink.MenuFamily, 13.5f * ui, GraphicsUnit.Pixel))
                using (var area = new Font(Ink.MenuFamily, 12f * ui, GraphicsUnit.Pixel))
                {
                    // GDI text ignores the buffer's offset
                    var g = buf.Graphics;
                    g.ResetTransform();
                    g.Clear(KitInk.Window);
                    KitInk.Smooth(g);
                    var r = new RectangleF(0, 0, e.Bounds.Width, e.Bounds.Height);
                    if (on)
                        using (var path = Ink.Round(new RectangleF(0, 1, r.Width - 1, r.Height - 2), 8 * ui))
                        using (var b = new SolidBrush(KitInk.Hover)) g.FillPath(b, path);
                    bool now = p.Same(Current), two = p.Area.Length > 0;
                    float x = 12 * ui, w = r.Width - (now ? 48 : 24) * ui;
                    KitInk.Draw(g, p.Name, name, KitInk.Text, new RectangleF(x, two ? 4 * ui : 0, w, two ? 20 * ui : r.Height), ContentAlignment.MiddleLeft);
                    if (two) KitInk.Draw(g, p.Area, area, KitInk.Sub, new RectangleF(x, 23 * ui, w, 18 * ui), ContentAlignment.MiddleLeft);
                    if (now) Check(g, r.Right - 24 * ui, r.Height / 2);
                    buf.Render();
                }
            }

            void Check(Graphics g, float x, float y)
            {
                float s = 5f * ui;
                using (var pen = new Pen(KitInk.Text, 1.7f * ui) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    g.DrawLines(pen, new[] { new PointF(x - s, y), new PointF(x - s * 0.25f, y + s * 0.75f), new PointF(x + s * 1.1f, y - s * 0.8f) });
            }
        }

        public CityPick(float ui, City current, Action<City> picked)
        {
            this.ui = ui;
            this.picked = picked;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            KeyPreview = true;
            BackColor = KitInk.Window;
            AccessibleName = Text = Lang.T("Pilih kota");
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            ClientSize = new Size(S(340), S(Pad + FieldH + Pad + RowH * RowsShown + FootH));

            box.BorderStyle = BorderStyle.None;
            box.MaxLength = 80;
            box.Font = new Font(Ink.MenuFamily, 13.5f * ui, GraphicsUnit.Pixel);
            box.BackColor = KitInk.Line;
            box.ForeColor = KitInk.Text;
            box.AccessibleName = Lang.T("Cari kota atau negara");
            box.Cue = box.AccessibleName;
            int h = box.PreferredHeight;
            box.SetBounds(S(Pad + 34), S(Pad) + (S(FieldH) - h) / 2, ClientSize.Width - S(Pad * 2 + 46), h);
            box.TextChanged += delegate { Typed(); };
            Controls.Add(box);

            list = new CityList(ui) { Current = current, AccessibleName = Lang.T("Kota") };
            list.SetBounds(S(Pad), S(Pad + FieldH + Pad), ClientSize.Width - S(Pad * 2), S(RowH * RowsShown));
            list.MouseClick += (s, e) => { if (list.IndexFromPoint(e.Location) >= 0) Choose(); };
            Controls.Add(list);

            wait.Tick += delegate { wait.Stop(); Ask(box.Text); };
            Fill(Cities.Near(""));
            for (int i = 0; i < list.Items.Count; i++)
                if (((City)list.Items[i]).Same(current)) list.SelectedIndex = i;
        }

        int S(float v) { return (int)Math.Round(v * ui); }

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
            int gap = S(6), y = anchor.Bottom + gap;
            if (y + Height > area.Bottom) y = anchor.Top - gap - Height;
            Location = new Point(Math.Max(area.Left + gap, Math.Min(anchor.Left, area.Right - gap - Width)), Math.Max(area.Top + gap, Math.Min(y, area.Bottom - gap - Height)));
            if (owner == null) Show(); else Show(owner);
            list.TopIndex = Math.Max(0, list.SelectedIndex - 2);
            Activate();
            box.Focus();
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
            done = true;
            if (disposing) { wait.Dispose(); box.Font.Dispose(); }
            base.Dispose(disposing);
        }

        void Fill(List<City> places)
        {
            var keep = list.SelectedItem as City;
            list.BeginUpdate();
            list.Items.Clear();
            foreach (var p in places) list.Items.Add(p);
            if (places.Count > 0) list.SelectedIndex = Math.Max(0, keep == null ? 0 : places.FindIndex(p => p.Same(keep)));
            list.EndUpdate();
            list.Visible = places.Count > 0;
        }

        // Under the list, or in its place when empty
        void Say(string text, string more)
        {
            note = text;
            hint = more;
            Invalidate();
            if (text.Length > 0) Speak(more.Length > 0 ? text + ". " + more : text);
        }

        void Speak(string text)
        {
            box.AccessibilityObject.RaiseAutomationNotification(System.Windows.Forms.Automation.AutomationNotificationKind.Other,
                System.Windows.Forms.Automation.AutomationNotificationProcessing.MostRecent, text);
        }

        static void Join(List<City> into, List<City> more)
        {
            foreach (var p in more)
                if (!into.Exists(o => Cities.Fold(o.Name) == Cities.Fold(p.Name) && Math.Abs(o.Lat - p.Lat) < 0.5 && Math.Abs(o.Lon - p.Lon) < 0.5)) into.Add(p);
        }

        // Known cities at once, the world after a pause
        void Typed()
        {
            asked++;
            wait.Stop();
            string q = box.Text.Trim(), fold = Cities.Fold(q);
            var typed = City.FromNumbers(q);
            var now = typed != null ? new List<City> { typed } : Cities.Near(q);
            if (typed == null && fold.Length > 0) Join(now, last.FindAll(p => Cities.Fold(p.Name).StartsWith(fold, StringComparison.Ordinal)));
            Fill(now);
            if (typed != null || q.Length == 0) { Say("", ""); return; }
            if (q.Length < 2) { Say(now.Count > 0 ? "" : Lang.T("Minimal dua huruf"), ""); return; }
            Say(Lang.T("Mencari…"), "");
            wait.Start();
        }

        void Ask(string text)
        {
            string q = text.Trim();
            int mine = asked;
            bool english = Lang.English;
            ThreadPool.QueueUserWorkItem(delegate
            {
                var found = Cities.Search(q, english);
                if (done) return;
                try { BeginInvoke(new Action(delegate { if (mine == asked && !done) Found(q, found); })); }
                catch (InvalidOperationException) { }
            });
        }

        void Found(string q, List<City> found)
        {
            bool any = list.Items.Count > 0;
            if (found == null)
            {
                Say(any ? Lang.T("Tidak tersambung. Hanya kota di daftar ini.") : Lang.T("Tidak tersambung ke pencarian kota"), any ? "" : Lang.T("Koordinat tetap bisa dipakai, misalnya -6.2, 106.8"));
                return;
            }
            last = found;
            var all = Cities.Near(q);
            Join(all, found);
            Fill(all);
            Say(all.Count > 0 ? "" : Lang.F("Tidak ada kota bernama \"{0}\"", q), all.Count > 0 ? "" : Lang.T("Coba ejaan lain, atau koordinat seperti -6.2, 106.8"));
        }

        void Choose()
        {
            var p = list.SelectedItem as City;
            if (p == null || done) return;
            done = true;
            picked(p);
            Close();
        }

        void Step(int by)
        {
            int n = list.Items.Count;
            if (n == 0) return;
            list.SelectedIndex = Math.Max(0, Math.Min(n - 1, list.SelectedIndex + by));
            var p = (City)list.SelectedItem;
            Speak(p.Area.Length > 0 ? p.Name + ", " + p.Area : p.Name);
        }

        protected override bool ProcessCmdKey(ref Message m, Keys key)
        {
            switch (key)
            {
                case Keys.Escape: Close(); return true;
                case Keys.Enter: Choose(); return true;
                case Keys.Down: Step(1); return true;
                case Keys.Up: Step(-1); return true;
                case Keys.PageDown: Step(RowsShown - 1); return true;
                case Keys.PageUp: Step(1 - RowsShown); return true;
            }
            return base.ProcessCmdKey(ref m, key);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (list.Focused) return;
            list.TopIndex = Math.Max(0, list.TopIndex - Math.Sign(e.Delta) * 2);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(KitInk.Window);
            KitInk.Smooth(g);
            var well = new RectangleF(S(Pad) + 0.5f, S(Pad) + 0.5f, ClientSize.Width - S(Pad * 2) - 1, S(FieldH) - 1);
            using (var path = Ink.Round(well, 9 * ui))
            using (var b = new SolidBrush(KitInk.Line)) g.FillPath(b, path);
            using (var f = new Font(Ink.IconFamily, 13f * ui, GraphicsUnit.Pixel))
                KitInk.Draw(g, Lens.ToString(), f, KitInk.Sub, new RectangleF(well.X + 4 * ui, well.Y, 28 * ui, well.Height), ContentAlignment.MiddleCenter);
            bool empty = !list.Visible;
            using (var small = new Font(Ink.MenuFamily, 12f * ui, GraphicsUnit.Pixel))
            {
                KitInk.Draw(g, note.Length > 0 && !empty ? note : Lang.T("Data kota: GeoNames lewat Open-Meteo"), small, KitInk.Sub,
                    new RectangleF(S(Pad + 12), ClientSize.Height - S(FootH), ClientSize.Width - S(Pad * 2 + 16), S(FootH) - 2), ContentAlignment.MiddleLeft);
                if (empty)
                    using (var f = new Font(Ink.MenuFamily, 13.5f * ui, GraphicsUnit.Pixel))
                    {
                        const TextFormatFlags mid = TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
                        var r = Rectangle.Inflate(list.Bounds, -S(20), 0);
                        int y = r.Y + r.Height / 2 - S(28);
                        TextRenderer.DrawText(g, note, f, new Rectangle(r.X, y, r.Width, S(20)), KitInk.Text, mid);
                        TextRenderer.DrawText(g, hint, small, new Rectangle(r.X, y + S(24), r.Width, S(40)), KitInk.Sub, mid);
                    }
            }
            using (var pen = new Pen(KitInk.Line)) g.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }
    }
}
