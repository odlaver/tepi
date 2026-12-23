using System;
using System.Collections.Generic;
using System.Drawing;

namespace Tepi
{
    // Text and icon a script put on a surface
    class ScriptItem
    {
        public string Id = "", Text = "";
        public char Glyph;
        public bool Dock;
        public DateTime ExpiresUtc;
    }

    // Script items: Tepi.exe --item, POST /item
    partial class Island
    {
        const int ItemMax = 3, ItemTextMax = 24, ItemTtlDefault = 300;
        static readonly string[] DockItemIds = { "item0", "item1", "item2" };
        // Dock widths in DIP, set on the UI thread
        static readonly float[] dockItemW = new float[ItemMax];

        // Under actLock, like activities
        List<ScriptItem> items;
        int itemsPosted;
        ScriptItem[] barItems = new ScriptItem[0], dockItems = new ScriptItem[0];

        bool ItemsOn { get { return settings.GetBool("items.on", false); } }

        static string[] dockSpanIds;

        // Dock widgets, then script items
        static string[] DockSpanIds
        {
            get
            {
                if (dockSpanIds == null)
                {
                    var all = new List<string>(DockWidgetIds);
                    all.AddRange(DockItemIds);
                    dockSpanIds = all.ToArray();
                }
                return dockSpanIds;
            }
        }

        // Hub thread
        string ItemRequest(Dictionary<string, object> d)
        {
            if (!ItemsOn) return ScriptFail("off");
            string id = ScriptId(Json.Str(d, "id"));
            if (id == null) return ScriptFail("id");
            string state = Json.Str(d, "state");
            if (state == "remove")
            {
                lock (actLock) if (items != null) items.RemoveAll(x => x.Id == id);
                PostItems();
                return ScriptOk;
            }
            if (state.Length > 0 && state != "set") return ScriptFail("state");
            string text = CleanText(Json.Str(d, "text"), ItemTextMax), where = Json.Str(d, "where");
            if (text.Length == 0) return ScriptFail("text");
            if (where.Length > 0 && where != "bar" && where != "dock") return ScriptFail("where");
            int ttl = ScriptTtl(d, ItemTtlDefault);
            if (ttl < 0) return ScriptFail("ttl");
            lock (actLock)
            {
                if (items == null) items = new List<ScriptItem>();
                var it = items.Find(x => x.Id == id);
                if (it == null)
                {
                    if (items.Count >= ItemMax) return ScriptFail("limit");
                    it = new ScriptItem { Id = id, Glyph = ScriptGlyph(null) };
                    items.Add(it);
                }
                it.Text = text;
                if (d.ContainsKey("icon")) it.Glyph = ScriptGlyph(Json.Str(d, "icon"));
                if (where.Length > 0) it.Dock = where == "dock";
                it.ExpiresUtc = DateTime.UtcNow.AddSeconds(ttl);
            }
            PostItems();
            return ScriptOk;
        }

        void PostItems()
        {
            if (System.Threading.Interlocked.Exchange(ref itemsPosted, 1) == 0) Post(ItemsChanged);
        }

        // UI thread: copies for the bar and the Dock
        void ItemsChanged()
        {
            System.Threading.Interlocked.Exchange(ref itemsPosted, 0);
            var bar = new List<ScriptItem>();
            var dock = new List<ScriptItem>();
            lock (actLock)
                if (items != null)
                    foreach (var it in items)
                    {
                        var c = new ScriptItem { Id = it.Id, Text = it.Text, Glyph = it.Glyph, Dock = it.Dock, ExpiresUtc = it.ExpiresUtc };
                        (c.Dock ? dock : bar).Add(c);
                    }
            barItems = bar.ToArray();
            dockItems = dock.ToArray();
            if (dockItems.Length > 0)
                using (var b = new Bitmap(1, 1))
                using (var mg = Graphics.FromImage(b))
                    for (int i = 0; i < dockItems.Length; i++)
                        dockItemW[i] = Clamp(mg.MeasureString(dockItems[i].Text, Ink.Semi(13f)).Width + 36, 64, 220);
            ArmExpiry();
            if (topBar != null) topBar.ItemsChanged();
            if (dockWin != null) dockWin.Redraw();
        }

        void ClearItems()
        {
            lock (actLock) items = null;
            ItemsChanged();
        }

        void SetScriptItems(bool on)
        {
            settings.Set("items.on", on);
            settings.Save();
            if (!on) ClearItems();
        }

        // Dock span: one widget per item
        void AddDockItems(List<string> list)
        {
            for (int i = 0; i < dockItems.Length && i < DockItemIds.Length; i++) list.Add(DockItemIds[i]);
        }

        static bool IsDockItem(string id) { return id.StartsWith("item", StringComparison.Ordinal); }

        static float DockItemW(string id)
        {
            int i = Array.IndexOf(DockItemIds, id);
            return i < 0 ? 80 : Math.Max(64, dockItemW[i]);
        }

        ScriptItem DockItemAt(string id)
        {
            int i = Array.IndexOf(DockItemIds, id);
            return i >= 0 && i < dockItems.Length ? dockItems[i] : null;
        }

        sealed partial class TopBar
        {
            public void ItemsChanged() { if (!closing && !IsDisposed) Render(); }

            // Right side, before the tray; nothing to click
            float DrawItems(float right, float cy, float H)
            {
                float x = right;
                var f = Ink.Text(13f);
                for (int i = isle.barItems.Length - 1; i >= 0; i--)
                {
                    var it = isle.barItems[i];
                    float text = Math.Min(200, p.Measure(it.Text, f)), half = Ink.IconHalf(it.Glyph, 12.5f), at = 15 + half * 2, w = at + text + 8.5f;
                    var r = new RectangleF(x - w, 4, w, H - 8);
                    p.Icon(it.Glyph, 12.5f, p.T.Text, r.X + 8.5f + half, cy);
                    p.Text(it.Text, f, p.T.Text, r.X + at, cy, text + 6, StringAlignment.Near);
                    x = r.X;
                }
                return x;
            }
        }

        sealed partial class DockWindow
        {
            void DrawItemWidget(string id, RectangleF r, float cy)
            {
                var it = isle.DockItemAt(id);
                if (it == null) return;
                float half = Ink.IconHalf(it.Glyph, 14f), x = Lead(r, half * 2, it.Text, Ink.Semi(13f), "");
                p.Icon(it.Glyph, 14f, p.T.Text, x - 7 - half, cy);
                p.Text(it.Text, Ink.Semi(13f), p.T.Text, x, cy, r.Right - 4 - x, StringAlignment.Near);
            }
        }
    }
}
