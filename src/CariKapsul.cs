using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Tepi
{
    // Capsule results beyond apps, files and pages
    partial class Island
    {
        const int KindCmd = 1, KindWin = 2, KindRun = 3, KindRow = 4, KindClip = 5;

        sealed partial class AppEntry
        {
            public int Kind;
            public char Glyph;
            public IntPtr Win;
            public string Args = "";
            public object Data;
        }

        sealed partial class DockWindow
        {
            public List<DockApp> AppList { get { return apps; } }
        }

        // Open a row's page, highlighted
        void OpenPrefsRow(string section, string title)
        {
            OpenPrefs(section);
            var w = prefs;
            BeginInvoke(new Action(delegate { if (w != null && !w.IsDisposed) w.Spot(title); }));
        }

        partial class PrefsWindow
        {
            internal sealed class RowInfo { public string Title, Detail, Section, Page; public char Glyph; }

            // Guide page: status checks, not settings
            static readonly string[] Unindexed = { "siap", "mulai" };

            // Pages and sub pages, built once
            static List<string> harvestPages;
            static List<string> HarvestPages { get { return harvestPages ?? (harvestPages = SearchPages()); } }

            internal static int SectionCount { get { return HarvestPages.Count; } }

            // Hidden window that only builds rows
            internal static PrefsWindow Harvester(Island island)
            {
                var w = new PrefsWindow(island);
                w.building = true;
                return w;
            }

            // One page's row text
            internal void HarvestSection(int at, List<RowInfo> found, HashSet<string> seen)
            {
                string id = HarvestPages[at];
                if (Array.IndexOf(Unindexed, id) >= 0) return;
                var rows = new List<KitRow>();
                try { Build(id, rows, false); }
                catch (Exception ex) { Log.Write("cari rows " + id + ": " + ex.Message); }
                string page = PlaceName(id);
                foreach (var r in rows)
                {
                    if (r.Title.Length > 0 && seen.Add(id + "|" + r.Title))
                        found.Add(new RowInfo { Title = r.Title, Detail = r.Detail, Section = id, Page = page, Glyph = r.Glyph });
                    r.Dispose();
                }
            }

            internal static List<RowInfo> HarvestRows(Island island)
            {
                var found = new List<RowInfo>();
                var seen = new HashSet<string>();
                using (var w = Harvester(island))
                    for (int i = 0; i < SectionCount; i++) w.HarvestSection(i, found, seen);
                return found;
            }

            KitRow spotRow;
            Timer spotFade;

            // Scroll to a row and tint it briefly
            public void Spot(string title)
            {
                KitRow row = null;
                foreach (Control g in content.Controls)
                    foreach (Control c in g.Controls)
                    {
                        var r = c as KitRow;
                        if (r != null && r.Title == title && row == null) row = r;
                    }
                if (row == null) { if (Unfold(title)) Spot(title); return; }
                content.ScrollControlIntoView(row.Parent);
                content.ScrollControlIntoView(row);
                if (spotRow != null && !spotRow.IsDisposed) spotRow.BackColor = Color.Transparent;
                spotRow = row;
                row.BackColor = Ink.Mix(KitInk.Group, KitInk.Accent, 0.2f);
                if (row.Field != null && row.Field.CanFocus) row.Field.Focus();
                if (spotFade == null)
                {
                    spotFade = new Timer { Interval = 1800 };
                    spotFade.Tick += delegate
                    {
                        spotFade.Stop();
                        if (spotRow != null && !spotRow.IsDisposed) spotRow.BackColor = Color.Transparent;
                        spotRow = null;
                    };
                    FormClosed += delegate { spotFade.Dispose(); };
                }
                spotFade.Stop();
                spotFade.Start();
            }
        }

        sealed partial class StartCard
        {
            AppEntry cmd, run;
            bool runTop;
            readonly List<AppEntry> winHits = new List<AppEntry>(), rowHits = new List<AppEntry>(), clipHits = new List<AppEntry>();
            readonly Dictionary<IntPtr, AppEntry> winSeen = new Dictionary<IntPtr, AppEntry>();
            readonly Dictionary<int, AppEntry> clipSeen = new Dictionary<int, AppEntry>();
            // Off: the capsule as in 2.6.4
            bool more;
            IntPtr pasteTo;
            const int ClipRows = 3;

            [DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")] static extern uint WindowPid(IntPtr h, out uint pid);
            const int MoreFloor = AppMatch.Inside - 50;

            // Built on first open, kept per language
            static List<AppEntry> rowIndex;
            static int rowGen;

            // PATH and App Paths, read in background
            static volatile Dictionary<string, string> runIndex;
            static DateTime runIndexUtc = DateTime.MinValue;
            static int runIndexing;
            static volatile bool warmed;
            static readonly string[] RunExts = { ".exe", ".com", ".bat", ".cmd", ".msc", ".cpl" };
            const int RunCap = 6000;

            // Text clips containing the query
            void ClipHits(string q)
            {
                if (!isle.ClipsOn || q.Length < 2) return;
                if (clipSeen.Count > 100) clipSeen.Clear();
                foreach (var c in isle.clips)
                {
                    if (clipHits.Count >= ClipRows) break;
                    if (c.Kind != ClipKind.Text || c.Text.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    AppEntry e;
                    if (!clipSeen.TryGetValue(c.Id, out e) || e.Data != c)
                    {
                        e = new AppEntry { Name = ClipTitle(c), Kind = KindClip, Glyph = '\uE8C8', Data = c, Asked = true };
                        clipSeen[c.Id] = e;
                    }
                    e.Sub = ClipMeta(c);
                    clipHits.Add(e);
                }
            }

            // Paste target; desktop and own windows copy
            static IntPtr PasteTarget()
            {
                IntPtr h = GetAncestor(GetForegroundWindow(), 3);
                uint pid;
                if (h == IntPtr.Zero || WindowPid(h, out pid) == 0 || pid == (uint)System.Diagnostics.Process.GetCurrentProcess().Id || FocusHome.IsShell(h)) return IntPtr.Zero;
                return h;
            }

            // Switched off: indexes go
            public static void DropMore()
            {
                rowIndex = null;
                runIndex = null;
            }

            // Warm parsers and PATH index
            void PrimeMore()
            {
                more = isle.settings.GetBool("search.more", false);
                if (!more) return;
                pasteTo = PasteTarget();
                bool stale = runIndex == null || (DateTime.UtcNow - runIndexUtc).TotalMinutes > 10;
                if ((!stale && warmed) || System.Threading.Interlocked.CompareExchange(ref runIndexing, 1, 0) != 0) return;
                Background(delegate
                {
                    try
                    {
                        // Compile regexes before the first keystroke
                        if (!warmed) foreach (var t in new[] { "1+1", "5 km ke mil", "timer 5 menit", "dock di kiri", "ingetin minum jam 4", "nyalakan wifi" }) isle.PlanOffline(t, true);
                        warmed = true;
                        if (stale) { runIndex = BuildRunIndex(); runIndexUtc = DateTime.UtcNow; }
                    }
                    finally { runIndexing = 0; }
                    Post(delegate { if (!IsDisposed && Searching) Refilter(); });
                });
            }

            static Dictionary<string, string> BuildRunIndex()
            {
                var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var exe in new[] { Registry.CurrentUser, Registry.LocalMachine })
                    try
                    {
                        using (var k = exe.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths"))
                            if (k != null)
                                foreach (var name in k.GetSubKeyNames())
                                {
                                    if (!name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || d.Count >= RunCap) continue;
                                    using (var sub = k.OpenSubKey(name))
                                    {
                                        string v = sub == null ? null : sub.GetValue("") as string;
                                        if (string.IsNullOrEmpty(v)) continue;
                                        v = Environment.ExpandEnvironmentVariables(v.Trim().Trim('"'));
                                        string bare = name.Substring(0, name.Length - 4);
                                        if (!d.ContainsKey(bare)) { d[bare] = v; d[name] = v; }
                                    }
                                }
                    }
                    catch (Exception) { }
                foreach (var raw in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
                {
                    string dir = raw.Trim().Trim('"');
                    if (dir.Length < 3 || !LocalPath(dir) || !Directory.Exists(dir)) continue;
                    try
                    {
                        foreach (var f in Directory.EnumerateFiles(dir))
                        {
                            if (d.Count >= RunCap) break;
                            if (Array.IndexOf(RunExts, Path.GetExtension(f).ToLowerInvariant()) < 0) continue;
                            string name = Path.GetFileName(f), bare = Path.GetFileNameWithoutExtension(f);
                            if (!d.ContainsKey(name)) d[name] = f;
                            if (!d.ContainsKey(bare)) d[bare] = f;
                        }
                    }
                    catch (Exception) { }
                }
                return d;
            }

            static bool harvesting;

            // One page per message-loop turn
            void PrimeRows()
            {
                if (!more || (rowIndex != null && rowGen == Lang.Gen) || harvesting) return;
                harvesting = true;
                var w = PrefsWindow.Harvester(isle);
                var found = new List<PrefsWindow.RowInfo>();
                var seen = new HashSet<string>();
                int at = 0;
                Action step = null;
                step = delegate
                {
                    try { w.HarvestSection(at++, found, seen); }
                    catch (Exception ex) { Log.Write("cari rows: " + ex.Message); }
                    if (at < PrefsWindow.SectionCount) { isle.BeginInvoke(step); return; }
                    w.Dispose();
                    harvesting = false;
                    IndexRows(found);
                };
                isle.BeginInvoke(step);
            }

            void IndexRows(List<PrefsWindow.RowInfo> found)
            {
                var list = new List<AppEntry>();
                foreach (var r in found)
                {
                    string words = Regex.Replace(r.Detail ?? "", @"[^\p{L}\p{Nd}]+", " ");
                    list.Add(new AppEntry
                    {
                        Name = r.Title, Sub = Lang.F("Pengaturan Tepi › {0}", r.Page), Kind = KindRow, Data = r.Section, Asked = true,
                        Glyph = r.Glyph < ' ' ? '\uE713' : r.Glyph,
                        Key = AppMatch.Prepare(r.Title, words, false),
                    });
                }
                rowIndex = list;
                rowGen = Lang.Gen;
                if (!IsDisposed && Searching) Refilter();
            }

            // Parse only: nothing runs while typing
            void FindMore()
            {
                cmd = run = null;
                runTop = false;
                winHits.Clear();
                rowHits.Clear();
                clipHits.Clear();
                string q = query.Trim();
                if (q.Length == 0 || !more) return;
                if (filter == 0)
                {
                    OfflinePlan plan = null;
                    try { plan = isle.PlanOffline(q, true); }
                    catch (Exception ex) { Log.Write("cari plan: " + ex.Message); }
                    if (plan != null)
                        cmd = new AppEntry { Name = plan.Title, Sub = plan.Answer != null ? Lang.T("Enter menyalin hasil") : Lang.T("Enter menjalankan"), Kind = KindCmd, Glyph = plan.Glyph, Data = plan, Asked = true };
                    FindWindows();
                    FindRun(q);
                    ClipHits(q);
                }
                if ((filter == 0 || filter == 3) && rowIndex != null && rowGen == Lang.Gen)
                {
                    foreach (var e in rowIndex)
                    {
                        int s = AppMatch.Score(mq, e.Key);
                        if (s < MoreFloor) continue;
                        e.Score = s;
                        rowHits.Add(e);
                    }
                    rowHits.Sort(ByScore);
                }
            }

            // The Dock's own window list
            void FindWindows()
            {
                var apps = dock.AppList;
                if (apps == null) return;
                if (winSeen.Count > 200) winSeen.Clear();
                var taken = new HashSet<IntPtr>();
                foreach (var a in apps)
                    foreach (var w in a.Wins)
                    {
                        if (w.Title.Length == 0 || !taken.Add(w.H)) continue;
                        AppEntry e;
                        if (!winSeen.TryGetValue(w.H, out e) || e.Name != w.Title || (string)e.Data != w.Desk)
                        {
                            string app = a.Name.Length > 0 ? a.Name : Path.GetFileNameWithoutExtension(w.Exe);
                            e = new AppEntry { Name = w.Title, Sub = w.Desk != null ? app + " · " + w.Desk : app, Data = w.Desk, Target = a.Target.Length > 0 ? a.Target : w.Exe, Kind = KindWin, Win = w.H };
                            e.Asked = e.Target.Length == 0;
                            e.Glyph = '\uE737';
                            e.Key = AppMatch.Prepare(w.Title, app, false);
                            winSeen[w.H] = e;
                        }
                        int s = AppMatch.Score(mq, e.Key);
                        if (s < MoreFloor) continue;
                        e.Score = s;
                        winHits.Add(e);
                    }
                winHits.Sort(ByScore);
            }

            void FindRun(string q)
            {
                string file, args;
                bool top;
                if (!RunTarget(q, out file, out args, out top)) return;
                bool uri = file.IndexOf(':') > 1;
                bool dir = !uri && Directory.Exists(file);
                run = new AppEntry { Name = q, Kind = KindRun, Data = file, Args = args, Target = uri ? "" : file, Asked = uri };
                run.Sub = uri ? Lang.T("Alamat Windows") : dir ? Lang.T("Folder") : file;
                run.Glyph = uri ? (file.StartsWith("ms-settings:", StringComparison.OrdinalIgnoreCase) ? '\uE713' : '\uE8B7') : '\uE756';
                runTop = top;
            }

            // Win+R targets: path, URI, PATH program
            static bool RunTarget(string q, out string file, out string args, out bool top)
            {
                file = args = "";
                top = false;
                if (Regex.IsMatch(q, @"^(?:shell|ms-settings):[^\s""<>|]*$", RegexOptions.IgnoreCase)) { file = q; top = true; return true; }
                string x = Environment.ExpandEnvironmentVariables(q).Trim(), head = x, tail = "";
                bool quoted = x.StartsWith("\"");
                if (quoted)
                {
                    int end = x.IndexOf('"', 1);
                    if (end < 2) return false;
                    head = x.Substring(1, end - 1);
                    tail = x.Substring(end + 1).Trim();
                }
                if (LocalPath(head))
                {
                    top = true;
                    if (tail.Length > 0 || quoted)
                    {
                        if (!File.Exists(head) && !(tail.Length == 0 && Directory.Exists(head))) return false;
                        file = head;
                        args = tail;
                        return true;
                    }
                    if (File.Exists(head) || Directory.Exists(head)) { file = head; return true; }
                    // "C:\tools\app.exe --flag"
                    for (int sp = head.IndexOf(' '); sp > 0; sp = head.IndexOf(' ', sp + 1))
                        if (File.Exists(head.Substring(0, sp))) { file = head.Substring(0, sp); args = head.Substring(sp + 1).Trim(); return true; }
                    return false;
                }
                if (quoted) return false;
                int space = head.IndexOf(' ');
                string name = space < 0 ? head : head.Substring(0, space);
                if (space > 0) tail = head.Substring(space + 1).Trim();
                if (!Regex.IsMatch(name, @"^[\w.-]{2,64}$")) return false;
                string found = OnPath(name);
                if (found == null) return false;
                file = found;
                args = tail;
                return true;
            }

            // Local drives only; network paths stall
            static bool LocalPath(string s)
            {
                if (s.Length < 3 || !char.IsLetter(s[0]) || s[1] != ':' || (s[2] != '\\' && s[2] != '/')) return false;
                try { return new DriveInfo(s.Substring(0, 1)).DriveType != DriveType.Network; }
                catch (Exception) { return false; }
            }

            // Lookup only; no disk scan here
            static string OnPath(string name)
            {
                var index = runIndex;
                string hit;
                if (index == null || !index.TryGetValue(name, out hit)) return null;
                return File.Exists(hit) ? hit : null;
            }

            // Prefix app match keeps the top
            bool AppWins()
            {
                return best != null && best.Kind == 0 && !best.File && best.Uri.Length == 0 && best.Score >= AppMatch.Prefix - 40;
            }

            float One(int group, string title, AppEntry e, float h, float x, float y, float w)
            {
                labels.Add(new Label { Y = y, Text = title });
                y += SecHead;
                tiles.Add(new Tile { Entry = e, Rect = new RectangleF(x, y, w, h), Row = true, Group = group });
                return y + h + 6;
            }

            // Command, and a typed path, lead
            float MoreTop(float x, float y, float w)
            {
                if (filter != 0) return y;
                if (cmd != null) y = One(0, Lang.T("Perintah"), cmd, BestH, x, y, w);
                if (run != null && runTop) y = One(4, Lang.T("Jalankan"), run, SRow, x, y, w);
                return y;
            }

            float MoreMiddle(float x, float y, float w)
            {
                if (filter != 0) return y;
                y = Rows(4, Lang.T("Jendela terbuka"), winHits, 4, x, y, w);
                y = Rows(4, Lang.T("Clipboard"), clipHits, ClipRows, x, y, w);
                if (run != null && !runTop) y = One(4, Lang.T("Jalankan"), run, SRow, x, y, w);
                return y;
            }

            float MoreRows(float x, float y, float w)
            {
                if (filter != 0 && filter != 3) return y;
                return Rows(4, Lang.T("Pengaturan Tepi"), rowHits, filter == 0 ? 4 : 99, x, y, w);
            }

            int MoreSig(int sig)
            {
                sig = sig * 31 + (cmd == null ? 7 : cmd.Name.GetHashCode());
                sig = sig * 31 + (run == null ? 7 : run.Name.GetHashCode());
                foreach (var list in new[] { winHits, rowHits, clipHits, toolHits })
                    for (int i = 0; i < list.Count && i < 4; i++) sig = sig * 31 + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(list[i]);
                return sig;
            }

            void LaunchMore(AppEntry e, bool admin)
            {
                Done();
                switch (e.Kind)
                {
                    case KindTool:
                        isle.RunAlat((Alat)e.Data, toolTo);
                        break;
                    case KindCmd:
                        var plan = (OfflinePlan)e.Data;
                        if (plan.Answer != null)
                        {
                            try { Clipboard.SetText(plan.Answer); isle.ShowOk(IcoCopy, Lang.F("Disalin: {0}", plan.Answer), "", true); }
                            catch (Exception ex) { Log.Write("cari copy: " + ex.Message); }
                        }
                        else isle.CapsuleRan(plan.Run());
                        break;
                    case KindWin:
                        ShellApp.Activate(e.Win);
                        break;
                    case KindRun:
                        try { ShellApp.Open((string)e.Data, e.Args.Length > 0 ? e.Args : null, admin ? "runas" : null); }
                        catch (Exception ex) { Log.Write("cari run: " + ex.Message); }
                        break;
                    case KindRow:
                        isle.OpenPrefsRow((string)e.Data, e.Name);
                        break;
                    case KindClip:
                        var to = pasteTo;
                        var clip = (ClipItem)e.Data;
                        if (isle.clips.Contains(clip)) isle.PasteClip(clip, to, delegate { if (FocusHome.Usable(to)) ShellApp.Activate(to); });
                        break;
                }
            }
        }
    }
}
