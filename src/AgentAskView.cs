using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    // Island card for AskUserQuestion: options, "Other", Send
    partial class Island
    {
        const float AskW = 480, AskTop = 64, AskOtherH = 34;
        const int AskQuestionLines = 4;

        AskQuestion AskPage(Approval a)
        {
            a.Page = Math.Max(0, Math.Min(a.Questions.Count - 1, a.Page));
            return a.Questions[a.Page];
        }

        float AskQuestionH(AskQuestion q)
        {
            var f = Ink.Text(13.5f);
            float lh = p.G == null ? 18f : f.GetHeight(p.G);
            float h = p.G == null ? lh : p.WrapHeight(q.Question, f, AskW - 56);
            return Math.Min(Math.Max(lh, h), lh * AskQuestionLines);
        }

        static float AskOptionH(AskOption o) { return o.Description.Length > 0 ? 46 : 34; }

        float AskHeight(Approval a)
        {
            var q = AskPage(a);
            float y = AskTop + AskQuestionH(q) + 12;
            foreach (var o in q.Options) y += AskOptionH(o) + 6;
            return y + AskOtherH + 12 + 32 + 16;
        }

        void DrawAsk(Approval a, float w, float h)
        {
            if (a.ShownUtc == default(DateTime)) a.ShownUtc = DateTime.UtcNow;
            bool armed = (DateTime.UtcNow - a.ShownUtc).TotalSeconds >= ArmSeconds;
            var q = AskPage(a);
            int n = a.Questions.Count, page = a.Page;
            var picked = a.Picked[page];
            string other = a.Other[page];

            string who = a.Project + (a.Profile.Length > 0 ? " · " + a.Profile : "");
            if (approvals.Count > 1) who = "1/" + approvals.Count + " · " + who;
            p.Text(a.Agent + Lang.T(" bertanya"), Ink.Semi(14.5f), p.T.Text, 28, 28, w - 204, StringAlignment.Near);
            p.TextRight(who, Ink.Small(11.5f), p.T.Sub, w - 28, 28);

            // Header, how many to pick, pager
            string head = q.Header.Length > 0 ? q.Header : Lang.T("Pertanyaan");
            float pagerW = n > 1 ? 86 : 0;
            p.Text(head, Ink.Semi(12f), p.T.Text, 28, 51, Math.Min(200, w - 56 - pagerW), StringAlignment.Near);
            float lx = 28 + Math.Min(200, p.Measure(head, Ink.Semi(12f))) + 8;
            p.Text(q.Multi ? Lang.T("pilih beberapa") : Lang.T("pilih satu"), Ink.Text(12f), p.T.Sub, lx, 51, w - lx - 28 - pagerW, StringAlignment.Near);
            if (n > 1)
            {
                var prev = new RectangleF(w - 28 - pagerW, 40, 24, 22);
                var next = new RectangleF(w - 28 - 24, 40, 24, 22);
                if (page > 0 && (HoverK("askPrev") > 0 || Pressed("askPrev"))) p.FillRound(prev, 8, SoftFill("askPrev"));
                if (page < n - 1 && (HoverK("askNext") > 0 || Pressed("askNext"))) p.FillRound(next, 8, SoftFill("askNext"));
                p.TextCenter("‹", Ink.Semi(14f), page > 0 ? p.T.Text : p.T.Faint, prev.X + 12, 51);
                p.TextCenter((page + 1) + "/" + n, Ink.Small(11.5f), p.T.Sub, (prev.Right + next.X) / 2, 51);
                p.TextCenter("›", Ink.Semi(14f), page < n - 1 ? p.T.Text : p.T.Faint, next.X + 12, 51);
                if (page > 0) AddHit(prev, "askPrev", delegate { a.Page--; Kick(); });
                if (page < n - 1) AddHit(next, "askNext", delegate { a.Page++; Kick(); });
            }

            // Question, up to four lines
            float qh = AskQuestionH(q);
            var st = g.Save();
            g.IntersectClip(new RectangleF(28, AskTop - 2, w - 56, qh + 4));
            p.TextBox(q.Question, Ink.Text(13.5f), p.T.Text, new RectangleF(28, AskTop, w - 56, qh + 60));
            g.Restore(st);

            float y = AskTop + qh + 12;
            for (int i = 0; i < q.Options.Count; i++)
            {
                var o = q.Options[i];
                var r = new RectangleF(16, y, w - 32, AskOptionH(o));
                int at = i;
                AskRow(r, "askOpt" + i, o.Label, o.Description, picked.Contains(i), q.Multi, delegate { AskPick(a, at); });
                y += r.Height + 6;
            }
            var or = new RectangleF(16, y, w - 32, AskOtherH);
            AskRow(or, "askOther", other.Length > 0 ? Lang.T("Lainnya: ") + other : Lang.T("Lainnya…"), "", other.Length > 0, q.Multi, delegate { AskOther(a); });
            y += AskOtherH + 12;

            // Send on the last page, Next before it
            bool last = page == n - 1;
            bool ready = last ? AgentAsk.Answers(a) != null : AgentAsk.Value(q, picked, other) != null;
            bool locked = !ready || (last && !armed);
            var send = new RectangleF(w - 16 - 112, y, 112, 32);
            var deny = new RectangleF(send.X - 8 - 92, y, 92, 32);
            float ss = Squish("askSend", send, 0.95f);
            if (locked) p.StrokeRound(send, 10, p.T.Faint, 1.2f);
            else p.FillRound(send, 10, Pressed("askSend") ? Ink.A(p.T.Text, 0.68f) : Ink.A(p.T.Text, 1 - 0.18f * HoverK("askSend")));
            p.TextCenter(last ? Lang.T("Kirim") : Lang.T("Lanjut"), Ink.Semi(13f), locked ? p.T.Faint : p.T.Bg, send.X + send.Width / 2, send.Y + 16);
            Unsquish(send, ss);
            float sd = Squish("deny", deny, 0.95f);
            if (HoverK("deny") > 0 || Pressed("deny")) p.FillRound(deny, 10, SoftFill("deny"));
            p.StrokeRound(deny, 10, p.T.Sub, 1.2f);
            p.TextCenter(Lang.T("Tolak"), Ink.Semi(13f), p.T.Text, deny.X + deny.Width / 2, deny.Y + 16);
            Unsquish(deny, sd);
            var term = new RectangleF(16, y, deny.X - 8 - 16, 32);
            if (HoverK("term") > 0 || Pressed("term")) p.FillRound(term, 10, SoftFill("term"));
            p.Icon(Ink.IcoTerminal, 12f, p.T.Sub, term.X + 17.2f, term.Y + 16);
            p.Text(Lang.T("Jawab di terminal"), Ink.Small(12f), SoftInk("term"), term.X + 31.2f, term.Y + 16, term.Width - 33, StringAlignment.Near);

            if (!locked)
                AddHit(send, "askSend", delegate
                {
                    if (!last) { a.Page++; Kick(); return; }
                    var answers = AgentAsk.Answers(a);
                    if (answers != null) Decide(a, "allow", answers);
                });
            AddHit(deny, "deny", delegate { Decide(a, "deny"); });
            AddHit(term, "term", delegate
            {
                AgentSession ts;
                sessions.TryGetValue(a.SessionId, out ts);
                Decide(a, null);
                FocusTerminal(ts);
            });
        }

        // One option: radio or checkbox, label, description
        void AskRow(RectangleF r, string id, string label, string desc, bool on, bool multi, Action act)
        {
            float sq = Squish(id, r, 0.98f);
            p.FillRound(r, 12, Pressed(id) ? p.T.FillHover : Ink.Mix(p.T.Fill, p.T.FillHover, HoverK(id)));
            if (on) p.StrokeRound(r, 12, p.T.Text, 1.4f);
            float cx = r.X + 20, cy = desc.Length > 0 ? r.Y + 16 : r.Y + r.Height / 2;
            var mark = new RectangleF(cx - 7, cy - 7, 14, 14);
            if (multi)
            {
                if (on) { p.FillRound(mark, 4, p.T.Text); p.Check(cx, cy, 10, p.T.Bg, 1); }
                else p.StrokeRound(mark, 4, p.T.Sub, 1.4f);
            }
            else
            {
                p.StrokeRound(mark, 7, on ? p.T.Text : p.T.Sub, 1.4f);
                if (on) p.Circle(cx, cy, 3.6f, p.T.Text);
            }
            p.Text(label, Ink.Semi(13f), p.T.Text, r.X + 38, cy, r.Width - 50, StringAlignment.Near);
            if (desc.Length > 0) p.Text(desc, Ink.Small(11.5f), p.T.Sub, r.X + 38, cy + 17, r.Width - 50, StringAlignment.Near);
            Unsquish(r, sq);
            AddHit(r, id, act);
        }

        void AskPick(Approval a, int i)
        {
            var q = AskPage(a);
            var list = a.Picked[a.Page];
            if (q.Multi) { if (!list.Remove(i)) list.Add(i); }
            else
            {
                list.Clear();
                list.Add(i);
                a.Other[a.Page] = "";
            }
            Kick();
        }

        // "Other": free text, replaces the pick in single-select
        void AskOther(Approval a)
        {
            var q = AskPage(a);
            int page = a.Page;
            OpenAskLine(Lang.T("Jawaban lain"), a.Other[page], Lang.T("Pakai"), text =>
            {
                if (!approvals.Contains(a)) return;
                a.Other[page] = AgentAsk.Clean(text);
                if (!q.Multi && a.Other[page].Length > 0) a.Picked[page].Clear();
                Kick();
            });
        }

        // Plan: keep planning, with optional feedback
        void AskPlanFeedback(Approval a)
        {
            OpenAskLine(Lang.T("Masukan untuk rencana (boleh kosong)"), "", Lang.T("Lanjut rencanakan"), text =>
            {
                if (approvals.Contains(a)) Decide(a, "deny", null, AgentAsk.CleanFeedback(text));
            });
        }

        AskLine askLine;

        void OpenAskLine(string cue, string value, string button, Action<string> done)
        {
            if (askLine != null && !askLine.IsDisposed) askLine.Close();
            if (keyboardMode) { keyboardReturn = IntPtr.Zero; ExitKeyboard(); }
            askLine = new AskLine(cue, value, button, done) { StartPosition = FormStartPosition.Manual };
            askLine.Show();
            // Under the pointer, inside the screen
            var area = Screen.FromPoint(Cursor.Position).WorkingArea;
            int x = Math.Max(area.X, Math.Min(area.Right - askLine.Width, Cursor.Position.X - askLine.Width / 2));
            int y = Math.Max(area.Y, Math.Min(area.Bottom - askLine.Height, Cursor.Position.Y + 24));
            askLine.Location = new Point(x, y);
            Native.SetForegroundWindow(askLine.Handle);
        }

        // Spoken names for the question card
        string AskLabel(string id)
        {
            if (approvals.Count == 0 || approvals[0].Kind != "question") return null;
            var a = approvals[0];
            var q = AskPage(a);
            if (id.StartsWith("askOpt", StringComparison.Ordinal))
            {
                int i;
                if (int.TryParse(id.Substring(6), out i) && i < q.Options.Count)
                    return q.Options[i].Label + (a.Picked[a.Page].Contains(i) ? ", " + Lang.T("dipilih") : "");
            }
            switch (id)
            {
                case "askOther": return a.Other[a.Page].Length > 0 ? Lang.T("Lainnya: ") + a.Other[a.Page] : Lang.T("Lainnya…");
                case "askPrev": return Lang.T("Pertanyaan sebelumnya");
                case "askNext": return Lang.T("Pertanyaan berikutnya");
                case "askSend": return a.Page == a.Questions.Count - 1 ? Lang.T("Kirim") : Lang.T("Lanjut");
                case "term": return Lang.T("Jawab di terminal");
            }
            return null;
        }

        // One line of text under the pointer; Enter keeps, Esc drops
        class AskLine : KitWindow
        {
            readonly KitText box = new KitText();
            readonly KitButton ok = new KitButton { Primary = true };
            readonly Action<string> done;
            readonly string cue;
            bool kept;

            public AskLine(string cue, string value, string button, Action<string> done)
            {
                this.done = done;
                this.cue = cue;
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                TopMost = true;
                Text = cue;
                box.BorderStyle = BorderStyle.None;
                box.Multiline = false;
                box.MaxLength = AgentAsk.AnswerMax;
                box.Text = value ?? "";
                box.AccessibleName = cue;
                ok.Text = button;
                ok.Click += delegate { Commit(); };
                box.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Commit(); }
                    else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; Close(); }
                };
                Controls.Add(box);
                Controls.Add(ok);
                Deactivate += delegate { if (!IsDisposed && !kept) Close(); };
            }

            protected override CreateParams CreateParams
            {
                get { var cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; }
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                Relayout();
            }

            public override void Relayout()
            {
                float s = Ui;
                BackColor = KitInk.Window;
                ClientSize = new Size((int)(460 * s), (int)(106 * s));
                box.Font = UiFont(15f);
                box.BackColor = KitInk.Group;
                box.ForeColor = KitInk.Text;
                box.SetBounds((int)(30 * s), (int)(22 * s), ClientSize.Width - (int)(60 * s), (int)(24 * s));
                Native.SetCue(box.Handle, cue);
                ok.Font = UiFont(12.5f);
                ok.Size = new Size(TextRenderer.MeasureText(ok.Text, ok.Font).Width + (int)(32 * s), (int)(30 * s));
                ok.Location = new Point(ClientSize.Width - ok.Width - (int)(16 * s), ClientSize.Height - (int)(44 * s));
                Invalidate();
            }

            protected override void OnShown(EventArgs e)
            {
                base.OnShown(e);
                box.Focus();
                box.SelectAll();
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(KitInk.Window);
                KitInk.Smooth(g);
                float s = Ui;
                var well = new RectangleF(16 * s, 12 * s, ClientSize.Width - 32 * s, 44 * s);
                using (var path = Ink.Round(well, 12 * s))
                {
                    using (var b = new SolidBrush(KitInk.Group)) g.FillPath(b, path);
                    using (var pen = new Pen(KitInk.Sub, 1.2f)) g.DrawPath(pen, path);
                }
                using (var f = UiFont(12.5f))
                    KitInk.Draw(g, Lang.T("Enter memakai · Esc batal"), f, KitInk.Sub, new RectangleF(20 * s, ClientSize.Height - 44 * s, 240 * s, 30 * s), ContentAlignment.MiddleLeft);
            }

            void Commit()
            {
                kept = true;
                string text = box.Text;
                Close();
                done(text);
            }
        }
    }
}
