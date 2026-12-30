using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    // Tray icon order, pins and hiding
    partial class Island
    {
        const int TrayPlanMax = 64;
        string trayPlanRaw;
        List<KeyValuePair<string, char>> trayPlan = new List<KeyValuePair<string, char>>();
        Dictionary<string, int> trayPlanAt = new Dictionary<string, int>();

        // "id>p|id>h|id>x|id>-": pinned, hidden from bar, hidden from Dock, order only
        List<KeyValuePair<string, char>> TrayPlan()
        {
            string raw = settings.Get("dockbar.trayicons", "");
            if (raw == trayPlanRaw) return trayPlan;
            var list = new List<KeyValuePair<string, char>>();
            var at = new Dictionary<string, int>();
            foreach (var part in raw.Split('|'))
            {
                int gt = part.LastIndexOf('>');
                if (gt <= 0 || gt != part.Length - 2) continue;
                string id = part.Substring(0, gt);
                char f = part[gt + 1];
                if ((f != 'p' && f != 'h' && f != 'x' && f != '-') || at.ContainsKey(id)) continue;
                at[id] = list.Count;
                list.Add(new KeyValuePair<string, char>(id, f));
                if (list.Count >= TrayPlanMax) break;
            }
            trayPlanRaw = raw;
            trayPlan = list;
            trayPlanAt = at;
            return list;
        }

        void SetTrayPlan(List<KeyValuePair<string, char>> plan)
        {
            // Over the cap: order-only entries go
            while (plan.Count > TrayPlanMax)
            {
                int i = plan.FindLastIndex(x => x.Value == '-');
                plan.RemoveAt(i >= 0 ? i : plan.Count - 1);
            }
            var parts = new List<string>();
            foreach (var e in plan) parts.Add(e.Key + ">" + e.Value);
            if (plan.Count > 0) settings.Set("dockbar.trayicons", string.Join("|", parts.ToArray()));
            else { settings.Remove("dockbar.trayicons"); settings.Remove("dockbar.trayhide"); }
            settings.Save();
            if (dockWin != null) dockWin.TrayPlanChanged();
        }

        bool TrayArranged { get { return TrayPlan().Count > 0 || settings.Get("dockbar.trayhide", "").Length > 0; } }

        void ResetTrayPlan() { SetTrayPlan(new List<KeyValuePair<string, char>>()); }

        // GUID, else exe path and uID
        static string TrayId(TrayIcon ic)
        {
            if (ic.Lost) return "";
            if (ic.Guid != Guid.Empty) return "{" + ic.Guid.ToString() + "}";
            if (string.IsNullOrEmpty(ic.Exe)) return "";
            return ic.Exe.ToLowerInvariant() + ":" + ic.Uid;
        }

        partial class DockWindow
        {
            // Ids cached per tray snapshot
            List<TrayIcon> idsFor;
            readonly Dictionary<TrayIcon, string> trayIds = new Dictionary<TrayIcon, string>();

            string IdOf(TrayIcon ic)
            {
                if (!ReferenceEquals(idsFor, trayIcons)) { trayIds.Clear(); idsFor = trayIcons; }
                string id;
                if (!trayIds.TryGetValue(ic, out id)) trayIds[ic] = id = TrayId(ic);
                return id;
            }

            char FlagOf(TrayIcon ic)
            {
                var plan = isle.TrayPlan();
                if (plan.Count == 0) return '-';
                int at;
                return isle.trayPlanAt.TryGetValue(IdOf(ic), out at) ? plan[at].Value : '-';
            }

            bool InBar(TrayIcon ic)
            {
                if (ic.Lost) return false;
                char f = FlagOf(ic);
                return f == 'p' || (f != 'h' && f != 'x' && TrayPromo.Promoted(ic));
            }

            // Saved order first, then the rest
            List<TrayIcon> TrayOrdered()
            {
                var src = new List<TrayIcon>();
                bool lost = WantLost();
                foreach (var ic in trayIcons) if (Listed(ic) && (!ic.Lost || (lost && !LostHidden(ic)))) src.Add(ic);
                var plan = isle.TrayPlan();
                if (plan.Count == 0 || src.Count < 2) return src;
                var key = new Dictionary<TrayIcon, int>();
                for (int i = 0; i < src.Count; i++)
                {
                    int at;
                    key[src[i]] = isle.trayPlanAt.TryGetValue(IdOf(src[i]), out at) ? at : plan.Count + i;
                }
                src.Sort((a, b) => key[a].CompareTo(key[b]));
                return src;
            }

            public List<TrayIcon> TrayAll() { return TrayOrdered().FindAll(x => !x.Lost); }
            public char TrayFlag(TrayIcon ic) { return FlagOf(ic); }
            public bool TrayInBar(TrayIcon ic) { return InBar(ic); }
            public bool TrayArranged { get { return isle.TrayArranged; } }

            // Saved plan plus every shown icon
            List<KeyValuePair<string, char>> FullPlan()
            {
                var plan = new List<KeyValuePair<string, char>>(isle.TrayPlan());
                string prev = null;
                foreach (var ic in TrayOrdered())
                {
                    string id = IdOf(ic);
                    if (id.Length == 0) continue;
                    if (plan.FindIndex(x => x.Key == id) < 0)
                    {
                        int after = prev == null ? -1 : plan.FindIndex(x => x.Key == prev);
                        plan.Insert(after + 1, new KeyValuePair<string, char>(id, '-'));
                    }
                    prev = id;
                }
                return plan;
            }

            public void SetTrayFlag(TrayIcon ic, char flag)
            {
                string id = IdOf(ic);
                if (id.Length == 0) return;
                var plan = FullPlan();
                int i = plan.FindIndex(x => x.Key == id);
                if (i >= 0) plan[i] = new KeyValuePair<string, char>(id, flag);
                isle.SetTrayPlan(plan);
            }

            // New spot among all listed icons
            public void MoveTray(TrayIcon ic, int to)
            {
                var order = TrayOrdered();
                if (!order.Remove(ic)) return;
                order.Insert(Math.Max(0, Math.Min(order.Count, to)), ic);
                var plan = FullPlan();
                var flags = new Dictionary<string, char>();
                foreach (var e in plan) flags[e.Key] = e.Value;
                var ids = new List<string>();
                foreach (var x in order) { string id = IdOf(x); if (id.Length > 0 && flags.ContainsKey(id) && !ids.Contains(id)) ids.Add(id); }
                // Absent apps keep their places
                int k = 0;
                for (int i = 0; i < plan.Count && k < ids.Count; i++)
                    if (ids.Contains(plan[i].Key)) { plan[i] = new KeyValuePair<string, char>(ids[k], flags[ids[k]]); k++; }
                isle.SetTrayPlan(plan);
            }

            public void ResetTray() { isle.ResetTrayPlan(); }

            public void TrayPlanChanged()
            {
                if (closing || !IsHandleCreated) return;
                traySig = TraySig();
                if (card != null && card.Kind == DockCard.TrayKind) card.Refill();
                drawnSig = "";
                Render();
            }

            // Dock menu: grid in arrange mode
            void ArrangeTrayCard()
            {
                CloseCard();
                TrayPromo.Invalidate();
                var top = isle.topBar;
                card = new DockCard(isle, this, DockCard.TrayKind);
                card.StartArranging();
                if (top != null) card.ShowTray(TrayAll(), top.TrayAnchor(), mon, mon.Bottom, scale);
                else card.ShowTray(TrayAll(), HitScreenRect("chev"), mon, BarTopScreen(), scale);
                Render();
            }
        }

        partial class TopBar
        {
            // Arrow, a tray icon, or bar end
            public Rectangle TrayAnchor()
            {
                Rectangle r;
                if (spots.TryGetValue("chev", out r)) return r;
                foreach (var kv in spots) if (kv.Key.StartsWith("tray:", StringComparison.Ordinal)) return kv.Value;
                return new Rectangle(Right - 40, Top, 40, Height);
            }
        }

        partial class DockCard
        {
            bool arranging;
            int moveFrom = -1, moveTo = -1;
            Point moveDown;
            PointF moveAt;
            bool moving;

            public void StartArranging()
            {
                arranging = true;
                hot = press = null;
                if (IsHandleCreated && Visible) Refill();
            }

            RectangleF FootButton(float x, float fy, string id, char glyph)
            {
                var r = new RectangleF(x, fy - 12, 26, 24);
                hits.Add(new KeyValuePair<RectangleF, string>(r, id));
                if (hot == id) p.FillRound(r, 7, press == id ? p.T.FillPressed : p.T.FillHover);
                p.Icon(glyph, 12f, hot == id ? p.T.Text : p.T.Sub, r.X + r.Width / 2, r.Y + r.Height / 2);
                return r;
            }

            RectangleF ArrangeCell(int i, int cols)
            {
                float x0 = (cw / scale - cols * Cell) / 2;
                return new RectangleF(x0 + (i % cols) * Cell, Pad + (i / cols) * Cell, Cell, Cell);
            }

            // All icons with their bar state
            void DrawArrange()
            {
                int n = icons.Count, cols = Math.Max(1, Math.Min(5, n));
                var order = new List<int>();
                for (int i = 0; i < n; i++) if (!moving || i != moveFrom) order.Add(i);
                if (moving) order.Insert(Math.Max(0, Math.Min(order.Count, moveTo)), -1);
                string tip = "";
                for (int slot = 0; slot < order.Count; slot++)
                {
                    int i = order[slot];
                    var cell = ArrangeCell(slot, cols);
                    if (i < 0) { p.FillRound(Inset(cell, 3), 8, Ink.A(p.T.Text, 0.08f)); continue; }
                    var ic = icons[i];
                    string id = "a" + i;
                    hits.Add(new KeyValuePair<RectangleF, string>(cell, id));
                    if (hot == id && !moving) { p.FillRound(Inset(cell, 2), 8, press == id ? p.T.FillPressed : p.T.FillHover); tip = StateLine(ic); }
                    DrawArrangeIcon(ic, cell, 1);
                }
                if (moving && moveFrom >= 0 && moveFrom < n)
                {
                    var ghost = new RectangleF(moveAt.X - Cell / 2, moveAt.Y - Cell / 2, Cell, Cell);
                    p.FillRound(Inset(ghost, 2), 8, p.T.FillHover);
                    DrawArrangeIcon(icons[moveFrom], ghost, 0.95f);
                    tip = StateLine(icons[moveFrom]);
                }
                float fy = ch / scale - Pad - 13;
                var done = FootButton(cw / scale - Pad - 26, fy, "done", (char)0xE73E);
                var reset = FootButton(done.X - 26, fy, "reset", (char)0xE72C);
                p.Text(tip.Length > 0 ? tip : Lang.T("Atur ikon tray"), Ink.Small(11f), p.T.Sub, Pad + 6, fy, reset.X - Pad - 6, StringAlignment.Near);
            }

            void DrawArrangeIcon(TrayIcon ic, RectangleF cell, float alpha)
            {
                char f = dock.TrayFlag(ic);
                bool bar = dock.TrayInBar(ic);
                var bmp = dock.TrayPicture(ic);
                float keep = p.Alpha;
                p.Alpha = keep * alpha * (f == 'h' || f == 'x' ? 0.38f : 1);
                var pic = new RectangleF(cell.X + (Cell - 16) / 2, cell.Y + (Cell - 16) / 2 - 2.5f, 16, 16);
                if (bmp != null) p.Picture(bmp, pic);
                else p.FillRound(pic, 4, p.T.Quaternary);
                p.Alpha = keep * alpha;
                if (bar) p.FillRound(new RectangleF(cell.X + Cell / 2 - 2, cell.Bottom - 9.5f, 4, 3), 1.5f, Ink.A(p.T.Text, 0.7f));
                if (f == 'p') p.Icon((char)0xE718, 8f, p.T.Accent, cell.Right - 8, cell.Y + 8);
                p.Alpha = keep;
            }

            string StateLine(TrayIcon ic)
            {
                char f = dock.TrayFlag(ic);
                string state = f == 'p' ? Lang.T("selalu di bar") : f == 'h' ? Lang.T("disembunyikan dari bar") : f == 'x' ? Lang.T("disembunyikan dari Dock") : dock.TrayInBar(ic) ? Lang.T("di bar") : Lang.T("di kisi");
                string name = FirstLine(ic.Tip);
                return name.Length > 0 ? name + " · " + state : state;
            }

            int ArrangeIndexAt(PointF at)
            {
                int n = icons.Count, cols = Math.Max(1, Math.Min(5, n));
                float x0 = (cw / scale - cols * Cell) / 2;
                int col = Math.Max(0, Math.Min(cols - 1, (int)Math.Floor((at.X - x0) / Cell)));
                int row = Math.Max(0, (int)Math.Floor((at.Y - Pad) / Cell));
                return Math.Max(0, Math.Min(n - 1, row * cols + col));
            }

            void ArrangeDown(MouseEventArgs e)
            {
                press = HitAt(e.Location);
                moveFrom = -1;
                moving = false;
                int i;
                if (e.Button == MouseButtons.Left && press != null && press.Length > 1 && press[0] == 'a' && int.TryParse(press.Substring(1), out i) && i < icons.Count)
                {
                    moveFrom = i;
                    moveDown = e.Location;
                }
                Render();
            }

            // Held and moved: drag to reorder
            bool ArrangeMove(MouseEventArgs e)
            {
                if (moveFrom < 0 || e.Button != MouseButtons.Left) return false;
                if (!moving && Math.Abs(e.X - moveDown.X) + Math.Abs(e.Y - moveDown.Y) <= 6 * scale) return false;
                moving = true;
                moveAt = new PointF(e.X / scale, e.Y / scale);
                moveTo = ArrangeIndexAt(moveAt);
                Render();
                return true;
            }

            void ArrangeUp(MouseEventArgs e)
            {
                string id = HitAt(e.Location), was = press;
                press = null;
                if (moving)
                {
                    var ic = moveFrom >= 0 && moveFrom < icons.Count ? icons[moveFrom] : null;
                    int to = moveTo;
                    moving = false;
                    moveFrom = -1;
                    if (ic != null) dock.MoveTray(ic, to);
                    else Render();
                    return;
                }
                moveFrom = -1;
                if (id == null || id != was) { Render(); return; }
                if (id == "done") { arranging = false; hot = null; Refill(); return; }
                if (id == "reset") { dock.ResetTray(); return; }
                int i;
                if (id.Length > 1 && id[0] == 'a' && int.TryParse(id.Substring(1), out i) && i < icons.Count) ArrangeMenu(icons[i]);
                else Render();
            }

            void ArrangeMenu(TrayIcon ic)
            {
                char f = dock.TrayFlag(ic);
                var m = new ContextMenuStrip();
                string name = FirstLine(ic.Tip);
                if (name.Length > 0) m.Items.Add(new ToolStripMenuItem(name.Length > 48 ? name.Substring(0, 45) + "…" : name) { Enabled = false });
                var pin = new ToolStripMenuItem(Lang.T("Selalu di bar")) { Checked = f == 'p' };
                pin.Click += delegate { dock.SetTrayFlag(ic, f == 'p' ? '-' : 'p'); };
                var hide = new ToolStripMenuItem(Lang.T("Sembunyikan dari bar")) { Checked = f == 'h' };
                hide.Click += delegate { dock.SetTrayFlag(ic, f == 'h' ? '-' : 'h'); };
                var hideDock = new ToolStripMenuItem(Lang.T("Sembunyikan dari Dock")) { Checked = f == 'x' };
                hideDock.Click += delegate { dock.SetTrayFlag(ic, f == 'x' ? '-' : 'x'); };
                m.Items.Add(pin);
                m.Items.Add(hide);
                m.Items.Add(hideDock);
                m.Items.Add(new ToolStripSeparator());
                var reset = new ToolStripMenuItem(Lang.T("Kembalikan urutan")) { Enabled = dock.TrayArranged };
                reset.Click += delegate { dock.ResetTray(); };
                m.Items.Add(reset);
                MenuLook.Apply(m);
                m.Closed += delegate
                {
                    // The card may be gone already
                    m.BeginInvoke(new Action(delegate
                    {
                        m.Dispose();
                        if (!IsDisposed && !Bounds.Contains(Cursor.Position)) CloseSoon();
                    }));
                };
                MenuGuard.Watch(m);
                m.Show(Cursor.Position);
                Render();
            }
        }
    }
}
