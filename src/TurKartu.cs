using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tepi
{
    // The tour card beside the island
    partial class Island
    {
        sealed class TourCard : KitWindow
        {
            readonly Island isle;
            readonly Label count = new Label(), title = new Label(), body = new Label(), note = new Label(), done = new Label();
            readonly KitButton[] acts = { new KitButton(), new KitButton(), new KitButton() };
            readonly KitButton skip = new KitButton(), back = new KitButton(), next = new KitButton();
            readonly TurPicture picture = new TurPicture();
            readonly Func<float, bool> move;
            // Never takes focus once shown quietly
            bool quiet, shownOnce, leaving, finished;
            int at, total, actCount;
            TurStep step;
            bool stepDone;
            float wide = CardW;
            Rectangle doneAt;
            Point from, target;
            float glide = 1, fade = 1, fadeTo = 1;

            [DllImport("user32.dll")] static extern bool ReleaseCapture();
            [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

            public TourCard(Island isle, bool auto)
            {
                this.isle = isle;
                quiet = auto;
                Text = Lang.T("Tur Tepi");
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                // Born on the island's screen (DPI)
                var mon = isle.monitorPx;
                Location = new Point(mon.Left + mon.Width / 2, mon.Top + mon.Height / 2);
                move = Animate;
                foreach (var l in new[] { count, title, body, note, done })
                {
                    l.AutoSize = false;
                    l.UseMnemonic = false;
                    l.MouseDown += (s, e) => Drag(e);
                    Controls.Add(l);
                }
                Controls.Add(picture);
                for (int i = 0; i < acts.Length; i++)
                {
                    int n = i;
                    acts[i].Click += delegate { Act(n); };
                    Controls.Add(acts[i]);
                }
                skip.Click += delegate { Close(); };
                picture.Isle = isle;
                back.Click += delegate { isle.TourGo(at - 1); };
                next.Click += delegate { isle.TourGo(at + 1); };
                Controls.Add(skip);
                Controls.Add(back);
                Controls.Add(next);
            }

            protected override CreateParams CreateParams
            {
                get
                {
                    var cp = base.CreateParams;
                    // Topmost and a system shadow
                    cp.ExStyle |= Native.WS_EX_TOPMOST;
                    cp.ClassStyle |= 0x20000;
                    return cp;
                }
            }

            protected override bool ShowWithoutActivation { get { return quiet; } }

            public void SetStep(TurStep s, int index, int count)
            {
                step = s;
                at = index;
                total = count;
                stepDone = false;
                note.Text = NoteFor(s);
                SetActions();
                Arrange(wide);
                if (Form.ActiveForm == this) Primary().Focus();
                else ActiveControl = Primary();
            }

            bool Solo { get { return isle.turPlay != null && isle.turPlay.Solo; } }

            // "Dock · 3 dari 10"
            string Where(bool strip)
            {
                var isi = step.Isi;
                if (isi == null) return total > 1 && !strip ? Lang.F("{0} dari {1}", at + 1, total) : "";
                string chapter = isi.Chapter ?? "";
                if (isi.Of < 1 || Solo) return chapter;
                string n = Lang.F("{0} dari {1}", isi.At, isi.Of);
                return chapter.Length > 0 ? chapter + " · " + n : n;
            }

            // The one button a named step has
            string OneAction()
            {
                var isi = step.Isi;
                if (step.Off || isi.Act == TurTombol.SetUp) return isi.Do != null && !Solo ? Lang.T("Atur") : "";
                if (isi.Act == TurTombol.Open) return Lang.T("Bukakan");
                if (isi.Act != TurTombol.Try) return "";
                bool lyric = step.With == "Window:lirik" || step.Arg == "lirik";
                return lyric && isle.LyricWinWanted ? "" : Lang.T("Coba ini");
            }

            string NoteFor(TurStep s)
            {
                if (s.Off) return Lang.T("Bagian ini sedang mati. Gambarnya menunjukkan tampilannya kalau dinyalakan.");
                if (s.Kind == TurKind.Row && isle.RowSwitch.Length > 0) return Lang.F("Baris ini tampil setelah {0} dinyalakan.", isle.RowSwitch);
                if (s.Named) return isle.StageFake ? Lang.T("Ini contoh. Tidak ada yang disimpan.") : "";
                if (s.Kind == TurKind.Message || s.Kind == TurKind.DockNote) return Lang.T("Ini contoh, bukan pesan sungguhan.");
                return s.Kind == TurKind.Song && isle.turSong != null ? Lang.T("Ini contoh, bukan lagu sungguhan.") : "";
            }

            void SetActions()
            {
                var names = new List<string>();
                if (step.Named) { if (OneAction().Length > 0) names.Add(OneAction()); }
                else switch (step.Kind)
                {
                    case TurKind.Open: names.Add(Lang.T("Bukakan")); break;
                    case TurKind.Hide: names.Add(Lang.T("Coba ini")); break;
                    case TurKind.Choose: names.Add("Island"); names.Add("Dock"); names.Add(Lang.T("Keduanya")); break;
                    case TurKind.Menu: names.Add(Lang.T("Buka Mulai cepat")); names.Add(Lang.T("Pilih Profil")); break;
                    case TurKind.DockAsk: names.Add(Lang.T("Nyalakan Dock")); break;
                }
                if (step.LyricWin && !isle.LyricWinWanted) names.Add(Lang.T("Coba ini"));
                if (step.Link != null) names.Add(Lang.T("Buka Pengaturan"));
                actCount = names.Count;
                for (int i = 0; i < acts.Length; i++) acts[i].Text = i < actCount ? names[i] : "";
            }

            void Act(int i)
            {
                if (step.Named)
                {
                    if (step.Off || step.Isi.Act == TurTombol.SetUp) isle.TourSetUp();
                    else isle.TourTry();
                    return;
                }
                switch (step.Kind)
                {
                    case TurKind.Choose: isle.TourChoose(i); return;
                    case TurKind.Menu:
                        if (i == 0) isle.TourFollow(null, null);
                        else { isle.FinishTour(); isle.ShowProfileCard(); }
                        return;
                    case TurKind.DockAsk: isle.TourTurnDockOn(); return;
                }
                if (step.Link != null) isle.TourFollow(step.Link, step.LinkRow);
                else isle.TourTry();
            }

            public void Note(string text)
            {
                note.Text = text ?? NoteFor(step);
                Arrange(wide);
                isle.PlaceTour();
                if (text != null) isle.Announce(text);
            }

            // Known only once the page is open
            public void CheckNote() { if (note.Text != NoteFor(step)) Note(null); }

            public void Done()
            {
                stepDone = true;
                Arrange(wide);
                isle.PlaceTour();
                if (Form.ActiveForm == this) next.Focus();
                else ActiveControl = next;
            }

            KitButton Primary() { return step.Kind == TurKind.DockAsk ? acts[0] : Solo ? skip : next; }

            // The action outranks Lanjut until done
            bool ActFirst()
            {
                if (step.Named) return actCount > 0 && !step.Off && step.Isi.Act != TurTombol.SetUp;
                return step.Kind == TurKind.Open || step.Kind == TurKind.Hide;
            }

            // Lays out at width, returns size
            public Size Fit(float widthDip)
            {
                if (step != null && Math.Abs(widthDip - wide) > 0.5f) Arrange(widthDip);
                return ClientSize;
            }

            public override void Relayout()
            {
                if (step == null) return;
                Arrange(wide);
                isle.PlaceTour();
            }

            void Arrange(float widthDip)
            {
                wide = widthDip;
                float s = Ui;
                Func<float, int> u = v => (int)Math.Round(v * s);
                // Narrow column, or a low wide strip
                bool narrow = widthDip < 300, slim = widthDip < 260, strip = widthDip > 500, drawn = step.Kind == TurKind.Picture, sketch = step.Kind == TurKind.Sketch;
                int w = u(widthDip), pad = u(widthDip < 170 ? 10 : slim ? 13 : narrow ? 16 : sketch ? 20 : 22), inner = w - pad * 2;
                SuspendLayout();
                BackColor = KitInk.Window;
                Native.DarkFrame(Handle, !Ink.Light);
                count.Text = Where(strip);
                title.Text = step.Title;
                body.Text = step.Body;
                done.Text = Lang.T("Berhasil");
                int y = u(strip ? 14 : 18), left = pad, column = inner, foot = 0;
                picture.Visible = drawn || sketch;
                picture.Ui = s;
                picture.Step = sketch ? step : null;
                if (sketch && strip)
                {
                    // Low screens: picture beside the words
                    int pw = Math.Min(u(340), (int)(inner * 0.565f));
                    picture.SetBounds(pad, y + u(4), pw, pw / 2);
                    foot = picture.Bottom;
                    left = picture.Right + u(18);
                    column = pad + inner - left;
                }
                int room = column;
                if (strip && !sketch && count.Text.Length > 0)
                {
                    // Chapter line shares the title's row
                    Put(count, 12f, KitInk.Sub, pad, y, inner);
                    int cw = Math.Min(inner / 2, TextRenderer.MeasureText(count.Text, count.Font).Width + u(4));
                    count.SetBounds(pad + inner - cw, y + u(4), cw, count.Height);
                    room = inner - cw - u(16);
                }
                else y = Put(count, slim ? 11.5f : 12f, KitInk.Sub, left, y, column) + (count.Text.Length > 0 ? u(4) : 0);
                y = Put(title, slim ? 15f : 17f, KitInk.Text, left, y, room) + u(strip ? 2 : slim ? 4 : 6);
                y = Put(body, slim ? 12.5f : 13.5f, KitInk.Text, left, y, column);
                if (sketch && !strip)
                {
                    int pw = Math.Min(u(340), inner);
                    picture.SetBounds(pad, y + u(12), pw, pw / 2);
                    y = picture.Bottom;
                }
                if (note.Text.Length > 0) y = Put(note, slim ? 11.5f : 12.5f, KitInk.Sub, left, y + u(8), column);
                else note.Visible = false;
                y = Math.Max(y, foot);
                if (drawn)
                {
                    picture.SetBounds(pad, y + u(10), inner, u(86));
                    y = picture.Bottom;
                }
                if (drawn || sketch) picture.Invalidate();
                // Finished action turns into a check
                doneAt = Rectangle.Empty;
                done.Visible = stepDone;
                if (stepDone && !strip)
                {
                    y += u(12);
                    doneAt = new Rectangle(pad, y, u(20), u(22));
                    Put(done, 13f, KitInk.Text, pad + u(24), y + u(2), inner - u(24));
                    y = doneAt.Bottom;
                }
                int shown = stepDone ? 0 : actCount;
                for (int i = 0; i < acts.Length; i++) acts[i].Visible = i < shown;
                for (int i = 0; i < shown; i++) acts[i].Primary = ActFirst() || step.Kind == TurKind.DockAsk;
                bool ask = step.Kind == TurKind.DockAsk, alone = ask || Solo;
                skip.Text = step.Named && step.Isi.Close != null ? step.Isi.Close : Lang.T("Tutup");
                back.Text = Lang.T("Kembali");
                next.Text = step.Named && step.Isi.Next != null ? step.Isi.Next : at == total - 1 ? Lang.T("Selesai") : Lang.T("Lanjut");
                next.Primary = !ask && (stepDone || (!ActFirst() && step.Kind != TurKind.Choose));
                skip.Primary = Solo && (stepDone || !ActFirst());
                bool hasBack = at > 0 && !alone;
                back.Visible = hasBack;
                next.Visible = !alone;
                AcceptButton = Primary();
                // Narrow column: two buttons a row
                bool pairs = narrow && shown < 2 && Pairs(shown, pad, y + u(14), inner, hasBack, !alone, out y);
                if (!pairs)
                {
                    if (shown > 0 && !strip) y = Row(acts, shown, pad, y + u(14), inner, step.Kind == TurKind.Choose);
                    y = Footer(pad, y + u(strip ? 8 : 16), inner, hasBack, !alone);
                }
                // Strip: actions share the footer row
                if (strip && shown > 0) Row(acts, shown, skip.Right + u(8), skip.Top, inner - skip.Width - u(8), false);
                if (strip && stepDone)
                {
                    doneAt = new Rectangle(skip.Right + u(12), skip.Top + u(4), u(20), u(22));
                    Put(done, 13f, KitInk.Text, doneAt.Right + u(4), doneAt.Top + u(2), u(160));
                }
                y += u(strip ? 8 : 14);
                ClientSize = new Size(w, y);
                AccessibleName = title.Text;
                AccessibleDescription = body.Text + (note.Text.Length > 0 ? " " + note.Text : "");
                ResumeLayout(false);
                Invalidate(true);
            }

            int Put(Label l, float px, Color ink, int x, int y, int width)
            {
                // Visible reads false before the form shows
                bool has = l.Text.Length > 0;
                l.Visible = has;
                if (!has) return y;
                if (l.Font == null || Math.Abs(l.Font.Size - px * Ui) > 0.1f || l.Font.FontFamily.Name != Ink.MenuFamily) l.Font = UiFont(px);
                l.ForeColor = ink;
                l.BackColor = KitInk.Window;
                l.Padding = Padding.Empty;
                int h = l.GetPreferredSize(new Size(width, 0)).Height;
                l.SetBounds(x, y, width, h);
                return y + h;
            }

            int Wanted(KitButton b)
            {
                if (b.Font == null || Math.Abs(b.Font.Size - 12.5f * Ui) > 0.1f) b.Font = UiFont(12.5f);
                return TextRenderer.MeasureText(b.Text, b.Font).Width + (int)Math.Round(28 * Ui);
            }

            // Side by side, else stacked
            int Row(KitButton[] list, int n, int x, int y, int width, bool equal)
            {
                int h = (int)Math.Round(30 * Ui), gap = (int)Math.Round(8 * Ui), widest = 0, sum = gap * (n - 1);
                for (int i = 0; i < n; i++) { int w = Wanted(list[i]); widest = Math.Max(widest, w); sum += w; }
                if (equal) sum = widest * n + gap * (n - 1);
                if (sum > width)
                {
                    for (int i = 0; i < n; i++) list[i].SetBounds(x, y + i * (h + gap), width, h);
                    return y + n * (h + gap) - gap;
                }
                int left = x;
                for (int i = 0; i < n; i++)
                {
                    int w = equal ? widest : Wanted(list[i]);
                    list[i].SetBounds(left, y, w, h);
                    left += w + gap;
                }
                return y + h;
            }

            // Filled from the bottom, odd one topmost
            bool Pairs(int shown, int x, int y, int width, bool hasBack, bool hasNext, out int end)
            {
                int h = (int)Math.Round(30 * Ui), gap = (int)Math.Round(8 * Ui), half = (width - gap) / 2;
                var list = new List<KitButton> { skip };
                if (shown > 0) list.Add(acts[0]);
                if (hasBack) list.Add(back);
                if (hasNext) list.Add(next);
                end = y - (int)Math.Round(14 * Ui);
                foreach (var b in list) if (Wanted(b) > half) return false;
                int i = 0;
                if (list.Count % 2 == 1) { list[i++].SetBounds(x, y, width, h); y += h + gap; }
                for (; i < list.Count; i += 2, y += h + gap)
                {
                    list[i].SetBounds(x, y, half, h);
                    list[i + 1].SetBounds(x + width - half, y, half, h);
                }
                end = y - gap;
                return true;
            }

            int Footer(int pad, int y, int inner, bool hasBack, bool hasNext)
            {
                int h = (int)Math.Round(30 * Ui), gap = (int)Math.Round(8 * Ui);
                int ws = Wanted(skip), wb = hasBack ? Wanted(back) : 0, wn = hasNext ? Wanted(next) : 0;
                if (ws + wb + wn + gap * 2 <= inner)
                {
                    int right = pad + inner;
                    if (hasNext) { next.SetBounds(right - wn, y, wn, h); right -= wn + gap; }
                    if (hasBack) back.SetBounds(right - wb, y, wb, h);
                    skip.SetBounds(pad, y, ws, h);
                    return y + h;
                }
                if (hasNext) { next.SetBounds(pad, y, inner, h); y += h + gap; }
                if (hasBack) { back.SetBounds(pad, y, inner, h); y += h + gap; }
                skip.SetBounds(pad, y, inner, h);
                return y + h;
            }

            public void Reveal()
            {
                leaving = false;
                fadeTo = 1;
                if (!shownOnce)
                {
                    shownOnce = true;
                    Show();
                    quiet = true;
                    return;
                }
                if (!Visible) Visible = true;
                if (Anim.Reduced) { fade = 1; Opacity = 1; }
                else KitMotion.Run(move);
            }

            // Stepping aside, 120 ms
            public void Away()
            {
                if (!Visible) return;
                leaving = true;
                fadeTo = 0;
                if (Anim.Reduced) { fade = 0; Visible = false; }
                else { fade = (float)Opacity; KitMotion.Run(move); }
            }

            // Closed by the tour itself
            public void Finish()
            {
                if (finished) return;
                finished = true;
                if (Visible) Close();
                else Dispose();
            }

            public void Glide(Point to)
            {
                if (to == target && Location == to) return;
                target = to;
                if (!shownOnce || !Visible || Anim.Reduced) { glide = 1; Location = to; return; }
                from = Location;
                glide = 0;
                KitMotion.Run(move);
            }

            bool Animate(float dt)
            {
                if (IsDisposed) return false;
                bool more = false;
                if (glide < 1)
                {
                    glide = Math.Min(1, glide + dt / 0.22f);
                    float k = Ease.OutCubic(glide);
                    Location = new Point(from.X + (int)Math.Round((target.X - from.X) * k), from.Y + (int)Math.Round((target.Y - from.Y) * k));
                    more = glide < 1;
                }
                if (fade != fadeTo)
                {
                    fade = fadeTo > fade ? Math.Min(1, fade + dt / 0.12f) : Math.Max(0, fade - dt / 0.12f);
                    Opacity = fade;
                    if (fade != fadeTo) more = true;
                    else if (leaving) Visible = false;
                }
                return more;
            }

            protected override void OnFormClosed(FormClosedEventArgs e)
            {
                base.OnFormClosed(e);
                finished = true;
                isle.TourCardClosed(this);
            }

            protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Drag(e); }

            void Drag(MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                ReleaseCapture();
                SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
            }

            protected override void WndProc(ref Message m)
            {
                // Dragged: stays put for this step
                if (m.Msg == 0x0231 && isle.stage != null) { isle.stage.Dragged = true; glide = 1; }
                base.WndProc(ref m);
            }

            protected override bool ProcessCmdKey(ref Message msg, Keys keys)
            {
                if (step != null && step.Kind != TurKind.DockAsk && !Solo)
                {
                    if (keys == Keys.Left) { if (at > 0) isle.TourGo(at - 1); return true; }
                    if (keys == Keys.Right) { isle.TourGo(at + 1); return true; }
                }
                return base.ProcessCmdKey(ref msg, keys);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                var g = e.Graphics;
                KitInk.Smooth(g);
                float s = Ui;
                // Grabber: the card can be dragged
                using (var path = Ink.Round(new RectangleF(ClientSize.Width / 2f - 18 * s, 7 * s, 36 * s, 4 * s), 2 * s))
                using (var b = new SolidBrush(KitInk.Line)) g.FillPath(b, path);
                if (doneAt.IsEmpty) return;
                using (var f = new Font(Ink.IconFamily, 14f * s, GraphicsUnit.Pixel))
                    KitInk.Draw(g, ((char)0xE73E).ToString(), f, KitInk.Text, doneAt, ContentAlignment.MiddleCenter);
            }
        }

        // Still drawing inside the card
        sealed class TurPicture : Control
        {
            public float Ui = 1f;
            public Island Isle;
            // Sketch of this step, or null
            TurStep step;

            public TurStep Step
            {
                get { return step; }
                set
                {
                    step = value;
                    AccessibleName = value != null ? Lang.F("Gambar contoh: {0}", value.Title) : Lang.T("Contoh kartu izin dengan tombol Tolak dan Izinkan");
                }
            }

            public TurPicture()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
                SetStyle(ControlStyles.Selectable, false);
                TabStop = false;
                AccessibleRole = AccessibleRole.Graphic;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                KitInk.Smooth(g);
                g.Clear(KitInk.Window);
                if (step != null)
                {
                    float k = Width / SketchW;
                    g.ScaleTransform(k, k);
                    using (var p = new Painter { G = g, HalfPx = 0.5f / k }) Sketsa.Draw(step.Arg, step.Id, step.Ring, p, () => Isle.PaintOffView(g, k));
                    return;
                }
                float s = Ui;
                var box = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
                using (var path = Ink.Round(box, 10 * s))
                {
                    using (var b = new SolidBrush(KitInk.Group)) g.FillPath(b, path);
                    using (var pen = new Pen(KitInk.Line)) g.DrawPath(pen, path);
                }
                using (var bold = new Font(Ink.MenuFamily, 13f * s, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var small = new Font(Ink.MenuFamily, 12f * s, GraphicsUnit.Pixel))
                {
                    int pad = (int)(12 * s), line = (int)(18 * s);
                    KitInk.Draw(g, "npm test", bold, KitInk.Text, new RectangleF(pad, 10 * s, Width - pad * 2, line), ContentAlignment.MiddleLeft);
                    KitInk.Draw(g, Lang.T("Contoh"), small, KitInk.Sub, new RectangleF(pad, 28 * s, Width - pad * 2, line), ContentAlignment.MiddleLeft);
                    float w = (Width - pad * 2 - 8 * s) / 2, y = Height - 36 * s, h = 26 * s;
                    for (int i = 0; i < 2; i++)
                    {
                        var r = new RectangleF(pad + i * (w + 8 * s), y, w, h);
                        using (var path = Ink.Round(r, h / 2))
                        using (var b = new SolidBrush(i == 1 ? KitInk.Accent : KitInk.Hover)) g.FillPath(b, path);
                        KitInk.Draw(g, Lang.T(i == 1 ? "Izinkan" : "Tolak"), small, i == 1 ? KitInk.OnAccent : KitInk.Text, r, ContentAlignment.MiddleCenter);
                    }
                }
            }
        }
    }
}
