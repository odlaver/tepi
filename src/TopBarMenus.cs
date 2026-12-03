using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Tepi
{
    // The front app's own classic menus, read from its menu bar
    partial class Island
    {
        sealed partial class TopBar
        {
            [DllImport("user32.dll")] static extern IntPtr GetMenu(IntPtr h);
            [DllImport("user32.dll")] static extern int GetMenuItemCount(IntPtr menu);
            [DllImport("user32.dll")] static extern IntPtr GetSubMenu(IntPtr menu, int pos);
            [DllImport("user32.dll")] static extern uint GetMenuItemID(IntPtr menu, int pos);
            [DllImport("user32.dll")] static extern uint GetMenuState(IntPtr menu, uint item, uint flags);
            [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetMenuString(IntPtr menu, uint item, StringBuilder text, int max, uint flags);
            [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, int msg, IntPtr w, IntPtr l, int flags, int ms, out IntPtr result);
            [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

            const uint ByPos = 0x400;

            bool ClassicOn { get { return isle.settings.GetBool("bar.appmenu", true); } }

            IntPtr classicOf;
            List<KeyValuePair<int, string>> classic;

            // Names and positions of the menus; null when the app has none
            List<KeyValuePair<int, string>> ClassicMenus()
            {
                IntPtr h = ClassicOn ? frontH : IntPtr.Zero;
                if (h == classicOf) return classic;
                classicOf = h;
                classic = null;
                IntPtr bar = h != IntPtr.Zero && IsWindow(h) ? GetMenu(h) : IntPtr.Zero;
                int n = bar != IntPtr.Zero ? GetMenuItemCount(bar) : 0;
                if (n <= 0 || n > 20) return null;
                var list = new List<KeyValuePair<int, string>>();
                for (int i = 0; i < n; i++)
                {
                    string t = Label(MenuText(bar, i));
                    if (t.Length > 0) list.Add(new KeyValuePair<int, string>(i, t));
                }
                if (list.Count > 0) classic = list;
                return classic;
            }

            // What the left side lists: the app's menus and Window, or Tepi's set
            List<KeyValuePair<string, string>> BarMenus()
            {
                var list = new List<KeyValuePair<string, string>>();
                var own = ClassicMenus();
                if (own != null)
                {
                    for (int k = 0; k < own.Count; k++) list.Add(new KeyValuePair<string, string>("m:c" + k, own[k].Value));
                    list.Add(new KeyValuePair<string, string>("m:window", MenuName("m:window")));
                }
                else foreach (var m in MenuIds) list.Add(new KeyValuePair<string, string>(m, MenuName(m)));
                return list;
            }

            static string MenuText(IntPtr menu, int pos)
            {
                var sb = new StringBuilder(256);
                return GetMenuString(menu, (uint)pos, sb, sb.Capacity, ByPos) > 0 ? sb.ToString() : "";
            }

            // "&File\tCtrl+F" reads "File"
            static string Label(string raw)
            {
                int tab = raw.IndexOf('\t');
                if (tab >= 0) raw = raw.Substring(0, tab);
                return raw.Replace("&&", "\u0001").Replace("&", "").Replace("\u0001", "&").Trim();
            }

            static string Keys(string raw)
            {
                int tab = raw.IndexOf('\t');
                return tab >= 0 ? raw.Substring(tab + 1).Trim() : null;
            }

            // Lets the app fill or update the menu first, never long
            static void Prime(IntPtr target, IntPtr menu, int pos)
            {
                IntPtr r;
                SendMessageTimeout(target, 0x117, menu, (IntPtr)pos, 2, 200, out r);
            }

            void OpenClassic(string id)
            {
                IntPtr target = frontH;
                var own = ClassicMenus();
                int k;
                if (own == null || !int.TryParse(id.Substring(3), out k) || k >= own.Count || !IsWindow(target)) return;
                IntPtr bar = GetMenu(target);
                int pos = own[k].Key;
                IntPtr sub = GetSubMenu(bar, pos);
                if (sub == IntPtr.Zero)
                {
                    // A command right on the bar
                    Command(target, GetMenuItemID(bar, pos));
                    return;
                }
                var m = BuildClassic(target, bar, pos);
                isle.StyleMenu(m);
                menuId = id;
                Render();
                m.Closed += delegate { menuId = null; BeginInvoke(new Action(delegate { m.Dispose(); Render(); })); };
                var at = spots[id];
                m.Show(new Point(at.Left, at.Bottom + 2));
            }

            // Primed first: some apps build the submenu anew right then
            static ContextMenuStrip BuildClassic(IntPtr target, IntPtr bar, int pos)
            {
                IntPtr r;
                SendMessageTimeout(target, 0x116, bar, IntPtr.Zero, 2, 200, out r);
                Prime(target, GetSubMenu(bar, pos), pos);
                var m = new ContextMenuStrip();
                IntPtr sub = GetSubMenu(bar, pos);
                if (sub != IntPtr.Zero) Fill(m.Items, target, sub, 0);
                if (m.Items.Count == 0) m.Items.Add(new ToolStripMenuItem(Lang.T("Menu ini kosong")) { Enabled = false });
                return m;
            }

            static void Fill(ToolStripItemCollection items, IntPtr target, IntPtr menu, int depth)
            {
                int n = Math.Min(80, GetMenuItemCount(menu));
                for (int i = 0; i < n; i++)
                {
                    uint state = GetMenuState(menu, (uint)i, ByPos);
                    if ((state & 0x800) != 0)
                    {
                        if (items.Count > 0 && !(items[items.Count - 1] is ToolStripSeparator)) items.Add(new ToolStripSeparator());
                        continue;
                    }
                    string raw = MenuText(menu, i);
                    // Drawn by the app itself: no text to show
                    if (Label(raw).Length == 0) continue;
                    var it = new ToolStripMenuItem(Label(raw)) { Enabled = (state & 0x3) == 0, Checked = (state & 0x8) != 0, ShortcutKeyDisplayString = Keys(raw) };
                    IntPtr sub = GetSubMenu(menu, i);
                    if (sub != IntPtr.Zero)
                    {
                        if (depth < 3)
                        {
                            Prime(target, sub, i);
                            sub = GetSubMenu(menu, i);
                            if (sub != IntPtr.Zero) Fill(it.DropDownItems, target, sub, depth + 1);
                        }
                        if (it.DropDownItems.Count == 0) it.Enabled = false;
                    }
                    else
                    {
                        uint cmd = GetMenuItemID(menu, i);
                        it.Click += delegate { Command(target, cmd); };
                    }
                    items.Add(it);
                }
                while (items.Count > 0 && items[items.Count - 1] is ToolStripSeparator) items.RemoveAt(items.Count - 1);
            }

            // As if picked in the app's own menu
            static void Command(IntPtr target, uint cmd)
            {
                if (cmd == 0xFFFFFFFF || !IsWindow(target)) return;
                ShellApp.Activate(target);
                PostMessage(target, 0x111, (IntPtr)(cmd & 0xFFFF), IntPtr.Zero);
            }
        }
    }
}
