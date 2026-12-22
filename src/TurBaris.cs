using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tepi
{
    // Steps on Settings, Dock cards, top bar
    partial class Island
    {
        // Settings opened or borrowed by tours
        PrefsWindow turRowWin;
        bool turRowOwn, turRowHid;

        // Switch lit for a missing row
        string RowSwitch { get { return RowWinShown ? turRowWin.StageSwitch : ""; } }

        bool RowWinShown { get { return turRowWin != null && !turRowWin.IsDisposed && turRowWin.Visible; } }

        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);

        // Settings on stage: looked at, not clicked
        sealed class RowHush : IMessageFilter
        {
            public Island Isle;

            public bool PreFilterMessage(ref Message m)
            {
                bool press = m.Msg >= 0x0201 && m.Msg <= 0x0209, key = m.Msg >= 0x0100 && m.Msg <= 0x0109;
                if (!press && !key) return false;
                var c = Control.FromChildHandle(m.HWnd);
                if (c == null || Isle.turRowWin == null || c.FindForm() != Isle.turRowWin) return false;
                if (m.Msg == 0x0100 && (Keys)(int)m.WParam == Keys.Escape) Isle.BeginInvoke(new Action(Isle.CloseTour));
                return true;
            }
        }

        RowHush rowHush;

        void HushRow(bool on)
        {
            if (on == (rowHush != null)) return;
            if (on) Application.AddMessageFilter(rowHush = new RowHush { Isle = this });
            else { Application.RemoveMessageFilter(rowHush); rowHush = null; }
        }

        // One window for a run of rows
        void ShowRow(TurStep step)
        {
            HushRow(true);
            int bar = step.Arg.IndexOf('|');
            string section = step.Arg.Substring(0, bar), title = step.Arg.Substring(bar + 1);
            if (turRowWin == null || turRowWin.IsDisposed)
            {
                turRowOwn = prefs == null || prefs.IsDisposed;
                if (turRowOwn) prefs = new PrefsWindow(this);
                turRowHid = !turRowOwn && (!prefs.Visible || prefs.StageAway);
                turRowWin = prefs;
                turRowWin.FormClosed += RowWinClosed;
            }
            turRowWin.StageShow(section, title, step.Ring == "search");
            if (!turRowWin.Visible) { turRowWin.Show(); turRowWin.StageDim(); }
            // Under the card, over other windows
            SetWindowPos(turRowWin.Handle, IntPtr.Zero, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
            if (tourCard != null) tourCard.CheckNote();
        }

        // Closed by hand: the tour ends there
        void RowWinClosed(object sender, EventArgs e)
        {
            if (sender != turRowWin) return;
            HushRow(false);
            turRowWin = null;
            if (turPlay != null && stage != null && stage.Kind == TurKind.Row) BeginInvoke(new Action(CloseTour));
        }

        // ending: Settings comes back by itself
        void CloseRowWin(bool ending)
        {
            var w = turRowWin;
            HushRow(false);
            if (w == null) return;
            turRowWin = null;
            if (w.IsDisposed) return;
            w.FormClosed -= RowWinClosed;
            w.StageDone();
            // Hidden first: closing fades otherwise
            if (turRowOwn) { w.Hide(); w.Close(); }
            else if (turRowHid && !(ending && w.StageAway)) w.Hide();
        }

        // "Atur" on a row: Settings stays
        void KeepRowWin()
        {
            var w = turRowWin;
            if (w == null || w.IsDisposed) return;
            HushRow(false);
            turRowWin = null;
            w.FormClosed -= RowWinClosed;
            // The lit switch when the row is hidden
            string title = w.StageSwitch.Length > 0 ? w.StageSwitch : w.StageTitle;
            w.StageDone();
            BeginInvoke(new Action(delegate { if (!w.IsDisposed) { w.Activate(); w.Spot(title); } }));
        }

        // Held Dock card: no clicks, no closing
        bool StageSheet { get { return stage != null && stage.Holding && stage.Kind == TurKind.Sheet; } }

        // Half of the top bar being shown
        int StageBar { get { return stage != null && stage.Holding ? stage.Bar : 0; } }

        partial class PrefsWindow
        {
            bool staged, stageSearch;
            string stageTitle = "";
            KitGroup stageGroup;

            public string StageTitle { get { return stageTitle; } }

            protected override bool ShowWithoutActivation { get { return staged; } }

            // Page and row, before or after showing
            public void StageShow(string id, string title, bool onSearch)
            {
                staged = true;
                Lang.LoadJelas();
                stageTitle = Lang.T(title);
                stageSearch = onSearch;
                if (section != Resolve(id) || !IsHandleCreated) Go(id);
                else StageLight();
                Invalidate(true);
            }

            public void StageDone()
            {
                staged = stageSearch = false;
                StageUnlit();
                if (jelas == null) { Awasi(null); if (redup != null) redup.Padam(); }
                Invalidate(true);
            }

            void StageUnlit()
            {
                if (stageGroup != null && !stageGroup.IsDisposed) { stageGroup.Lit = false; stageGroup.Mark = Rectangle.Empty; stageGroup.Invalidate(true); }
                stageGroup = null;
            }

            KitRow StageRow()
            {
                KitRow only = null, owner = null;
                int rows = 0;
                foreach (Control g in content.Controls)
                    foreach (Control c in g.Controls)
                    {
                        var r = c as KitRow;
                        if (r == null) continue;
                        if (r.Title == stageTitle) return r;
                        // Hidden rows are named under their switch
                        var hidden = r as KitTurunan;
                        if (hidden != null) { if (Array.IndexOf(hidden.Names, stageTitle) >= 0) owner = only; continue; }
                        only = r;
                        rows++;
                    }
                return owner ?? (rows == 1 ? only : null);
            }

            public string StageSwitch
            {
                get
                {
                    var r = stageTitle.Length > 0 ? StageRow() : null;
                    return r == null || r.Title == stageTitle ? "" : r.Title;
                }
            }

            // Ring on the row, scrolled into view
            void StageLight()
            {
                StageUnlit();
                if (jelas == null) Awasi(null);
                if (stageTitle.Length > 0) Unfold(stageTitle);
                var row = StageRow();
                int top = -content.AutoScrollPosition.Y;
                if (row == null) { StageDim(); return; }
                stageGroup = stageSearch ? null : row.Parent as KitGroup;
                if (stageGroup != null) { stageGroup.Lit = true; stageGroup.Mark = row.Bounds; stageGroup.Invalidate(true); }
                int at = row.Parent.Top + row.Top + top;
                content.AutoScrollPosition = new Point(0, Math.Max(0, at - content.ClientSize.Height / 3));
                if (jelas == null && stageGroup != null) Awasi(stageGroup);
                StageDim();
            }

            // Rest of the window dimmed around the row
            public void StageDim(bool follow = false)
            {
                if (jelas != null) return;
                var hole = Rectangle.Empty;
                if (stageSearch) hole = Rectangle.Ceiling(SearchWell());
                else if (stageGroup != null)
                {
                    hole = stageGroup.Mark;
                    hole.Offset(stageGroup.Location);
                    hole.Intersect(new Rectangle(Point.Empty, content.ClientSize));
                    hole.Offset(content.Location);
                }
                if (hole.Width < 1 || hole.Height < 1 || !KitRedup.Aktif || SystemInformation.HighContrast || !Visible) { if (redup != null) redup.Redakan(false); return; }
                KitRedup.Sorot(ref redup, this, hole, hole, (int)(12 * Ui), follow);
            }

            // Lit row on screen, or empty
            public Rectangle LitRect()
            {
                var row = StageRow();
                return row == null || !row.IsHandleCreated ? Rectangle.Empty : row.RectangleToScreen(row.ClientRectangle);
            }
        }

        partial class DockWindow
        {
            bool stageOpening, stageOwn;

            // The real card, at its own button
            public void StageOpen(string kind)
            {
                stageOwn = sheet == null || sheet.Kind != kind;
                if (!stageOwn) { sheet.StageRedraw(); return; }
                stageOpening = true;
                try
                {
                    if (kind == "spot") OpenSpot();
                    // The bar holds clock and status
                    else if (isle.topBar != null && (kind != "start" || !Replacing)) OpenSheetFrom(kind, isle.topBar.StageAnchor(kind));
                    else if (!Replacing) OpenSheetFrom(kind, ToScreen(centerPill));
                    else ToggleSheet(kind);
                }
                finally { stageOpening = false; }
            }

            public void StageClose()
            {
                if (sheet == null) return;
                if (stageOwn) SheetDone(sheet);
                else sheet.StageRedraw();
            }

            public Rectangle StageSheetRect { get { return sheet != null && !sheet.IsDisposed ? sheet.StageRect : Rectangle.Empty; } }
        }

        abstract partial class GlassSheet
        {
            Rectangle stageAt;

            partial void PilotClick(string id, ref bool taken);

            public Rectangle StageRect { get { return new Rectangle(spot.X, baseY, cw, ch); } }

            // Small screen: to the nearer edge
            int StageLeft(int left, int pw, Rectangle mon)
            {
                if (!isle.StageSheet || Kind == "spot") return left;
                if (Math.Max(left - mon.Left, mon.Right - left - pw) >= (CardColumn + 26) * scale) return left;
                int edge = (int)(12 * scale);
                return left + pw / 2 > mon.Left + mon.Width / 2 ? mon.Right - edge - pw : mon.Left + edge;
            }

            // From the stage, once its hold changed
            public void StageRedraw() { if (IsHandleCreated && !IsDisposed) BeginInvoke(new Action(Render)); }

            void StageRing(RectangleF r, float radius)
            {
                r.Inflate(-2, -2);
                if (isle.stage.Ring == "sheet" && r.Width > 8 && r.Height > 8) p.StrokeRound(r, Math.Max(0, radius - 2), p.T.Accent, 2f);
                // Grown or moved: the card follows
                if (stageAt == StageRect) return;
                stageAt = StageRect;
                BeginInvoke(new Action(isle.PlaceTour));
            }

            // Keys while held: typing and picking only
            protected bool StageKey(Keys key)
            {
                if (!isle.StageSheet) return false;
                if (key == Keys.Escape) { BeginInvoke(new Action(isle.CloseTour)); return true; }
                if (Kind != "start" && Kind != "spot") return true;
                switch (key & Keys.KeyCode)
                {
                    case Keys.Enter:
                    case Keys.Apps:
                    case Keys.F10:
                    case Keys.Delete: return true;
                }
                return false;
            }
        }

        sealed partial class StartCard
        {
            // Fewer columns where the card needs room
            void StageFit(Rectangle mon)
            {
                byTour = isle.StageSheet;
                if (!byTour || capsule) return;
                float room = mon.Width / scale - CardColumn - 38;
                Cols = room >= 640 ? 6 : room >= 540 ? 5 : 4;
                W = Pad * 2 + Cols * CellW;
            }
        }

        partial class TopBar
        {
            // Ring drawn, tucked bar brought down
            public void StageLook()
            {
                if (closing || IsDisposed) return;
                if (AutoHide && isle.StageBar != 0) SlideTo(1);
                Render();
            }

            RectangleF StageHalf(int side)
            {
                var all = RectangleF.Empty;
                float mid = cw / scale / 2;
                bool arrow = isle.stage != null && isle.stage.Ring == "chev", whole = isle.stage != null && isle.stage.Ring == "all";
                foreach (var kv in hits)
                {
                    if (arrow && kv.Value == "chev") return kv.Key;
                    if (whole || (kv.Key.X + kv.Key.Width / 2 < mid) == (side < 0)) all = all.IsEmpty ? kv.Key : RectangleF.Union(all, kv.Key);
                }
                return all;
            }

            public bool StageArrow { get { return hits.Exists(kv => kv.Value == "chev"); } }

            // Shown place, without the test offset
            Rectangle StageScreen(RectangleF r)
            {
                return new Rectangle(mon.Left + (int)(r.X * scale), Top0 + (int)(r.Y * scale), (int)(r.Width * scale), (int)(r.Height * scale));
            }

            public Rectangle StageRect(int side) { return StageScreen(StageHalf(side)); }

            // Button a card opens under
            public Rectangle StageAnchor(string kind)
            {
                string id = kind == "cal" ? "clock" : kind == "quick" ? "control" : "search";
                foreach (var kv in hits) if (kv.Value == id) return StageScreen(kv.Key);
                return StageRect(1);
            }

            void DrawStageRing()
            {
                int side = isle.StageBar;
                if (side == 0) return;
                var r = StageHalf(side);
                if (r.Width < 8) return;
                r.Inflate(-1, 1);
                p.StrokeRound(r, 9, p.T.Accent, 2f);
            }
        }
    }
}
