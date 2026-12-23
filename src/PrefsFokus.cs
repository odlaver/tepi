using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Tepi
{
    // Focus kept across page rebuilds
    partial class Island
    {
        partial class PrefsWindow
        {
            // Row by title, twin and stop inside
            sealed class Pegangan
            {
                public string Title;
                public int Row, Twin, Stop, Caret = -1;
                public bool GuideBox, NewPage;
            }

            Control Deepest()
            {
                Control c = ActiveControl;
                while (c is ContainerControl && ((ContainerControl)c).ActiveControl != null) c = ((ContainerControl)c).ActiveControl;
                return c;
            }

            static void RowsIn(Control from, List<KitRow> into)
            {
                foreach (Control c in from.Controls)
                {
                    if (c is KitRow) into.Add((KitRow)c);
                    RowsIn(c, into);
                }
            }

            static void StopsIn(Control from, List<Control> into)
            {
                if (from.TabStop && from.CanSelect) into.Add(from);
                foreach (Control c in from.Controls) if (!(c is KitRow)) StopsIn(c, into);
            }

            // Null when focus sits outside the page
            Pegangan HoldFocus()
            {
                var now = Deepest();
                if (now == null || now == content || !content.Contains(now)) return null;
                var at = new Pegangan { NewPage = section != foldPage };
                Control up = now;
                while (up != null && !(up is KitRow) && up != content) up = up.Parent;
                var row = up as KitRow;
                if (row != null && !at.NewPage)
                {
                    var rows = new List<KitRow>();
                    RowsIn(content, rows);
                    at.Title = row.Title;
                    at.Row = rows.IndexOf(row);
                    at.Twin = rows.FindAll(r => r.Title == row.Title).IndexOf(row);
                    var stops = new List<Control>();
                    StopsIn(row, stops);
                    at.Stop = Math.Max(0, stops.IndexOf(now));
                }
                at.GuideBox = guideField != null && now == guideField.Box;
                var box = now as TextBoxBase;
                if (box != null) at.Caret = box.SelectionStart;
                // Otherwise it drops into the search box
                ActiveControl = null;
                return at;
            }

            void ReturnFocus(Pegangan at)
            {
                if (at == null || ActiveControl != null) return;
                var scroll = content.AutoScrollPosition;
                var c = at.GuideBox && guideField != null && !guideField.IsDisposed ? guideField.Box : StopFor(at);
                if (c == null) tabFocus.TryGetValue("head", out c);
                if (c == null || !c.CanFocus) c = side;
                // A window behind another only remembers it
                ActiveControl = c;
                var box = c as TextBoxBase;
                if (box != null && at.Caret >= 0) box.Select(Math.Min(at.Caret, box.TextLength), 0);
                content.AutoScrollPosition = new System.Drawing.Point(-scroll.X, -scroll.Y);
            }

            // Same row; for keys, else the nearest
            Control StopFor(Pegangan at)
            {
                if (at.Title == null) return null;
                var rows = new List<KitRow>();
                RowsIn(content, rows);
                var twins = rows.FindAll(r => r.Title == at.Title);
                var row = twins.Count > 0 ? twins[Math.Min(at.Twin, twins.Count - 1)] : null;
                var stops = new List<Control>();
                if (row != null) StopsIn(row, stops);
                if (stops.Count > 0) return stops[Math.Min(at.Stop, stops.Count - 1)];
                if (KitInk.ByMouse) return null;
                for (int i = Math.Max(0, Math.Min(at.Row, rows.Count - 1)); i >= 0 && i < rows.Count && stops.Count == 0; i--) StopsIn(rows[i], stops);
                return stops.Count > 0 ? stops[0] : null;
            }
        }
    }
}
