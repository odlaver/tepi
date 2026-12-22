using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Tepi
{
    // Folder stacks, read only when opened
    partial class Island
    {
        sealed class FolderStack
        {
            public string Path = "";
            public bool Grid;
        }

        const int StackMax = 8;

        // "path>l|path>g": list or grid per folder
        List<FolderStack> DockStacks()
        {
            var list = new List<FolderStack>();
            foreach (var part in settings.Get("dockbar.stacks", "").Split('|'))
            {
                int gt = part.LastIndexOf('>');
                if (gt <= 0 || gt != part.Length - 2) continue;
                string path = part.Substring(0, gt);
                if (list.Exists(x => string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase))) continue;
                list.Add(new FolderStack { Path = path, Grid = part[gt + 1] == 'g' });
                if (list.Count >= StackMax) break;
            }
            return list;
        }

        void SetDockStacks(List<FolderStack> stacks)
        {
            SaveStacks(stacks);
            if (dockWin != null) dockWin.StacksChanged();
        }

        void SaveStacks(List<FolderStack> stacks)
        {
            var parts = new List<string>();
            foreach (var s in stacks) parts.Add(s.Path + ">" + (s.Grid ? 'g' : 'l'));
            if (parts.Count > 0) settings.Set("dockbar.stacks", string.Join("|", parts.ToArray()));
            else settings.Remove("dockbar.stacks");
            settings.Save();
        }

        // Full path of an existing folder
        static string StackPath(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || path.IndexOfAny(new[] { '|', '>', '<', '"', '*', '?' }) >= 0) return null;
                string full = System.IO.Path.GetFullPath(path);
                string root = System.IO.Path.GetPathRoot(full);
                // Network folders could stall the Dock
                if (string.IsNullOrEmpty(root) || root.StartsWith(@"\\", StringComparison.Ordinal) || new DriveInfo(root).DriveType == DriveType.Network) return null;
                if (!Directory.Exists(full)) return null;
                return full.Length > 3 ? full.TrimEnd('\\') : full;
            }
            catch (Exception) { return null; }
        }

        bool AddDockStack(string path)
        {
            string full = StackPath(path);
            if (full == null) return false;
            var list = DockStacks();
            if (list.Exists(x => string.Equals(x.Path, full, StringComparison.OrdinalIgnoreCase)) || list.Count >= StackMax) return false;
            list.Add(new FolderStack { Path = full });
            SetDockStacks(list);
            return true;
        }

        void RemoveDockStack(string path)
        {
            var list = DockStacks();
            list.RemoveAll(x => string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase));
            SetDockStacks(list);
        }

        // List or grid, per stack
        bool StackGrid(string path, bool downloads)
        {
            if (downloads) return settings.Get("dockbar.downloads.view", "list") == "grid";
            var s = DockStacks().Find(x => string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase));
            return s != null && s.Grid;
        }

        void SetStackGrid(string path, bool downloads, bool grid)
        {
            if (downloads)
            {
                if (grid) settings.Set("dockbar.downloads.view", "grid");
                else settings.Remove("dockbar.downloads.view");
                settings.Save();
                return;
            }
            var list = DockStacks();
            var s = list.Find(x => string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase));
            if (s == null || s.Grid == grid) return;
            s.Grid = grid;
            SaveStacks(list);
        }

        static string StackName(string path)
        {
            string n = ShellApp.DisplayName(path);
            if (string.IsNullOrEmpty(n)) n = System.IO.Path.GetFileName(path.TrimEnd('\\'));
            return string.IsNullOrEmpty(n) ? path : n;
        }

        sealed class StackItem
        {
            public string Path, Name;
            public bool Dir;
            public DateTime Utc;
            public long Size;
            public Bitmap Pic;
        }

        // Newest visible entries, at most max
        static List<StackItem> ReadStack(string dir, int max)
        {
            var list = new List<StackItem>();
            foreach (var f in new DirectoryInfo(dir).EnumerateFileSystemInfos())
            {
                if ((f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0 || FinalName(f.FullName) != null) continue;
                var t = f.LastWriteTimeUtc;
                if (list.Count == max && t <= list[max - 1].Utc) continue;
                var it = new StackItem { Path = f.FullName, Name = f.Name, Dir = f is DirectoryInfo, Utc = t, Size = f is FileInfo ? ((FileInfo)f).Length : -1 };
                int at = list.FindIndex(x => t > x.Utc);
                if (at < 0) list.Add(it); else list.Insert(at, it);
                if (list.Count > max) list.RemoveAt(max);
            }
            return list;
        }

        partial class DockWindow
        {
            readonly Dictionary<string, Bitmap> stackIcons = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);

            static int StackIndex(string slotId)
            {
                int i;
                return slotId.StartsWith("stk:", StringComparison.Ordinal) && int.TryParse(slotId.Substring(4), out i) ? i : -1;
            }

            string StackPathAt(int index)
            {
                var list = isle.DockStacks();
                return index >= 0 && index < list.Count ? list[index].Path : null;
            }

            public void StacksChanged()
            {
                if (closing || !IsHandleCreated) return;
                FreeStackIcons();
                if (sheet is StackSheet) SheetDone(sheet);
                drawnSig = "";
                Render();
            }

            void FreeStackIcons()
            {
                foreach (var b in stackIcons.Values) if (b != null) b.Dispose();
                stackIcons.Clear();
            }

            // Folder's own icon, not its contents
            void DrawStackTile(RectangleF r, int index, Color ink)
            {
                string path = StackPathAt(index);
                if (path == null) return;
                Bitmap b;
                if (!stackIcons.TryGetValue(path, out b))
                {
                    b = ShellApp.Icon(path, IconSourcePx());
                    stackIcons[path] = b;
                }
                var gr = Glyph(r);
                if (b == null) { p.Icon((char)0xE8B7, 16 * r.Width / 42f, ink, gr.X + gr.Width / 2, gr.Y + gr.Height / 2); return; }
                var keep = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(b, gr);
                g.InterpolationMode = keep;
            }

            string StackTileLabel(string slotId)
            {
                string path = StackPathAt(StackIndex(slotId));
                return path == null ? "" : StackName(path);
            }

            // Clicking the tile again closes it
            void OpenStack(string slotId, string path, bool downloads)
            {
                if (sheet != null)
                {
                    bool same = sheet.Kind == "stack:" + slotId;
                    SheetDone(sheet);
                    if (same) return;
                }
                if (path == null) return;
                CloseCard();
                labelShow.Target = 0;
                Reveal(true);
                sheet = new StackSheet(isle, this, slotId, path, downloads);
                sheet.OpenAt(HitScreenRect("sys:" + slotId), Full ? Rectangle.Empty : ToScreen(centerPill), mon, BarTopShownScreen(), scale);
            }

            void StackMenu(int index)
            {
                string path = StackPathAt(index);
                if (path == null) return;
                bool grid = isle.StackGrid(path, false);
                var m = new ContextMenuStrip();
                m.Items.Add(new ToolStripMenuItem(StackName(path)) { Enabled = false });
                m.Items.Add(new ToolStripMenuItem(Lang.T("Daftar"), null, delegate { isle.SetStackGrid(path, false, false); }) { Checked = !grid });
                m.Items.Add(new ToolStripMenuItem(Lang.T("Kisi"), null, delegate { isle.SetStackGrid(path, false, true); }) { Checked = grid });
                m.Items.Add(new ToolStripSeparator());
                m.Items.Add(Lang.T("Buka folder"), null, delegate { Launch(path); });
                m.Items.Add(Lang.T("Lepas dari Dock"), null, delegate { isle.RemoveDockStack(path); });
                ShowMenu(m);
            }

            void PickStack()
            {
                using (var d = new FolderBrowserDialog { Description = Lang.T("Folder untuk Dock"), ShowNewFolderButton = false })
                    if (FocusHome.Ask(d, this) == DialogResult.OK && !isle.AddDockStack(d.SelectedPath)) Log.Write("dock stack: not added");
            }

            static bool IsFolder(string f) { return !f.StartsWith(@"\\", StringComparison.Ordinal) && Directory.Exists(f); }
        }

        // Newest items as list or grid
        sealed class StackSheet : GlassSheet
        {
            const float Pad = 16, Head = 52, Foot = 44, Row = 36, CellW = 84, CellH = 92;
            const int ListMax = 10, GridCols = 4, GridMax = 12, PicPx = 48;
            readonly string dir;
            readonly bool downloads;
            bool grid;
            List<StackItem> items = new List<StackItem>();
            string error;
            volatile bool gone;
            readonly ManualResetEvent read = new ManualResetEvent(false), ready = new ManualResetEvent(false);
            List<StackItem> readList;
            string readError;
            string downId;
            PointF downAt;
            bool dragOut;

            public StackSheet(Island isle, DockWindow dock, string slotId, string path, bool downloads) : base(isle, dock, "stack:" + slotId, "Tepi Dock")
            {
                dir = path;
                this.downloads = downloads;
                grid = isle.StackGrid(path, downloads);
                W = Pad * 2 + GridCols * CellW;
                var t = new Thread(ReadWorker) { IsBackground = true, Name = "stack", Priority = ThreadPriority.BelowNormal };
                t.SetApartmentState(ApartmentState.STA);
                t.Start();
            }

            // Worker: folder, then pictures
            void ReadWorker()
            {
                try
                {
                    List<StackItem> list = null;
                    try { list = ReadStack(dir, GridMax); }
                    catch (Exception ex) { readError = ex.Message; Log.Write("dock stack read: " + ex.Message); }
                    readList = list ?? new List<StackItem>();
                    read.Set();
                    // Posts need the window
                    if (!ready.WaitOne(3000) || gone) return;
                    Post(Late);
                    int px = (int)Math.Ceiling(PicPx * Math.Max(1, scale));
                    foreach (var it in readList)
                    {
                        if (gone) return;
                        Bitmap b = null;
                        try { b = ShellThumbs.Get(it.Path, px); }
                        catch (Exception) { }
                        if (b == null) continue;
                        var item = it;
                        var made = b;
                        if (!Post(delegate { if (gone || IsDisposed) { made.Dispose(); return; } item.Pic = made; Render(); })) { made.Dispose(); return; }
                    }
                }
                catch (Exception ex) { Log.Write("dock stack: " + ex.Message); }
            }

            bool Post(Action a)
            {
                if (gone) return false;
                try { BeginInvoke(a); return true; }
                catch (Exception) { return false; }
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                ready.Set();
            }

            // Slow read: fill and resize once
            void Late()
            {
                if (gone || IsDisposed || ReferenceEquals(items, readList)) return;
                Take();
                Refit(WantH());
                Render();
            }

            int Count { get { return Math.Min(items.Count, grid ? GridMax : ListMax); } }

            float WantH()
            {
                int n = Count;
                if (n == 0) return Head + 64 + Foot;
                return grid ? Head + (float)Math.Ceiling(n / (float)GridCols) * CellH + 8 + Foot : Head + n * Row + 10 + Foot;
            }

            protected override void Opening(Rectangle mon, int barTop)
            {
                // Wait briefly for the folder
                if (read.WaitOne(250)) Take();
                H = WantH();
            }

            void Take()
            {
                if (readList == null) return;
                items = readList;
                error = readError;
            }

            protected override void Teardown()
            {
                gone = true;
                foreach (var it in items) if (it.Pic != null) { it.Pic.Dispose(); it.Pic = null; }
            }

            protected override void Backdrop(RectangleF r) { Shelf(r, Foot); }

            protected override void Draw()
            {
                p.Icon((char)0xE8B7, 14f, p.T.Sub, Pad + 9, 26);
                p.Text(downloads ? Lang.T("Unduhan") : StackName(dir), Ink.Semi(14f), p.T.Text, Pad + 26, 26, W - Pad * 2 - 70, StringAlignment.Near);
                Button(new RectangleF(W - Pad - 34, 10, 34, 32), "view", grid ? (char)0xE8FD : (char)0xF0E2, grid ? Lang.T("Tampilkan sebagai daftar") : Lang.T("Tampilkan sebagai kisi"), 14f);
                int n = Count;
                if (n == 0)
                {
                    string empty = readList == null ? Lang.T("Membaca folder…") : error != null ? Lang.T("Folder tidak bisa dibaca") : downloads ? Lang.T("Belum ada unduhan") : Lang.T("Folder kosong");
                    p.Text(empty, Ink.Small(12.5f), p.T.Sub, Pad + 4, Head + 30, W - Pad * 2, StringAlignment.Near);
                }
                else if (grid) DrawGrid(n);
                else DrawList(n);
                var open = new RectangleF(Pad - 6, H - Foot + 6, W - Pad * 2 + 12, Foot - 12);
                Hit(open, "open");
                float hk = HotK("open");
                if (hk > 0) p.FillRound(open, 10, Ink.A(p.T.FillHover, hk));
                p.Icon((char)0xE838, 13f, Ink.Mix(p.T.Sub, p.T.Text, hk), open.X + 18, open.Y + open.Height / 2);
                p.Text(downloads ? Lang.T("Buka folder Unduhan") : Lang.T("Buka folder"), Ink.Small(12.5f), Ink.Mix(p.T.Sub, p.T.Text, hk), open.X + 34, open.Y + open.Height / 2, open.Width - 44, StringAlignment.Near);
            }

            void DrawList(int n)
            {
                for (int i = 0; i < n; i++)
                {
                    var it = items[i];
                    string id = "i" + i;
                    var r = new RectangleF(Pad - 6, Head + i * Row, W - Pad * 2 + 12, Row - 2);
                    Hit(r, id);
                    float hk = HotK(id);
                    if (hk > 0 || pressId == id) p.FillRound(r, 10, pressId == id ? p.T.FillPressed : Ink.A(p.T.FillHover, hk));
                    float cy = r.Y + r.Height / 2;
                    DrawPic(it, new RectangleF(r.X + 8, cy - 10, 20, 20), 4);
                    string when = Fmt.AgoShort(it.Utc);
                    float ww = p.Measure(when, Ink.Small(11f));
                    p.Text(it.Name, Ink.Small(12.5f), p.T.Text, r.X + 36, cy, r.Width - 52 - ww, StringAlignment.Near);
                    p.TextRight(when, Ink.Small(11f), p.T.Sub, r.Right - 8, cy);
                }
            }

            void DrawGrid(int n)
            {
                for (int i = 0; i < n; i++)
                {
                    var it = items[i];
                    string id = "i" + i;
                    var r = new RectangleF(Pad + (i % GridCols) * CellW, Head + (i / GridCols) * CellH, CellW, CellH - 4);
                    Hit(r, id);
                    float hk = HotK(id);
                    if (hk > 0 || pressId == id) p.FillRound(r, 12, pressId == id ? p.T.FillPressed : Ink.A(p.T.FillHover, hk));
                    DrawPic(it, new RectangleF(r.X + (CellW - PicPx) / 2, r.Y + 8, PicPx, PicPx), 9);
                    p.Text(it.Name, Ink.Small(11f), p.T.Text, r.X + CellW / 2, r.Bottom - 16, CellW - 10, StringAlignment.Center);
                }
            }

            // Picture, or a glyph until loaded
            void DrawPic(StackItem it, RectangleF r, float radius)
            {
                if (it.Pic != null)
                {
                    var keep = g.InterpolationMode;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    p.Picture(it.Pic, r);
                    g.InterpolationMode = keep;
                    return;
                }
                p.FillRound(r, radius, p.T.Fill);
                p.Icon(it.Dir ? (char)0xE8B7 : (char)0xE7C3, r.Width * 0.45f, p.T.Sub, r.X + r.Width / 2, r.Y + r.Height / 2);
            }

            StackItem ItemOf(string id)
            {
                int i;
                if (id == null || id.Length < 2 || id[0] != 'i' || !int.TryParse(id.Substring(1), out i)) return null;
                return i < Count ? items[i] : null;
            }

            protected override void Clicked(string id, MouseButtons button)
            {
                if (id == "view" && button == MouseButtons.Left)
                {
                    grid = !grid;
                    isle.SetStackGrid(dir, downloads, grid);
                    Refit(WantH());
                    return;
                }
                if (id == "open" && button == MouseButtons.Left) { Done(); Open(dir, null); return; }
                var it = ItemOf(id);
                if (it == null) return;
                if (button == MouseButtons.Left) { Done(); Open(it.Path, null); return; }
                if (button == MouseButtons.Right)
                {
                    var m = new ContextMenuStrip();
                    string path = it.Path;
                    m.Items.Add(Lang.T("Buka"), null, delegate { Done(); Open(path, null); });
                    m.Items.Add(Lang.T("Tampilkan di folder"), null, delegate
                    {
                        Done();
                        try { Process.Start("explorer.exe", "/select,\"" + path + "\""); }
                        catch (Exception ex) { Log.Write("stack reveal: " + ex.Message); }
                    });
                    ShowMenu(m);
                }
            }

            // Pressed then moved: a normal file drag
            protected override bool Drag(string id, PointF at)
            {
                var it = ItemOf(id);
                if (it == null) return false;
                if (id != downId) { downId = id; downAt = at; return false; }
                if (Math.Abs(at.X - downAt.X) + Math.Abs(at.Y - downAt.Y) < 6 || dragOut) return false;
                dragOut = true;
                try { DoDragDrop(new DataObject(DataFormats.FileDrop, new[] { it.Path }), DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link); }
                catch (Exception ex) { Log.Write("stack drag: " + ex.Message); }
                finally { dragOut = false; downId = null; pressId = null; }
                Done();
                return true;
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                downId = null;
                base.OnMouseUp(e);
            }

            protected override void OnDeactivate(EventArgs e)
            {
                if (dragOut) return;
                base.OnDeactivate(e);
            }
        }
    }
}
