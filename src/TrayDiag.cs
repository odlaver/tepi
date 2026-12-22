using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

namespace Tepi
{
    // Tray diagnostics for the About page
    partial class Island
    {
        // English on purpose: pasted into GitHub issues
        internal string TrayDiagText()
        {
            var sb = new StringBuilder();
            sb.Append("Tepi ").Append(AppVersion).Append(", ").Append(Feedback.Windows()).Append('\n');
            bool dockOn = dockWin != null;
            sb.Append("Dock: ").Append(dockOn ? "on" : "off")
              .Append(", replaces taskbar: ").Append(Yes(settings.GetBool("dockbar.replace", false)))
              .Append(", own tray: ").Append(Yes(settings.GetBool("dockbar.tray", true)))
              .Append(", hide: ").Append(settings.Get("dockbar.hide", "never"))
              .Append(", style: ").Append(settings.Get("dockbar.style", "float"))
              .Append(", top bar: ").Append(Yes(TopBarOn)).Append('\n');
            if (dockOn) dockWin.TrayReport(sb);
            return sb.ToString().Replace("\n", Environment.NewLine);
        }

        static string Yes(bool on) { return on ? "yes" : "no"; }

        partial class DockWindow
        {
            const int DiagNames = 24;

            public void TrayReport(StringBuilder sb)
            {
                var t = tray;
                if (t == null)
                {
                    sb.Append("Tray host: not running").Append(Dry ? " (test mode)" : "").Append('\n');
                    return;
                }
                var all = t.Snapshot();
                var bar = new List<string>();
                var grid = new List<string>();
                var left = new List<string>();
                var why = new SortedDictionary<string, int>(StringComparer.Ordinal);
                int blank = 0;
                var lost = new List<string>();
                foreach (var ic in all) if (ic.Lost) lost.Add(ic.ExeName);
                all.RemoveAll(x => x.Lost);
                foreach (var ic in all)
                {
                    string w = ic.Unshown();
                    if (w != null)
                    {
                        int n;
                        why.TryGetValue(w, out n);
                        why[w] = n + 1;
                        if (w != "system") left.Add(ic.ExeName + " (" + w + ")");
                        continue;
                    }
                    if (ic.BadPic) blank++;
                    (InBar(ic) ? bar : grid).Add(ic.ExeName);
                }
                sb.Append("Tray icons received: ").Append(all.Count)
                  .Append(" (in bar ").Append(bar.Count)
                  .Append(", in grid ").Append(grid.Count)
                  .Append(", not shown ").Append(all.Count - bar.Count - grid.Count).Append(")\n");
                if (why.Count > 0)
                {
                    var parts = new List<string>();
                    foreach (var kv in why) parts.Add((kv.Key == "system" ? "Windows system icon, shown by the status cluster" : kv.Key) + " " + kv.Value);
                    sb.Append("Not shown, by reason: ").Append(string.Join(", ", parts.ToArray())).Append('\n');
                }
                if (blank > 0) sb.Append("Blank slots (icon unreadable): ").Append(blank).Append('\n');
                if (left.Count > 0) sb.Append("Not shown: ").Append(Names(left)).Append('\n');
                sb.Append("In bar: ").Append(Names(bar)).Append('\n');
                sb.Append("In grid: ").Append(Names(grid)).Append('\n');
                sb.Append("Stand-ins in grid (icon never received): ").Append(Names(lost)).Append('\n');
                sb.Append("Refused adds: ").Append(t.Refused)
                  .Append(", GUID icons moved to a new window: ").Append(t.Rebound)
                  .Append(", Explorer tray above Tepi's: ").Append(t.Covered)
                  .Append(", re-add requests sent: ").Append(t.Broadcasts).Append('\n');
                var plan = isle.TrayPlan();
                int pinned = 0, hidden = 0;
                foreach (var e in plan) { if (e.Value == 'p') pinned++; else if (e.Value == 'h') hidden++; }
                sb.Append("Tray arrangement: ").Append(pinned).Append(" pinned, ").Append(hidden).Append(" hidden from bar, ").Append(plan.Count).Append(" saved\n");
                var missing = Unheard(all);
                sb.Append("Windows tray entries: ").Append(missing.Key)
                  .Append(" (read ").Append(TrayPromo.ReadMs.ToString("0.0", CultureInfo.InvariantCulture)).Append(" ms)\n");
                sb.Append("Running apps with a Windows tray entry but no icon sent to Tepi: ").Append(Names(missing.Value)).Append('\n');
            }

            // Apps whose icons may predate ours
            static KeyValuePair<int, List<string>> Unheard(List<TrayIcon> have)
            {
                var exes = TrayPromo.Exes();
                var known = new HashSet<string>(exes, StringComparer.OrdinalIgnoreCase);
                var got = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var ic in have) if (ic.Exe.Length > 0) got.Add(ic.Exe);
                var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
                Process me = Process.GetCurrentProcess();
                int self = me.Id, session = me.SessionId;
                me.Dispose();
                foreach (var p in Process.GetProcesses())
                {
                    try
                    {
                        if (p.Id == self || p.SessionId != session) continue;
                        string path = ShellApp.ProcessPath(p.Id);
                        if (path.Length == 0 || !known.Contains(path) || got.Contains(path)) continue;
                        string name = Path.GetFileName(path);
                        if (!string.Equals(name, "explorer.exe", StringComparison.OrdinalIgnoreCase)) names.Add(name);
                    }
                    catch (Exception) { }
                    finally { p.Dispose(); }
                }
                return new KeyValuePair<int, List<string>>(exes.Count, new List<string>(names));
            }

            // Repeats folded as "name x3"
            static string Names(List<string> list)
            {
                if (list.Count == 0) return "none";
                var order = new List<string>();
                var count = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (var s in list)
                {
                    int n;
                    if (!count.TryGetValue(s, out n)) order.Add(s);
                    count[s] = n + 1;
                }
                var parts = new List<string>();
                for (int i = 0; i < order.Count && i < DiagNames; i++) parts.Add(count[order[i]] > 1 ? order[i] + " x" + count[order[i]] : order[i]);
                string text = string.Join(", ", parts.ToArray());
                return order.Count > DiagNames ? text + ", +" + (order.Count - DiagNames) : text;
            }
        }
    }
}
