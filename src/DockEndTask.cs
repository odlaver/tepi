using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tepi
{
    partial class Island
    {
        sealed partial class DockWindow
        {
            [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string name);
            [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(int access, bool inherit, int pid);
            [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr h, uint code);
            [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

            // Windows' shell and Tepi: never ended from the Dock
            static readonly string[] ShellExes =
            {
                "tepi.exe", "explorer.exe", "applicationframehost.exe", "dwm.exe", "csrss.exe", "winlogon.exe", "wininit.exe", "lsass.exe", "services.exe", "smss.exe",
                "svchost.exe", "sihost.exe", "ctfmon.exe", "fontdrvhost.exe", "shellexperiencehost.exe", "startmenuexperiencehost.exe", "searchhost.exe",
                "searchapp.exe", "textinputhost.exe", "lockapp.exe", "shellhost.exe", "runtimebroker.exe", "taskhostw.exe",
            };

            // Processes behind the app's windows; empty when it must not end
            public static List<int> EndTaskPids(IEnumerable<IntPtr> wins)
            {
                var pids = new List<int>();
                int self = Process.GetCurrentProcess().Id;
                string selfExe = Path.GetFileName(ShellApp.ProcessPath(self));
                foreach (var h in wins)
                {
                    int pid;
                    GetWindowThreadProcessId(h, out pid);
                    string exe = Path.GetFileName(ShellApp.ProcessPath(pid));
                    // Store apps: the process inside the frame
                    if (string.Equals(exe, "ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        IntPtr core = FindWindowEx(h, IntPtr.Zero, "Windows.UI.Core.CoreWindow", null);
                        pid = 0;
                        if (core != IntPtr.Zero) GetWindowThreadProcessId(core, out pid);
                        exe = Path.GetFileName(ShellApp.ProcessPath(pid));
                    }
                    if (pid == self || string.Equals(exe, selfExe, StringComparison.OrdinalIgnoreCase)) return new List<int>();
                    if (pid <= 4 || exe.Length == 0 || Array.IndexOf(ShellExes, exe.ToLowerInvariant()) >= 0) continue;
                    if (!pids.Contains(pid)) pids.Add(pid);
                }
                return pids;
            }

            // Second click on the item ends the app
            void AddEndTask(ContextMenuStrip m, DockApp a)
            {
                var hs = new List<IntPtr>();
                foreach (var w in a.Wins) hs.Add(w.H);
                var pids = EndTaskPids(hs);
                if (pids.Count == 0) return;
                var item = new ToolStripMenuItem(Lang.T("Akhiri tugas"));
                bool armed = false, end = false;
                m.Items.Add(item);
                m.Closing += (s, e) =>
                {
                    if (e.CloseReason != ToolStripDropDownCloseReason.ItemClicked || !item.Selected) return;
                    if (armed) { end = true; return; }
                    armed = true;
                    e.Cancel = true;
                    item.Text = Lang.T("Klik lagi untuk mengakhiri");
                };
                m.Closed += delegate
                {
                    bool refused = false;
                    if (end) foreach (int pid in pids) refused |= !EndProcess(pid);
                    if (refused) isle.ShowWarn(Ink.IcoLock, Lang.T("Tidak bisa diakhiri"), Lang.T("Aplikasinya berjalan sebagai administrator"), true);
                };
            }

            // False when Windows refuses, as with elevated processes
            static bool EndProcess(int pid)
            {
                IntPtr h = OpenProcess(0x0001, false, pid);
                if (h == IntPtr.Zero)
                {
                    int err = Marshal.GetLastWin32Error();
                    Log.Write("end task " + pid + ": no access, " + err);
                    return err != 5;
                }
                if (!TerminateProcess(h, 1)) Log.Write("end task " + pid + ": refused");
                CloseHandle(h);
                return true;
            }
        }
    }
}
