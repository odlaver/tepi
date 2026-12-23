using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Tepi
{
    // Icon groups: pins stacked into one Dock tile
    partial class Island
    {
        sealed class DockGroup
        {
            public string Name = "";
            public readonly List<string> Items = new List<string>();
        }

        // "name>path;path|name>path;path"
        List<DockGroup> DockGroups()
        {
            var list = new List<DockGroup>();
            foreach (var part in settings.Get("dockbar.groups", "").Split('|'))
            {
                int gt = part.IndexOf('>');
                if (gt <= 0) continue;
                var g = new DockGroup { Name = part.Substring(0, gt).Trim() };
                foreach (var item in part.Substring(gt + 1).Split(';'))
                    if (item.Trim().Length > 0 && !g.Items.Exists(x => string.Equals(x, item.Trim(), StringComparison.OrdinalIgnoreCase))) g.Items.Add(item.Trim());
                if (g.Items.Count > 0) list.Add(g);
            }
            return list;
        }

        void SetDockGroups(List<DockGroup> groups)
        {
            var parts = new List<string>();
            foreach (var g in groups)
                if (g.Items.Count > 0) parts.Add(GroupNameClean(g.Name) + ">" + string.Join(";", g.Items.ToArray()));
            settings.Set("dockbar.groups", string.Join("|", parts.ToArray()));
            settings.Save();
            if (dockWin != null) dockWin.Refresh(false);
        }

        static string GroupNameClean(string name)
        {
            name = (name ?? "").Replace("|", " ").Replace(">", " ").Replace(";", " ").Trim();
            return name.Length > 0 ? name : Lang.T("Grup");
        }

        // Pins and groups change together: no path in both
        void MoveToGroup(string path, int group, string newName)
        {
            var pins = DockPins();
            pins.RemoveAll(x => string.Equals(x, path, StringComparison.OrdinalIgnoreCase));
            var groups = DockGroups();
            foreach (var g in groups) g.Items.RemoveAll(x => string.Equals(x, path, StringComparison.OrdinalIgnoreCase));
            if (group >= 0 && group < groups.Count) groups[group].Items.Add(path);
            else { var g = new DockGroup { Name = newName ?? NextGroupName(groups) }; g.Items.Add(path); groups.Add(g); }
            settings.Set("dockbar.pins", string.Join("|", pins.ToArray()));
            SetDockGroups(groups);
        }

        string NextGroupName(List<DockGroup> groups)
        {
            for (int n = 1; ; n++)
            {
                string name = n == 1 ? Lang.T("Grup") : Lang.T("Grup") + " " + n;
                if (!groups.Exists(g => g.Name == name)) return name;
            }
        }

        // Two pins stacked: a new group where the target sat
        void StackPins(string onto, string dragged)
        {
            var pins = DockPins();
            pins.RemoveAll(x => string.Equals(x, onto, StringComparison.OrdinalIgnoreCase) || string.Equals(x, dragged, StringComparison.OrdinalIgnoreCase));
            var groups = DockGroups();
            foreach (var g in groups) g.Items.RemoveAll(x => string.Equals(x, onto, StringComparison.OrdinalIgnoreCase) || string.Equals(x, dragged, StringComparison.OrdinalIgnoreCase));
            var ng = new DockGroup { Name = NextGroupName(groups) };
            ng.Items.Add(onto);
            ng.Items.Add(dragged);
            groups.Add(ng);
            settings.Set("dockbar.pins", string.Join("|", pins.ToArray()));
            SetDockGroups(groups);
        }

        void OutOfGroup(int group, string path)
        {
            var groups = DockGroups();
            if (group < 0 || group >= groups.Count) return;
            var g = groups[group];
            var back = path == null ? new List<string>(g.Items) : new List<string> { path };
            g.Items.RemoveAll(x => back.Exists(b => string.Equals(b, x, StringComparison.OrdinalIgnoreCase)));
            var pins = DockPins();
            foreach (var b in back) if (!pins.Exists(x => string.Equals(x, b, StringComparison.OrdinalIgnoreCase))) pins.Add(b);
            settings.Set("dockbar.pins", string.Join("|", pins.ToArray()));
            SetDockGroups(groups);
        }

        void RenameGroup(int group, string name)
        {
            var groups = DockGroups();
            if (group < 0 || group >= groups.Count || name == null) return;
            groups[group].Name = GroupNameClean(name);
            SetDockGroups(groups);
        }

        static string ItemName(string path)
        {
            string n = ShellApp.DisplayName(path);
            return string.IsNullOrEmpty(n) ? Path.GetFileNameWithoutExtension(path) : n;
        }

        // One line of text, Enter keeps it
        static string AskName(string title, string current)
        {
            using (var f = new Form { Text = title, FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false, StartPosition = FormStartPosition.CenterScreen, ShowInTaskbar = false, TopMost = true, AutoScaleMode = AutoScaleMode.Dpi, ClientSize = new Size(320, 92) })
            using (var box = new TextBox { Text = current, Location = new Point(14, 14), Width = 292 })
            using (var ok = new Button { Text = Lang.T("Simpan"), DialogResult = DialogResult.OK, Location = new Point(150, 52), Width = 76 })
            using (var no = new Button { Text = Lang.T("Batal"), DialogResult = DialogResult.Cancel, Location = new Point(230, 52), Width = 76 })
            {
                f.Controls.AddRange(new Control[] { box, ok, no });
                f.AcceptButton = ok;
                f.CancelButton = no;
                FocusHome.Guard(f);
                box.SelectAll();
                return f.ShowDialog() == DialogResult.OK && box.Text.Trim().Length > 0 ? box.Text.Trim() : null;
            }
        }

        partial class DockWindow
        {
            readonly Dictionary<string, Bitmap> groupIcons = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
            // While dragging: the slot an app would stack onto
            string stackOn;
            // Stack cue: eases in over the target, out when the pointer leaves
            Spring stackK;
            string stackShown;

            void AimStack(string id)
            {
                if (stackK == null) { stackK = new Spring(0, 1, 1, 0.002f); Tune(stackK, 260, 0.9f); }
                if (id != null) stackShown = id;
                stackK.Target = id != null ? 1 : 0;
                Animate();
            }

            float StackK(string id)
            {
                return stackK == null || id != stackShown ? 0 : Ease.Clamp01(stackK.Value);
            }

            bool StepStack(float dt)
            {
                if (stackK == null) return false;
                stackK.Step(dt);
                if (stackK.Target == 0 && stackK.Value < 0.01f) stackShown = null;
                return !stackK.Settled;
            }

            void ResetStack()
            {
                if (stackK != null) stackK.Snap(0);
                stackShown = null;
            }

            // Member spot inside a group tile, as DrawGroupTile lays them out
            static RectangleF GroupCell(RectangleF r, int i, int of)
            {
                float pad = r.Width * 0.2f, cell = (r.Width - pad * 2) / 2, gap = cell * 0.12f;
                // One or two members sit centred
                float dx = of == 1 ? cell / 2 : 0, dy = of <= 2 ? cell / 2 : 0;
                return new RectangleF(r.X + pad + dx + (i % 2) * cell + gap / 2, r.Y + pad + dy + (i / 2) * cell + gap / 2, cell - gap, cell - gap);
            }

            static RectangleF Toward(RectangleF a, RectangleF b, float k)
            {
                return new RectangleF(a.X + (b.X - a.X) * k, a.Y + (b.Y - a.Y) * k, a.Width + (b.Width - a.Width) * k, a.Height + (b.Height - a.Height) * k);
            }

            // Accent rim and the empty spot the dropped app will take
            void StackCue(RectangleF tile, int next, float k)
            {
                var plate = Inset(tile, tile.Width * 0.07f);
                p.StrokeRound(plate, Math.Min(plate.Width, plate.Height) * 0.3f, Ink.A(p.T.Accent, k), 1.6f);
                if (next > 3) return;
                var cell = GroupCell(tile, next, next + 1);
                float grow = 0.6f + 0.4f * k;
                var spot = new RectangleF(cell.X + cell.Width * (1 - grow) / 2, cell.Y + cell.Height * (1 - grow) / 2, cell.Width * grow, cell.Height * grow);
                p.FillRound(spot, spot.Width * 0.25f, Ink.A(p.T.Text, 0.16f * k));
                p.StrokeRound(spot, spot.Width * 0.25f, Ink.A(p.T.Text, 0.28f * k), 1f);
            }

            Bitmap GroupIcon(string path)
            {
                Bitmap b;
                if (groupIcons.TryGetValue(path, out b)) return b;
                b = LoadCustomIcon(CustomIconPath(path)) ?? ShellApp.Icon(path, 48);
                if (groupIcons.Count >= 64) groupIcons.Clear();
                groupIcons[path] = b;
                return b;
            }

            static int GroupIndex(string slotId)
            {
                int i;
                return slotId.StartsWith("grp:", StringComparison.Ordinal) && int.TryParse(slotId.Substring(4), out i) ? i : -1;
            }

            // Up to four members, two by two
            void DrawGroupTile(RectangleF r, int index, float k)
            {
                var groups = isle.DockGroups();
                if (index < 0 || index >= groups.Count) return;
                var items = groups[index].Items;
                int n = items.Count;
                var keep = g.InterpolationMode;
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                for (int i = 0; i < Math.Min(4, items.Count); i++)
                {
                    var ic = GroupIcon(items[i]);
                    // Makes room while another app hovers
                    var cr = Toward(GroupCell(r, i, n), GroupCell(r, i, n + 1), k);
                    if (ic != null) g.DrawImage(ic, cr);
                    else p.FillRound(cr, cr.Width * 0.25f, p.T.Quaternary);
                }
                g.InterpolationMode = keep;
            }

            void GroupMenu(int index)
            {
                var groups = isle.DockGroups();
                if (index < 0 || index >= groups.Count) return;
                var m = new ContextMenuStrip();
                m.Items.Add(new ToolStripMenuItem(groups[index].Name) { Enabled = false });
                foreach (var path in groups[index].Items)
                {
                    string target = path;
                    var ic = GroupIcon(path);
                    m.Items.Add(new ToolStripMenuItem(ItemName(path), ic != null ? new Bitmap(ic, 20, 20) : null, delegate { ShellApp.Launch(target, false); }));
                }
                ShowMenu(m);
            }

            void GroupEditMenu(int index)
            {
                var groups = isle.DockGroups();
                if (index < 0 || index >= groups.Count) return;
                var gr = groups[index];
                var m = new ContextMenuStrip();
                m.Items.Add(Lang.T("Ganti nama…"), null, delegate { isle.RenameGroup(index, AskName(Lang.T("Nama grup"), gr.Name)); });
                var outItem = new ToolStripMenuItem(Lang.T("Keluarkan dari grup"));
                foreach (var path in gr.Items)
                {
                    string target = path;
                    outItem.DropDownItems.Add(ItemName(path), null, delegate { isle.OutOfGroup(index, target); });
                }
                m.Items.Add(outItem);
                m.Items.Add(new ToolStripSeparator());
                m.Items.Add(Lang.T("Bongkar grup"), null, delegate { isle.OutOfGroup(index, null); });
                ShowMenu(m);
            }

            // App menu: into a group, or a new one
            ToolStripMenuItem GroupInto(DockApp a)
            {
                string target = a.Target.Length > 0 ? a.Target : a.Exe;
                var root = new ToolStripMenuItem(Lang.T("Kelompokkan"));
                var groups = isle.DockGroups();
                for (int i = 0; i < groups.Count; i++)
                {
                    int at = i;
                    root.DropDownItems.Add(Lang.F("Masukkan ke {0}", groups[i].Name), null, delegate { isle.MoveToGroup(target, at, null); });
                }
                if (groups.Count > 0) root.DropDownItems.Add(new ToolStripSeparator());
                root.DropDownItems.Add(Lang.T("Grup baru…"), null, delegate
                {
                    string name = AskName(Lang.T("Nama grup"), isle.NextGroupName(isle.DockGroups()));
                    if (name != null) isle.MoveToGroup(target, -1, name);
                });
                root.Enabled = target.Length > 0;
                return root;
            }

            // Pointer near an icon's middle, or over a group: stack, not reorder
            string StackTarget(PointF pt)
            {
                if (dragApp == null || !dragApp.Pinned) return null;
                foreach (var s in slots)
                {
                    if (s.Icon.IsEmpty || pt.Y < s.Icon.Top - s.Icon.Height * 0.6f || pt.Y > s.Icon.Bottom + 8) continue;
                    if (GroupIndex(s.Id) >= 0 && s.Icon.Contains(pt.X, Math.Max(s.Icon.Top, Math.Min(s.Icon.Bottom - 1, pt.Y)))) return s.Id;
                    if (s.App != null && s.App != dragApp && s.App.Pinned && !s.App.Leaving && Math.Abs(pt.X - (s.Icon.X + s.Icon.Width / 2)) < s.Icon.Width * 0.34f) return s.Id;
                }
                return null;
            }

            // Released over a stack target: true when it took the app
            bool DropStack(DockApp a)
            {
                string on = stackOn;
                stackOn = null;
                if (on == null) return false;
                string dragged = a.Target.Length > 0 ? a.Target : a.Exe;
                int gi = GroupIndex(on);
                if (gi >= 0) { isle.MoveToGroup(dragged, gi, null); return true; }
                var s = slots.Find(x => x.Id == on);
                if (s == null || s.App == null || s.App.Target.Length == 0) return false;
                isle.StackPins(s.App.Target, dragged);
                return true;
            }
        }
    }
}
