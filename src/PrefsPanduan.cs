using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    // Guide pages inside Settings
    partial class Island
    {
        partial class PrefsWindow
        {
            // Small heading, then chapter ids
            static readonly string[][] GuideGroups =
            {
                new[] { "Sehari-hari", "island", "diam", "kartu" },
                new[] { "Di dalam panel", "musik", "pesan", "kuliah", "berkas", "kontrol", "pengingat", "hp" },
                new[] { "Alat dan layar", "layar", "suara", "tulis", "agen" },
                new[] { "Desktop", "dock", "dock-isi", "start", "bar", "jendela" },
                new[] { "Tepi", "tampilan", "bantuan" },
            };

            const int GuidePageSize = 12;

            // Loaded on first use, freed with the window
            List<Fitur> guideAll;
            CariFitur guideCari;
            CariBaris cariBaris;
            string guideLang;
            bool guideHooked;

            string guideQuery = "", guideFeature, guideFocus;
            int guideShown = GuidePageSize;
            readonly List<NavRow> guideRows = new List<NavRow>();
            readonly List<Control> guideBody = new List<Control>();
            KitField guideField;
            Timer guideDelay;
            float guideTop;
            Control tail;
            // Where Alt+Left returns after Atur
            GuideOrigin guideFrom;

            sealed class GuideOrigin
            {
                public string Target, Back, Id;
                public int Scroll;
            }

            static bool IsGuide(string id) { return id == "panduan" || id.StartsWith("panduan-", StringComparison.Ordinal); }

            // Chapter pages exist only as data
            static string[] GuideSubPage(string id)
            {
                if (id == "panduan" || !IsGuide(id)) return null;
                var list = Fitur.Babak;
                var bab = list == null ? null : list.Find(b => b.Id == id.Substring(8));
                return new[] { id, bab != null ? bab.Nama : "Panduan", "\uE736", "panduan", "" };
            }

            void GuideData()
            {
                string lang = settings.Get("lang", "") + Lang.T("Panduan");
                if (guideAll != null && lang == guideLang) return;
                GuideRelease();
                Lang.LoadPanduan();
                guideAll = Fitur.Muat();
                Naskah.Buka();
                guideLang = settings.Get("lang", "") + Lang.T("Panduan");
                if (guideHooked) return;
                guideHooked = true;
                FormClosed += delegate
                {
                    if (guideDelay != null) guideDelay.Dispose();
                    GuideRelease();
                };
            }

            void GuideRelease()
            {
                if (guideAll == null) return;
                Fitur.Lepas();
                Naskah.Lepas();
                guideAll = null;
                guideCari = null;
                cariBaris = null;
            }

            void GuidePage()
            {
                GuideData();
                if (section != "panduan" && !Fitur.Babak.Exists(b => b.Id == section.Substring(8))) section = "panduan";
                if (jelas == null) settings.Set("prefs.last", section);
                side.Selected = SideId(section);
                side.Invalidate();
                Head(section);
                guideRows.Clear();
                guideBody.Clear();
                guideField = null;
                tail = null;
                if (section != "panduan") { ChapterRows(section.Substring(8)); return; }
                var field = new KitField(Ui, false, "", 60);
                field.SetBounds((int)(28 * Ui), (int)y, rowW, (int)(36 * Ui));
                field.Box.AccessibleName = Lang.T("Cari fitur");
                ((KitText)field.Box).Cue = Lang.T("Cari fitur");
                field.Box.Text = guideQuery;
                field.Box.TextChanged += delegate { GuideTyped(); };
                field.Submit = delegate { GuideQueryNow(); if (guideRows.Count > 0) GuideStep(guideRows[0]); };
                content.Controls.Add(field);
                guideField = field;
                y += 58 * Ui;
                guideTop = y;
                GuideBody();
            }

            // Search waits for a typing pause
            void GuideTyped()
            {
                if (guideDelay == null)
                {
                    guideDelay = new Timer { Interval = 90 };
                    guideDelay.Tick += delegate { GuideQueryNow(); };
                }
                guideDelay.Stop();
                guideDelay.Start();
            }

            void GuideQueryNow()
            {
                if (guideDelay != null) guideDelay.Stop();
                if (guideField == null || guideField.IsDisposed) return;
                string q = guideField.Box.Text.Trim();
                if (q == guideQuery) return;
                guideQuery = q;
                guideShown = GuidePageSize;
                guideFeature = null;
                int found = GuideBody();
                if (q.Length > 0) island.Announce(Lang.F("{0} fitur cocok", found));
            }

            // Everything under the search field
            int GuideBody()
            {
                content.SuspendLayout();
                content.AutoScrollPosition = Point.Empty;
                foreach (var c in guideBody) { content.Controls.Remove(c); c.Dispose(); }
                guideBody.Clear();
                guideRows.Clear();
                y = guideTop;
                int before = content.Controls.Count, found = 0;
                if (guideQuery.Length == 0) ChapterList();
                else found = Results();
                for (int i = before; i < content.Controls.Count; i++) guideBody.Add(content.Controls[i]);
                if (tail != null && !tail.IsDisposed) tail.Top = (int)y;
                content.ResumeLayout();
                return found;
            }

            void ChapterList()
            {
                // The same list, shown on screen
                var tour = (NavRow)SubRow("tur");
                guideRows.Add(tour);
                Group(new List<KitRow> { tour });
                foreach (var set in GuideGroups)
                {
                    Caption(Lang.T(set[0]));
                    var rows = new List<KitRow>();
                    for (int i = 1; i < set.Length; i++)
                    {
                        string id = set[i];
                        var bab = Fitur.Babak.Find(b => b.Id == id);
                        if (bab == null) continue;
                        var row = Link(bab.Nama, "", '\0', delegate { guideFeature = null; Open("panduan-" + id); });
                        row.Height = (int)(52 * Ui);
                        rows.Add(row);
                        guideRows.Add(row);
                    }
                    Group(rows);
                }
            }

            void ChapterRows(string chapter)
            {

                var rows = new List<KitRow>();
                foreach (var f in guideAll) if (f.Bab == chapter) rows.Add(FeatureRow(f, ""));
                Group(rows);
                var open = GuideFind(guideFeature);
                if (open != null) SetFold(open, true, false);
            }

            int Results()
            {
                if (guideCari == null) guideCari = new CariFitur(guideAll);
                bool close;
                var hits = guideCari.Rank(guideQuery, out close);
                if (hits.Count == 0) { NoResults(); return 0; }
                if (close) Caption(Lang.T("Yang mendekati"));
                var rows = new List<KitRow>();
                // Chapter names need a wider window
                bool wide = content.Width >= 480 * Ui;
                for (int i = 0; i < hits.Count && i < guideShown; i++)
                {
                    var bab = Fitur.Babak.Find(b => b.Id == hits[i].Bab);
                    rows.Add(FeatureRow(hits[i], wide && bab != null ? bab.Nama : ""));
                }
                Group(rows);
                var open = GuideFind(guideFeature);
                if (open != null) SetFold(open, true, false);
                if (hits.Count > guideShown)
                {
                    int next = guideShown;
                    var more = Button(Lang.F("Tampilkan {0} lagi", hits.Count - next), false, delegate { BeginInvoke(new Action(delegate { GuideMore(next); })); });
                    more.Location = new Point((int)(28 * Ui), (int)y - (int)(10 * Ui));
                    content.Controls.Add(more);
                    y += 42 * Ui;
                }
                return hits.Count;
            }

            void GuideMore(int first)
            {
                var at = content.AutoScrollPosition;
                bool keys = !KitInk.ByMouse;
                guideShown += GuidePageSize;
                GuideBody();
                content.AutoScrollPosition = new Point(0, -at.Y);
                if (keys && first < guideRows.Count) GuideStep(guideRows[first]);
            }

            void NoResults()
            {
                var box = new GuideKosong(Ui, rowW, Lang.F("Tidak ada fitur yang cocok dengan \"{0}\"", guideQuery));
                box.Location = new Point((int)(28 * Ui), (int)y);
                string word = guideQuery;
                box.Add(Button(Lang.T("Lihat semua fitur"), false, delegate
                {
                    BeginInvoke(new Action(delegate
                    {
                        if (guideField == null) return;
                        guideField.Box.Text = "";
                        GuideQueryNow();
                        guideField.Box.Focus();
                    }));
                }));
                if (Feedback.Ready) box.Add(Button(Lang.T("Kirim saran"), false, delegate
                {
                    using (var f = new FeedbackWindow()) { f.Draft = word; f.ShowDialog(this); }
                }));
                box.Arrange();
                content.Controls.Add(box);
                y += box.Height + 22 * Ui;
            }

            KitLipat FeatureRow(Fitur f, string where)
            {
                var row = new KitLipat { Id = f.Id, Guide = true, Title = Naskah.Nama(f.Id), Height = (int)(52 * Ui) };
                GuideAside(row, island.CekFitur(f), where);
                // A long name takes two lines
                if (TooWide(row)) { row.Wraps = true; row.Height = (int)(68 * Ui); }
                row.Tag = where;
                row.Make = () => FeatureBody(row, Fitur.Cari(row.Id));
                row.Flip += delegate(KitLipat r, bool open)
                {
                    SetFold(r, open, true);
                    var body = r.Expanded && r.Body.Count > 0 ? r.Body[0] as FiturIsi : null;
                    if (body != null) island.Announce(body.Jelas + " " + Lang.T("Cara memakai") + ". " + body.Cara);
                };
                guideRows.Add(row);
                return row;
            }

            void GuideAside(KitLipat row, FiturKeadaan state, string where)
            {
                string off = Lang.T("Mati");
                row.SetAside(state.Nyala ? where : where.Length > 0 ? where + "  \u00B7  " + off : off, Ui);
                row.AccessibleName = state.Nyala ? row.Title : row.Title + ", " + off.ToLower();
                // Long names win over the chapter
                if (where.Length > 0 && TooWide(row)) row.SetAside(state.Nyala ? "" : off, Ui);
            }

            bool TooWide(KitLipat row)
            {
                using (var f = UiFont(13.5f))
                    return TextRenderer.MeasureText(row.Title, f).Width > rowW - (16 + 16 + row.Trail) * Ui;
            }

            KitLipat GuideFind(string id)
            {
                if (id == null) return null;
                return guideRows.Find(r => r is KitLipat && ((KitLipat)r).Id == id) as KitLipat;
            }

            void CloseGuideRows(KitLipat keep)
            {
                foreach (var r in guideRows)
                {
                    var other = r as KitLipat;
                    if (other != null && other != keep && other.Expanded) SetFold(other, false, false);
                }
            }

            void GuideFolded(KitLipat row)
            {
                if (row.Expanded) guideFeature = row.Id;
                else if (guideFeature == row.Id) guideFeature = null;
            }

            FiturIsi FeatureBody(KitLipat row, Fitur f)
            {
                var state = island.CekFitur(f);
                var body = new FiturIsi(Ui, rowW) { Jelas = island.IsiNaskah(Naskah.Jelas(f.Id)), Cara = island.IsiNaskah(Naskah.Cara(f.Id)) };
                if (!state.Nyala)
                {
                    KitSwitch sw = null;
                    if (state.Key != null && state.Key == f.FlipKey)
                    {
                        sw = new KitSwitch { Size = new Size((int)(46 * Ui), (int)(26 * Ui)), AccessibleName = row.Title, AccessibleDescription = state.Kalimat };
                        sw.CheckedChanged += delegate { if (sw.Checked) BeginInvoke(new Action(delegate { GuideSwitch(f); })); };
                    }
                    body.State(state.Kalimat, sw);
                }
                if (GuideStage && CanShow(f))
                {
                    var show = Button(Lang.T("Tunjukkan"), true, delegate { ShowFeature(f.Id); });
                    show.AccessibleDescription = row.Title;
                    tabFocus["show"] = show;
                    body.Add(show);
                }
                if (f.Page.Length > 0 || !state.Nyala)
                {
                    var set = Button(Lang.T("Atur"), false, delegate { GuideSet(f); });
                    set.AccessibleDescription = row.Title;
                    body.Add(set);
                }
                body.Arrange();
                return body;
            }

            // Same handler as the setting's own row
            void GuideSwitch(Fitur f)
            {
                if (IsDisposed || guideAll == null) return;
                guideFocus = f.Id;
                TurnOn(f.FlipKey);
                // The knob finishes before the line goes
                var wait = new Timer { Interval = Anim.Reduced ? 1 : 220 };
                wait.Tick += delegate
                {
                    wait.Stop();
                    wait.Dispose();
                    if (!IsDisposed) GuideRecheck();
                };
                wait.Start();
            }

            void TurnOn(string key)
            {
                var owner = Fitur.Kunci(key);
                if (owner != null)
                {
                    var rows = new List<KitRow>();
                    Build(owner.Page, rows, false);
                    string want = Lang.T(owner.Row);
                    var row = rows.Find(r => r.Title == want);
                    var sw = row == null ? null : SwitchIn(row.Field);
                    if (sw != null) sw.Checked = true;
                    foreach (var r in rows)
                    {
                        if (r.Field != null) r.Field.Dispose();
                        r.Dispose();
                    }
                }
                if (!island.KunciNyala(key)) island.SetFlag(key, true);
            }

            static KitSwitch SwitchIn(Control c)
            {
                if (c == null) return null;
                var sw = c as KitSwitch;
                if (sw != null) return sw;
                foreach (Control k in c.Controls) if ((sw = SwitchIn(k)) != null) return sw;
                return null;
            }

            // Update states where they stand
            void GuideRecheck()
            {
                if (!IsGuide(section)) return;
                foreach (var r in guideRows.ToArray())
                {
                    var row = r as KitLipat;
                    if (row == null || row.IsDisposed) continue;
                    var f = Fitur.Cari(row.Id);
                    var state = island.CekFitur(f);
                    GuideAside(row, state, (string)row.Tag);
                    var body = row.Expanded && row.Body.Count > 0 ? row.Body[0] as FiturIsi : null;
                    if (body == null || body.Sentence == (state.Nyala ? null : state.Kalimat)) continue;
                    bool held = body.ContainsFocus || guideFocus == row.Id;
                    SetFold(row, false, false);
                    SetFold(row, true, false);
                    if (held) row.Focus();
                }
                var focus = GuideFind(guideFocus);
                if (focus != null && !focus.ContainsFocus && ContainsFocus) focus.Focus();
                guideFocus = null;
            }

            // After a full page build
            void GuideShown()
            {
                var open = GuideFind(guideFeature);
                if (open != null && open.Expanded)
                {
                    if (open.Body.Count > 0) content.ScrollControlIntoView(open.Body[0]);
                    content.ScrollControlIntoView(open);
                }
                var focus = GuideFind(guideFocus);
                if (focus != null) focus.Focus();
            }

            // Open one feature on its chapter page
            void ShowGuide(string id)
            {
                GuideData();
                var f = Fitur.Cari(id);
                if (f == null) return;
                section = "panduan-" + f.Bab;
                guideFeature = guideFocus = id;
                building = true;
                search.Text = "";
                building = false;
                Fill(Slide);
                side.RevealSelected();
                guideFocus = null;
            }

            void GuideSet(Fitur f)
            {
                var state = island.CekFitur(f);
                string page = state.Nyala ? f.Page : state.Page, row = state.Nyala ? f.Row : state.Row;
                guideFrom = new GuideOrigin { Target = Resolve(page), Back = section, Id = f.Id, Scroll = -content.AutoScrollPosition.Y };
                // The button's page is replaced
                string title = row.Length > 0 ? Lang.T(row) : "";
                BeginInvoke(new Action(delegate
                {
                    island.OpenPrefsRow(page, title);
                    if (title.Length > 0) island.prefs.BeginInvoke(new Action(delegate { LandNear(title); }));
                }));
            }

            // Hidden row: light its parent instead
            internal void LandNear(string title)
            {
                if (spotRow != null && !spotRow.IsDisposed && spotRow.Title == title) return;
                var rows = new List<KitRow>();
                Build(section, rows, false);
                for (int i = rows.FindIndex(r => r.Title == title) - 1; i >= 0; i--)
                {
                    spotRow = null;
                    Spot(rows[i].Title);
                    if (spotRow != null) break;
                }
                foreach (var r in rows)
                {
                    if (r.Field != null) r.Field.Dispose();
                    r.Dispose();
                }
            }

            bool GuideBack()
            {
                var from = guideFrom;
                if (from == null || section != from.Target || section == from.Back) return false;
                guideFrom = null;
                section = from.Back;
                guideFeature = guideFocus = from.Id;
                Fill(Slide);
                content.AutoScrollPosition = new Point(0, from.Scroll);
                side.RevealSelected();
                guideFocus = null;
                return true;
            }

            // Up and Down between entries, Escape layers
            bool GuideKey(Keys keys)
            {
                if (keys == (Keys.Control | Keys.F))
                {
                    var box = section == "panduan" && guideField != null ? guideField.Box : search;
                    box.Focus();
                    box.SelectAll();
                    return true;
                }
                bool tours = section == "tur";
                if (!(tours || IsGuide(section)) || search.Focused) return false;
                Control focus = ActiveControl;
                while (focus is ContainerControl && ((ContainerControl)focus).ActiveControl != null) focus = ((ContainerControl)focus).ActiveControl;
                bool typing = guideField != null && focus == guideField.Box;
                if (keys == Keys.Escape || keys == Keys.Left)
                {
                    if (typing)
                    {
                        if (keys == Keys.Left) return false;
                        if (guideField.Box.TextLength > 0) { guideField.Box.Text = ""; GuideQueryNow(); }
                        else if (guideRows.Count > 0) GuideStep(guideRows[0]);
                        return true;
                    }
                    var body = focus == null ? null : focus.Parent as FiturIsi;
                    var row = body == null ? null : guideRows.Find(r => r is KitLipat && ((KitLipat)r).Body.Contains(body)) as KitLipat;
                    if (row == null) return false;
                    GuideStep(row);
                    row.Fire();
                    return true;
                }
                if (keys != Keys.Up && keys != Keys.Down) return false;
                int at = guideRows.IndexOf(focus as NavRow);
                if (at < 0)
                {
                    if (keys != Keys.Down || guideRows.Count == 0 || !(typing || focus is PageHeader)) return false;
                    if (typing) GuideQueryNow();
                    if (guideRows.Count > 0) GuideStep(guideRows[0]);
                    return true;
                }
                if (keys == Keys.Up && at == 0)
                {
                    Control head;
                    if (tours) SelectNextControl(guideRows[0], false, true, true, false);
                    else if (guideField != null) guideField.Box.Focus();
                    else if (tabFocus.TryGetValue("head", out head)) head.Focus();
                    return true;
                }
                GuideStep(guideRows[Math.Max(0, Math.Min(guideRows.Count - 1, at + (keys == Keys.Up ? -1 : 1)))]);
                return true;
            }

            void GuideStep(NavRow row)
            {
                KitInk.ByMouse = false;
                row.Focus();
                content.ScrollControlIntoView(row);
                row.Invalidate();
            }

            // At most three features under results
            int GuideUnderSearch(string q)
            {
                if (q.Length < 2) return 0;
                GuideData();
                if (guideCari == null) guideCari = new CariFitur(guideAll);
                bool close;
                var hits = guideCari.Rank(q, out close);
                if (close || hits.Count == 0) return 0;
                var rows = new List<KitRow>();
                for (int i = 0; i < hits.Count && i < 3; i++)
                {
                    string id = hits[i].Id, chapter = hits[i].Bab;
                    var bab = Fitur.Babak.Find(b => b.Id == chapter);
                    rows.Add(Link(Naskah.Nama(id), bab == null ? "" : bab.Nama, '\uE736', delegate { BeginInvoke(new Action(delegate { ShowGuide(id); })); }));
                }
                Caption(Lang.T("Panduan"));
                Group(rows);
                return rows.Count;
            }
        }

        // Open feature: texts, state, buttons
        internal sealed class FiturIsi : Panel
        {
            const TextFormatFlags Wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
            readonly float s;
            readonly List<KitButton> buttons = new List<KitButton>();
            KitSwitch sw;
            Rectangle jelas, head, cara, line;
            public string Jelas = "", Cara = "", Sentence;

            public FiturIsi(float ui, int width)
            {
                s = ui;
                Width = width;
                BackColor = KitInk.Group;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                AccessibleRole = AccessibleRole.Grouping;
            }

            public void State(string sentence, KitSwitch toggle)
            {
                Sentence = sentence;
                sw = toggle;
                if (sw != null) Controls.Add(sw);
            }

            public void Add(KitButton b)
            {
                buttons.Add(b);
                Controls.Add(b);
            }

            Font Body() { return new Font(Ink.MenuFamily, 13.5f * s, GraphicsUnit.Pixel); }
            Font Small() { return new Font(Ink.MenuFamily, 12f * s, GraphicsUnit.Pixel); }

            static int Tall(string text, Font f, int width)
            {
                return TextRenderer.MeasureText(text, f, new Size(width, int.MaxValue), Wrap).Height;
            }

            // Sets every box and the height
            public void Arrange()
            {
                int x = (int)(16 * s), w = Math.Min((int)(560 * s), Width - 2 * x), y = (int)(2 * s);
                using (var body = Body())
                using (var small = Small())
                {
                    jelas = new Rectangle(x, y, w, Tall(Jelas, body, w));
                    y = jelas.Bottom + (int)(12 * s);
                    head = new Rectangle(x, y, w, Tall(Lang.T("Cara memakai"), small, w));
                    y = head.Bottom + (int)(4 * s);
                    cara = new Rectangle(x, y, w, Tall(Cara, body, w));
                    y = cara.Bottom;
                    AccessibleName = Jelas + " " + Cara;
                    if (Sentence != null)
                    {
                        y += (int)(12 * s);
                        int right = Width - x, room = right - x - (sw == null ? 0 : sw.Width + (int)(12 * s));
                        int h = Tall(Sentence, body, room), row = Math.Max(h, (int)(28 * s));
                        line = new Rectangle(x, y + (int)(6 * s) + (row - h) / 2, room, h);
                        if (sw != null) sw.Location = new Point(right - sw.Width, y + (int)(6 * s) + (row - sw.Height) / 2);
                        y += (int)(6 * s) + row;
                    }
                }
                if (buttons.Count > 0)
                {
                    y += (int)(12 * s);
                    int at = x;
                    foreach (var b in buttons)
                    {
                        b.Location = new Point(at, y);
                        at += b.Width + (int)(8 * s);
                    }
                    y += buttons[0].Height;
                }
                Height = y + (int)(16 * s);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                KitInk.Smooth(g);
                // Keeps the group's rounded bottom
                if (Parent != null && Bottom >= Parent.Height - 1)
                {
                    g.Clear(KitInk.Window);
                    using (var path = Ink.Round(new RectangleF(0, -16 * s, Width - 1, Height - 1 + 16 * s), 12 * s))
                    using (var b = new SolidBrush(KitInk.Group)) g.FillPath(b, path);
                }
                else
                {
                    // Same right edge as the group
                    g.Clear(KitInk.Window);
                    using (var b = new SolidBrush(KitInk.Group)) g.FillRectangle(b, -1, -1, Width, Height + 2);
                }
                using (var body = Body())
                using (var small = Small())
                {
                    TextRenderer.DrawText(g, Jelas, body, jelas, KitInk.Text, Wrap);
                    TextRenderer.DrawText(g, Lang.T("Cara memakai"), small, head, KitInk.Sub, Wrap);
                    TextRenderer.DrawText(g, Cara, body, cara, KitInk.Text, Wrap);
                    if (Sentence == null) return;
                    int top = cara.Bottom + (int)(9 * s);
                    using (var pen = new Pen(KitInk.Line, 1f)) g.DrawLine(pen, 16 * s, top, Width - 16 * s, top);
                    TextRenderer.DrawText(g, Sentence, body, line, KitInk.Sub, Wrap);
                }
            }
        }

        // Empty search: sentence and two ways out
        sealed class GuideKosong : Panel
        {
            readonly float s;
            readonly string text;
            readonly List<KitButton> buttons = new List<KitButton>();

            public GuideKosong(float ui, int width, string sentence)
            {
                s = ui;
                text = AccessibleName = sentence;
                Size = new Size(width, (int)(140 * ui));
                BackColor = KitInk.Group;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            }

            public void Add(KitButton b)
            {
                buttons.Add(b);
                Controls.Add(b);
            }

            public void Arrange()
            {
                int gap = (int)(8 * s), w = -gap;
                foreach (var b in buttons) w += b.Width + gap;
                int x = (Width - w) / 2;
                foreach (var b in buttons)
                {
                    b.Location = new Point(x, (int)(88 * s));
                    x += b.Width + gap;
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                KitInk.Smooth(g);
                g.Clear(KitInk.Window);
                using (var path = Ink.Round(new RectangleF(0, 0, Width - 1, Height - 1), 12 * s))
                using (var b = new SolidBrush(KitInk.Group)) g.FillPath(b, path);
                using (var f = new Font(Ink.MenuFamily, 13.5f * s, GraphicsUnit.Pixel))
                    TextRenderer.DrawText(g, text, f, new Rectangle((int)(20 * s), (int)(20 * s), Width - (int)(40 * s), (int)(56 * s)),
                        KitInk.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }
        }
    }
}
