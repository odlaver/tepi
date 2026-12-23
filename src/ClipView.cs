using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Tepi
{
    // Clipboard page: search, rows, pins, quick paste
    partial class Island
    {
        const float ClipFindH = 38;
        string clipQuery = "";
        DateTime clipQueryPanel;
        List<ClipItem> clipShown = new List<ClipItem>();
        int clipShownVersion = -1;
        string clipShownQuery;

        bool ClipView { get { return current == View.Panel && page == PageShelf && shelfSeg == 1 && ClipsOn && clips.Count > 0; } }

        // Filtered list, rebuilt only on change
        List<ClipItem> ClipShown()
        {
            if (clipShownVersion == clipVersion && clipShownQuery == clipQuery) return clipShown;
            clipShownVersion = clipVersion;
            clipShownQuery = clipQuery;
            var list = new List<ClipItem>();
            string q = clipQuery.Trim();
            foreach (var c in clips) if (q.Length == 0 || ClipMatch(c, q)) list.Add(c);
            clipShown = list;
            return list;
        }

        static bool ClipMatch(ClipItem c, string q)
        {
            const StringComparison Any = StringComparison.OrdinalIgnoreCase;
            if (c.Kind == ClipKind.Text) return c.Text.IndexOf(q, Any) >= 0;
            if (c.Kind == ClipKind.Files) { foreach (var f in c.Files) if (f.IndexOf(q, Any) >= 0) return true; return false; }
            return Lang.T("Gambar").IndexOf(q, Any) >= 0 || "image".IndexOf(q, Any) >= 0 || (c.W + "×" + c.H).IndexOf(q, Any) >= 0;
        }

        float ClipsHeight()
        {
            if (!ClipsOn || clips.Count == 0) return 252;
            return Clamp(PanelTop + 10 + ClipFindH + clips.Count * ClipRowH, 150, 372);
        }

        // Scroll extent under the search field
        float ClipsContentH() { return ClipShown().Count * ClipRowH + ClipFindH; }

        void DrawClipsPage(float w, float h, DateTime now)
        {
            if (!ClipsOn)
            {
                float by = Empty(w, '\uE77F', Lang.T("Riwayat clipboard mati"), Lang.T("Teks, gambar, dan berkas yang disalin disimpan di memori, kata sandi dan token dilewati"), true, 252, SegHead);
                Button(new RectangleF(w / 2 - 74, by, 148, 34), "clipsOn", Lang.T("Nyalakan"), true, delegate { SetFlag("clipboard", true); });
                return;
            }
            if (clips.Count == 0)
            {
                Empty(w, '\uE77F', Lang.T("Belum ada yang disalin"), Lang.T("Teks, gambar, dan berkas yang kamu salin muncul di sini"), false, 252, SegHead);
                return;
            }
            // A new panel opening starts a fresh search
            if (clipQuery.Length > 0 && clipQueryPanel != panelOpenedUtc) clipQuery = "";
            DrawClipFind(w);
            var shown = ClipShown();
            var area = new RectangleF(10, PanelTop + ClipFindH, w - 20, h - PanelTop - ClipFindH - 10);
            if (shown.Count == 0)
            {
                p.TextCenter(Lang.T("Tidak ada yang cocok"), Ink.Text(12.5f), p.T.Sub, w / 2, area.Y + 28);
                return;
            }
            var st = g.Save();
            g.IntersectClip(area);
            float y = area.Y - clipScroll.Value;
            for (int i = 0; i < shown.Count; i++, y += ClipRowH)
            {
                if (y + ClipRowH < area.Top || y > area.Bottom) continue;
                var row = new RectangleF(PageEdge, y + 2, w - 2 * PageEdge, ClipRowH - 4);
                DrawClipRow(shown[i], i, row, row.Top >= area.Top - 1 && row.Bottom <= area.Bottom + 1);
            }
            g.Restore(st);
        }

        void DrawClipFind(float w)
        {
            var r = new RectangleF(PageEdge, PanelTop + 2, w - 2 * PageEdge, 30);
            bool typing = keyboardMode && ClipView;
            AddHit(r, "clipFind", ClipFindFocus);
            p.FillRound(r, 15, Ink.Mix(p.T.Fill, p.T.FillHover, HoverK("clipFind")));
            if (typing) p.StrokeRound(r, 15, Ink.A(p.T.Accent, 0.9f), 1.4f);
            float cy = r.Y + r.Height / 2, tx = r.X + 37;
            p.Icon('\uE721', 12f, p.T.Sub, r.X + 16 + Ink.IconHalf('\uE721', 12f), cy);
            float right = r.Right - 16;
            if (clipQuery.Length > 0)
            {
                var x = new RectangleF(r.Right - 30.5f, cy - 11, 22, 22);
                AddHit(x, "clipFindClear", delegate { clipQuery = ""; clipScroll.Snap(0); Kick(); });
                if (HoverK("clipFindClear") > 0) p.Circle(x.X + 11, cy, 10, Ink.A(p.T.FillHover, HoverK("clipFindClear")));
                p.Cross(x.X + 11, cy, 8, p.T.Sub);
                right = x.X - 6;
                string count = Lang.F("{0} cocok", ClipShown().Count);
                float cw = p.Measure(count, Ink.Small(11f));
                p.TextRight(count, Ink.Small(11f), p.T.Hint, right, cy);
                right -= cw + 10;
            }
            var f = Ink.Text(12.5f);
            if (clipQuery.Length == 0)
            {
                p.Text(typing ? Lang.T("Ketik untuk mencari, 1 sampai 9 menempel") : Lang.T("Cari di clipboard"), f, p.T.Hint, tx, cy, right - tx, StringAlignment.Near);
                if (typing) g.DrawLine(p.P(p.T.Text, 1.2f), tx - 1, cy - 7, tx - 1, cy + 7);
                return;
            }
            // Long queries show their end
            string shown = clipQuery;
            while (shown.Length > 1 && p.Measure(shown, f) > right - tx - 6) shown = shown.Substring(1);
            p.Text(shown, f, p.T.Text, tx, cy, right - tx, StringAlignment.Near);
            if (typing)
            {
                float cx = tx + p.Measure(shown, f) + 1;
                g.DrawLine(p.P(p.T.Text, 1.2f), cx, cy - 7, cx, cy + 7);
            }
        }

        void DrawClipRow(ClipItem c, int i, RectangleF row, bool live)
        {
            string id = (c.Pinned ? "clipk" : "clip") + c.Id, pin = "clipPin" + c.Id;
            float rowK = Math.Max(HoverK(id), HoverK(pin));
            if (rowK > 0) p.FillRound(row, 14, Ink.A(p.T.Fill, rowK));
            float rcy = row.Y + row.Height / 2;
            var slot = new RectangleF(row.X + 16, rcy - ClipThumbH / 2, ClipThumbW, ClipThumbH);
            if (c.Kind == ClipKind.Image && c.Thumb != null)
            {
                p.Image(c.Thumb, slot, 8);
                p.StrokeRound(slot, 8, Ink.A(p.T.Text, 0.14f), 1f);
            }
            else
            {
                p.FillRound(slot, 8, Ink.A(p.T.Fill, 0.7f + 0.3f * rowK));
                char glyph = c.Kind == ClipKind.Files ? (c.Files.Length > 1 ? '\uE8B7' : '\uE8A5') : c.Kind == ClipKind.Image ? '\uEB9F' : '\uE8C8';
                p.Icon(glyph, 13f, p.T.Sub, slot.X + slot.Width / 2, rcy);
            }
            // Keyboard: digit caps for quick paste
            bool cap = keyboardMode && i < 9;
            float reserve = 42 + (cap ? 26 : 0);
            float tx = slot.Right + 10, tw = row.Right - tx - reserve;
            p.Text(ClipTitle(c), Ink.Semi(12.5f), p.T.Text, tx, rcy - 8, tw, StringAlignment.Near);
            p.Text(ClipMeta(c), Ink.Small(11f), p.T.Hint, tx, rcy + 9, tw, StringAlignment.Near);
            var pb = new RectangleF(row.Right - 30 - Ink.IconHalf('\uE718', 12f), rcy - 14, 28, 28);
            if (cap)
            {
                var k = new RectangleF(pb.X - 24, rcy - 10, 20, 20);
                p.StrokeRound(k, 6, Ink.A(p.T.Sub, 0.6f), 1f);
                p.TextCenter((i + 1).ToString(), Ink.SmallSemi(11f), p.T.Sub, k.X + k.Width / 2, rcy);
            }
            float pk = c.Pinned ? 1 : rowK;
            if (rowK > 0) p.Circle(pb.X + 14, rcy, 12, Ink.A(Ink.Mix(p.T.Fill, p.T.FillHover, HoverK(pin)), rowK));
            if (pk > 0) p.Icon(c.Pinned && HoverK(pin) > 0.5f ? '\uE77A' : '\uE718', 12f, Ink.A(c.Pinned ? p.T.Text : p.T.Sub, pk), pb.X + 14, rcy);
            if (!live) return;
            var pick = c;
            AddHit(row, id, delegate { CopyClip(pick); }, null, delegate { ClipMenu(pick, id); });
            // Added last: wins over the row
            AddHit(pb, pin, delegate { TogglePin(pick); });
        }

        // Click on the field: island takes the keys
        void ClipFindFocus()
        {
            if (!keyboardMode)
            {
                keyboardReturn = FocusHome.Now();
                keyboardMode = true;
                focusId = null;
                if (!SetForegroundWindow(Handle)) ShellApp.Activate(Handle);
            }
            clipQueryPanel = panelOpenedUtc;
            Kick();
        }

        // Keys in the clipboard view: -1 not ours, 0 pass to WM_CHAR, 1 handled
        int ClipKey(Keys keyData)
        {
            if (!ClipView) return -1;
            Keys key = keyData & Keys.KeyCode, mods = keyData & Keys.Modifiers;
            if (mods == Keys.None && ((key >= Keys.D1 && key <= Keys.D9) || (key >= Keys.NumPad1 && key <= Keys.NumPad9)))
            {
                QuickPaste(key >= Keys.NumPad1 ? key - Keys.NumPad1 : key - Keys.D1);
                return 1;
            }
            if (key == Keys.Back && mods == Keys.None)
            {
                if (clipQuery.Length == 0) return -1;
                SetClipQuery(clipQuery.Substring(0, clipQuery.Length - 1));
                return 1;
            }
            if (key == Keys.Escape && clipQuery.Length > 0) { SetClipQuery(""); return 1; }
            if (key == Keys.Enter && focusId == null && clipQuery.Length > 0) { QuickPaste(0); return 1; }
            if (key == Keys.Space && mods == Keys.None && clipQuery.Length > 0) return 0;
            return KeyHint.Typing(keyData) ? 0 : -1;
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            base.OnKeyPress(e);
            if (!keyboardMode || !ClipView || char.IsControl(e.KeyChar)) return;
            if (clipQuery.Length < 80) SetClipQuery(clipQuery + e.KeyChar);
            e.Handled = true;
        }

        void SetClipQuery(string q)
        {
            clipQuery = q;
            clipQueryPanel = panelOpenedUtc;
            clipScroll.Snap(0);
            Kick();
        }

        // Digit N: put back, return focus, Ctrl+V
        void QuickPaste(int i)
        {
            var shown = ClipShown();
            if (i < 0 || i >= shown.Count) return;
            // The bare desktop takes no paste
            PasteClip(shown[i], FocusHome.IsShell(keyboardReturn) ? IntPtr.Zero : GetAncestor(keyboardReturn, 3), delegate { clipQuery = ""; ExitKeyboard(); });
        }

        // Put back, hand focus back, Ctrl+V
        void PasteClip(ClipItem c, IntPtr target, Action restore)
        {
            if (!SetClip(c)) return;
            restore();
            if (target == IntPtr.Zero || target == Handle) { ShowOk('\uE8C8', Lang.T("Disalin"), Lang.T("Tempel dengan Ctrl+V"), true); return; }
            if (!selfElevated && Elevated(target)) { ShowOk('\uE8C8', Lang.T("Disalin"), Lang.T("Jendela admin, tempel sendiri dengan Ctrl+V"), true); return; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                // Focus goes back first
                for (int n = 0; n < 20 && GetAncestor(GetForegroundWindow(), 3) != target; n++) Thread.Sleep(15);
                bool sent = false;
                var keys = Chord(0x56);
                if (GetAncestor(GetForegroundWindow(), 3) == target) sent = SendInput((uint)keys.Length, keys, Marshal.SizeOf(typeof(INPUT))) == keys.Length;
                if (!sent) Post(delegate { ShowOk('\uE8C8', Lang.T("Disalin"), Lang.T("Tempel dengan Ctrl+V"), true); });
            });
        }

        // Spoken names for this page
        string ClipLabel(string id)
        {
            if (id == "clipFind") return Lang.T("Cari di clipboard");
            if (id == "clipFindClear") return Lang.T("Hapus pencarian");
            if (!id.StartsWith("clip", StringComparison.Ordinal)) return null;
            bool pin = id.StartsWith("clipPin", StringComparison.Ordinal);
            int n;
            if (!int.TryParse(id.Substring(pin ? 7 : id.StartsWith("clipk", StringComparison.Ordinal) ? 5 : 4), out n)) return null;
            var c = clips.Find(x => x.Id == n);
            if (c == null) return null;
            return pin ? (c.Pinned ? Lang.T("Lepas sematan") : Lang.T("Sematkan")) : ClipTitle(c);
        }
    }
}
