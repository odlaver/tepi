using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Tepi
{
    // Running apps whose tray icon never arrived
    static class TrayLost
    {
        delegate bool EnumProc(IntPtr h, IntPtr l);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct ProcEntry
        {
            public int Size, Usage, Pid;
            public IntPtr Heap;
            public int Module, Threads, Parent, Base, Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Exe;
        }

        [DllImport("kernel32.dll")] static extern IntPtr CreateToolhelp32Snapshot(int flags, int pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "Process32FirstW")] static extern bool Process32First(IntPtr snap, ref ProcEntry e);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "Process32NextW")] static extern bool Process32Next(IntPtr snap, ref ProcEntry e);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll")] static extern int GetCurrentProcessId();
        [DllImport("kernel32.dll")] static extern bool ProcessIdToSessionId(int pid, out int session);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc f, IntPtr l);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string name);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int value, int size);

        const int Max = 12, YoungSeconds = 15;
        // Hosts run many programs; one match proves nothing
        static readonly HashSet<string> Hosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "explorer.exe", "rundll32.exe", "svchost.exe", "dllhost.exe", "conhost.exe", "cmd.exe", "powershell.exe", "pwsh.exe", "wscript.exe", "cscript.exe",
            "mshta.exe", "python.exe", "pythonw.exe", "java.exe", "javaw.exe", "node.exe", "electron.exe", "msedgewebview2.exe", "dotnet.exe",
        };

        // Diagnostics: last search cost
        public static double FindMs;

        sealed class Cand { public string Exe; public int Pid; public bool Windows, Open; }

        // Watcher thread; keeps the objects already shown
        public static List<TrayIcon> Find(HashSet<string> have, List<TrayIcon> was)
        {
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            var list = new List<TrayIcon>();
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var exe in TrayPromo.Exes()) paths.Add(exe);
            paths.ExceptWith(have);
            foreach (var exe in paths) files.Add(FileOf(exe));
            files.ExceptWith(Hosts);
            var byPid = new Dictionary<int, Cand>();
            var byExe = new Dictionary<string, Cand>(StringComparer.OrdinalIgnoreCase);
            foreach (var pid in Running(files))
            {
                string path = ShellApp.ProcessPath(pid);
                if (path.Length == 0 || !paths.Contains(path)) continue;
                Cand c;
                if (!byExe.TryGetValue(path, out c)) byExe[path] = c = new Cand { Exe = path, Pid = pid };
                byPid[pid] = c;
            }
            if (byPid.Count > 0) LookAtWindows(byPid);
            long young = DateTime.UtcNow.AddSeconds(-YoungSeconds).ToFileTimeUtc();
            foreach (var c in byExe.Values)
            {
                if (!c.Windows || c.Open || list.Count >= Max) continue;
                var old = was.Find(x => string.Equals(x.Exe, c.Exe, StringComparison.OrdinalIgnoreCase));
                if (old != null) { old.Pid = c.Pid; list.Add(old); continue; }
                // Still starting: its icon may be coming
                if (TrayMemo.Born(c.Pid) > young) continue;
                var ic = new TrayIcon { Lost = true, Exe = c.Exe, Pid = c.Pid, Tip = Lang.F("Bukan ikon asli: {0}", AppWatch.ExeName(c.Exe)) };
                ic.Own = TrayPromo.ShotOf(c.Exe) ?? ShellApp.Icon(c.Exe, 32);
                if (ic.Own != null) list.Add(ic);
            }
            list.Sort((a, b) => string.Compare(a.Tip, b.Tip, StringComparison.CurrentCultureIgnoreCase));
            FindMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            return list;
        }

        static string FileOf(string path) { return path.Substring(path.LastIndexOf('\\') + 1); }

        // Pids in this session with one of these names
        static List<int> Running(HashSet<string> files)
        {
            var list = new List<int>();
            int self = GetCurrentProcessId(), mine, other;
            ProcessIdToSessionId(self, out mine);
            IntPtr snap = CreateToolhelp32Snapshot(2, 0);
            if (snap == IntPtr.Zero || snap == new IntPtr(-1)) return list;
            try
            {
                var e = new ProcEntry { Size = Marshal.SizeOf(typeof(ProcEntry)) };
                for (bool ok = Process32First(snap, ref e); ok; ok = Process32Next(snap, ref e))
                    if (files.Contains(e.Exe) && e.Pid != self && ProcessIdToSessionId(e.Pid, out other) && other == mine) list.Add(e.Pid);
            }
            finally { CloseHandle(snap); }
            return list;
        }

        static void LookAtWindows(Dictionary<int, Cand> byPid)
        {
            var sb = new StringBuilder(64);
            Action<IntPtr> look = h =>
            {
                int pid;
                Cand c;
                GetWindowThreadProcessId(h, out pid);
                if (!byPid.TryGetValue(pid, out c)) return;
                sb.Length = 0;
                Native.GetClassName(h, sb, 64);
                string cls = sb.ToString();
                // Every process may own these
                if (cls == "PseudoConsoleWindow" || cls == "ConsoleWindowClass" || cls == "IME" || cls == "MSCTFIME UI") return;
                c.Windows = true;
                if (!c.Open && IsAppWindow(h)) c.Open = true;
            };
            EnumWindows(delegate (IntPtr h, IntPtr l) { look(h); return true; }, IntPtr.Zero);
            // Message-only windows, bounded: the list can change underfoot
            IntPtr last = IntPtr.Zero;
            for (int i = 0; i < 4000; i++)
            {
                last = FindWindowEx(new IntPtr(-3), last, null, null);
                if (last == IntPtr.Zero) break;
                look(last);
            }
        }

        // A window the taskbar would show
        static bool IsAppWindow(IntPtr h)
        {
            if (!IsWindowVisible(h) || GetWindowTextLength(h) == 0) return false;
            int ex = Native.GetWindowLong(h, -20), cloaked;
            if ((ex & 0x40000) == 0 && ((ex & 0x8000080) != 0 || GetWindow(h, 4) != IntPtr.Zero)) return false;
            return DwmGetWindowAttribute(h, 14, out cloaked, 4) != 0 || cloaked == 0;
        }

        // Its window comes forward, else it starts again
        public static void Open(string exe, int pid)
        {
            IntPtr front = IntPtr.Zero;
            var checkedPids = new Dictionary<int, bool>();
            EnumWindows(delegate (IntPtr h, IntPtr l)
            {
                if (!IsAppWindow(h)) return true;
                int owner;
                bool ours;
                GetWindowThreadProcessId(h, out owner);
                if (!checkedPids.TryGetValue(owner, out ours)) checkedPids[owner] = ours = string.Equals(ShellApp.ProcessPath(owner), exe, StringComparison.OrdinalIgnoreCase);
                if (ours) front = h;
                return !ours;
            }, IntPtr.Zero);
            if (front != IntPtr.Zero) { ShellApp.Activate(front); return; }
            // Packaged apps start by id, not by exe
            string id = string.Equals(ShellApp.ProcessPath(pid), exe, StringComparison.OrdinalIgnoreCase) ? ShellApp.ProcessAppId(pid) : "";
            if (id.IndexOf('!') > 0) ShellApp.Launch(ShellApp.AppsFolderOf(id), false);
            else if (File.Exists(exe)) ShellApp.Launch(exe, false);
        }
    }

    partial class Island
    {
        const int TrayHideMax = 32;

        // Stand-ins the user turned away, by exe
        bool TrayLostHidden(string exe)
        {
            string raw = settings.Get("dockbar.trayhide", "");
            return raw.Length > 0 && Array.IndexOf(raw.Split('|'), exe.ToLowerInvariant()) >= 0;
        }

        void HideTrayLost(string exe)
        {
            var list = new List<string>(settings.Get("dockbar.trayhide", "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries));
            string key = exe.ToLowerInvariant();
            if (list.Contains(key)) return;
            if (list.Count >= TrayHideMax) list.RemoveAt(0);
            list.Add(key);
            settings.Set("dockbar.trayhide", string.Join("|", list.ToArray()));
            settings.Save();
            if (dockWin != null) dockWin.TrayPlanChanged();
        }

        partial class DockWindow
        {
            // UI thread: also tells the watcher
            bool WantLost()
            {
                bool on = S.GetBool("dockbar.traylost", true);
                if (tray != null) tray.WantLost = on;
                return on;
            }

            bool LostHidden(TrayIcon ic) { return isle.TrayLostHidden(ic.Exe); }

            // Click on an icon Tepi cannot reach
            void TrayPoked(TrayIcon ic, bool menu)
            {
                if (menu) LostMenu(ic);
                else if (!ic.Claimed) TrayLost.Open(ic.Exe, ic.Pid);
            }

            void LostMenu(TrayIcon ic)
            {
                var m = new ContextMenuStrip();
                m.Items.Add(new ToolStripLabel(AppWatch.ExeName(ic.Exe)));
                m.Items.Add(new ToolStripLabel(Lang.T("Ikon tray aslinya tidak diterima Tepi")));
                m.Items.Add(new ToolStripSeparator());
                if (!ic.Claimed) m.Items.Add(Lang.T("Buka"), null, delegate { TrayLost.Open(ic.Exe, ic.Pid); });
                if (ic.Lost) m.Items.Add(Lang.T("Jangan tampilkan di kisi"), null, delegate { isle.HideTrayLost(ic.Exe); });
                MenuLook.Apply(m);
                m.Closed += delegate { m.BeginInvoke(new Action(m.Dispose)); };
                MenuGuard.Watch(m);
                m.Show(Cursor.Position);
            }
        }
    }
}
