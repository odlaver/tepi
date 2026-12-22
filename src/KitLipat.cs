using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    // Row that folds content below itself
    sealed class KitLipat : NavRow
    {
        // Rows kept while closed
        public readonly List<Control> Body = new List<Control>();
        // Body built on open, dropped after
        public Func<Control> Make;
        public bool Expanded;
        // One open per page, Escape held
        public bool Guide;
        public string Id;
        // Dim words before the arrow
        string aside = "";

        public KitLipat()
        {
            Open += delegate { var h = Flip; if (h != null) h(this, !Expanded); };
            AccessibleRole = AccessibleRole.OutlineButton;
        }

        public event Action<KitLipat, bool> Flip;

        protected override string Arrow { get { return Expanded ? "\uE70E" : "\uE70D"; } }
        protected override bool Leans { get { return false; } }

        public void SetAside(string text, float s)
        {
            aside = text;
            int w = 0;
            if (text.Length > 0)
                using (var f = new Font(Ink.MenuFamily, 12f * s, GraphicsUnit.Pixel))
                    w = TextRenderer.MeasureText(text, f, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width;
            Trail = 34 + (w > 0 ? w / s + 8 : 0);
            Invalidate();
        }

        public void Set(bool open)
        {
            Expanded = open;
            Invalidate();
            AccessibilityNotifyClients(AccessibleEvents.StateChange, -1);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keys)
        {
            bool open = keys == Keys.Right && !Expanded, close = (keys == Keys.Left || keys == Keys.Escape) && Expanded;
            if (open || close)
            {
                KitInk.ByMouse = false;
                Fire();
                return true;
            }
            // Closed guide row keeps the window
            if (Guide && (keys == Keys.Escape || keys == Keys.Left || keys == Keys.Right)) return true;
            return base.ProcessCmdKey(ref msg, keys);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (aside.Length == 0) return;
            var w = FindForm() as KitWindow;
            float s = w != null ? w.Ui : 1;
            using (var f = new Font(Ink.MenuFamily, 12f * s, GraphicsUnit.Pixel))
                KitInk.Draw(e.Graphics, aside, f, KitInk.Sub, new RectangleF((56 * s), 0, Width - 96 * s, Height), ContentAlignment.MiddleRight);
        }

        protected override AccessibleObject CreateAccessibilityInstance() { return new Access(this); }

        class Access : ControlAccessibleObject
        {
            readonly KitLipat owner;
            public Access(KitLipat owner) : base(owner) { this.owner = owner; }
            public override AccessibleRole Role { get { return AccessibleRole.OutlineButton; } }
            public override AccessibleStates State
            {
                get { return base.State | (owner.Expanded ? AccessibleStates.Expanded : AccessibleStates.Collapsed); }
            }
            public override void DoDefaultAction() { owner.Fire(); }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) foreach (var c in Body) c.Dispose();
            base.Dispose(disposing);
        }
    }

    partial class Island
    {
        partial class PrefsWindow
        {
            // Folds left open on this page
            readonly HashSet<string> openFolds = new HashSet<string>();
            string foldPage;

            // Advanced group of a settings page
            KitLipat NewLanjutan(string page)
            {
                var fold = new KitLipat { Id = page, Title = Lang.T("Lanjutan"), Glyph = '\uE712', Height = (int)(62 * Ui) };
                fold.AccessibleName = fold.Title;
                fold.Expanded = openFolds.Contains(page);
                fold.Flip += delegate(KitLipat row, bool open) { SetFold(row, open, true); };
                return fold;
            }

            // Names its rows, sizes the hidden ones
            void CloseLanjutan(KitLipat fold, List<KitRow> group)
            {
                var names = new List<string>();
                foreach (var c in fold.Body)
                {
                    var r = (KitRow)c;
                    names.Add(r.Title);
                    r.Width = rowW;
                    r.Left = 0;
                    Fit(r);
                    PlaceField(r);
                }
                fold.Detail = fold.AccessibleDescription = string.Join(", ", names.ToArray());
                if (fold.Expanded) foreach (var c in fold.Body) group.Add((KitRow)c);
            }

            // Opens or closes in place, no rebuild
            void SetFold(KitLipat row, bool open, bool animate)
            {
                var group = row.Parent as KitGroup;
                if (group == null || row.Expanded == open) return;
                KitVeil cover = null;
                if (animate)
                {
                    if (veil != null) veil.Finish();
                    cover = veil = KitVeil.Begin(content, null);
                }
                int was = group.Top + row.Top;
                content.SuspendLayout();
                if (open && row.Guide) CloseGuideRows(row);
                var order = Ordered(group);
                int at = order.IndexOf(row) + 1;
                row.Set(open);
                if (open)
                {
                    if (row.Make != null) row.Body.Add(row.Make());
                    order.InsertRange(at, row.Body);
                    foreach (var c in row.Body) group.Controls.Add(c);
                    if (!row.Guide) openFolds.Add(row.Id);
                }
                else
                {
                    bool held = false;
                    foreach (var c in row.Body) held |= c.ContainsFocus;
                    if (held) row.Focus();
                    Drop(row, group, order);
                    if (!row.Guide) openFolds.Remove(row.Id);
                }
                Restack(group, order);
                content.ResumeLayout();
                // The clicked row stays where it was
                int moved = group.Top + row.Top - was;
                if (moved != 0) content.AutoScrollPosition = new Point(0, Math.Max(0, moved - content.AutoScrollPosition.Y));
                if (row.Guide) GuideFolded(row);
                if (cover != null) cover.Play(0.18f, 0);
            }

            void Drop(KitLipat row, KitGroup group, List<Control> order)
            {
                foreach (var c in row.Body) { group.Controls.Remove(c); order.Remove(c); }
                if (row.Make == null) return;
                foreach (var c in row.Body) c.Dispose();
                row.Body.Clear();
            }

            static List<Control> Ordered(Control group)
            {
                var list = new List<Control>();
                foreach (Control c in group.Controls) list.Add(c);
                list.Sort((a, b) => a.Top.CompareTo(b.Top));
                return list;
            }

            // Rows, group height, and what follows
            void Restack(KitGroup group, List<Control> order)
            {
                int top = 0;
                for (int i = 0; i < order.Count; i++)
                {
                    order[i].Top = top;
                    order[i].TabIndex = i;
                    top += order[i].Height;
                }
                int delta = top - group.Height;
                group.Height = top;
                group.Invalidate(true);
                if (delta == 0) return;
                foreach (Control c in content.Controls) if (c != group && c.Top > group.Top) c.Top += delta;
                y += delta;
            }

            // Opens the fold holding a row
            bool Unfold(string title)
            {
                foreach (Control g in content.Controls)
                    foreach (Control c in g.Controls)
                    {
                        var fold = c as KitLipat;
                        if (fold == null || fold.Expanded || fold.Make != null) continue;
                        if (!fold.Body.Exists(b => ((KitRow)b).Title == title)) continue;
                        SetFold(fold, true, false);
                        return true;
                    }
                return false;
            }
        }
    }
}
