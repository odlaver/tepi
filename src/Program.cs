using System;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Forms;

namespace Tepi
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            try { return Route(args); }
            finally { DiskQueue.Close(); }
        }

        static int Route(string[] args)
        {
            // Agent hook bridge: no window, no mutex
            if (args.Length > 0 && args[0] == "--relay") return Relay.Run(args);
            if (args.Length > 0 && args[0] == "--notify") return NotifyCommand.Run(args);
            if (args.Length > 0 && args[0] == "--run") return RunCommand.Run(args);
            if (args.Length > 0 && args[0] == "--activity") return ScriptCommand.Activity(args);
            if (args.Length > 0 && args[0] == "--item") return ScriptCommand.Item(args);
            if (args.Length > 0 && args[0] == "--mcp") return McpStdio.Run(args);
            if (args.Length > 0 && args[0] == "--statusline") return StatusLine.Run(args);
            if (args.Length > 0 && args[0] == "--restore") return RestoreDesk();
            return RunIsland();
        }

        // Taskbar back after Tepi stopped without giving it back
        [MethodImpl(MethodImplOptions.NoInlining)]
        static int RestoreDesk()
        {
            var s = new Settings();
            Lang.English = s.Get("lang", "id") == "en";
            Taskbar.Restore(s);
            Taskbar.ShowAll();
            System.Windows.Forms.MessageBox.Show(Lang.T("Taskbar Windows sudah dikembalikan."), "Tepi");
            return 0;
        }

        // Multi-core JIT from the last run's profile
        static void StartJitProfile()
        {
            try
            {
                string dir = System.IO.Path.Combine(Settings.Dir, "jit");
                System.IO.Directory.CreateDirectory(dir);
                System.Runtime.ProfileOptimization.SetProfileRoot(dir);
                System.Runtime.ProfileOptimization.StartProfile("tepi.jit");
            }
            catch (Exception ex) { Log.Write("jit profile: " + ex.Message); }
        }

        // Old copy may still be closing after an update
        static bool Take(Mutex m)
        {
            try { return m.WaitOne(20000); }
            catch (AbandonedMutexException) { return true; }
        }

        // Relay path never loads WinForms
        [MethodImpl(MethodImplOptions.NoInlining)]
        static int RunIsland()
        {
            // After an update: wait for the old copy to quit
            int old = 0;
            bool after = Environment.GetCommandLineArgs().Length > 2 && Environment.GetCommandLineArgs()[1] == "--after" && int.TryParse(Environment.GetCommandLineArgs()[2], out old);
            if (after)
            {
                try { using (var prev = System.Diagnostics.Process.GetProcessById(old)) prev.WaitForExit(15000); }
                catch (ArgumentException) { }
            }
            bool created;
            using (var mutex = new Mutex(true, Settings.MutexName, out created))
            {
                if (!created && !(after && Take(mutex))) return 0;
                StartJitProfile();
                // Full collections must not block a frame
                System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency;
                try { Native.SetProcessDpiAwarenessContext(new IntPtr(-4)); }
                catch (EntryPointNotFoundException) { }
                Application.ThreadException += (s, e) => Log.Write("ui: " + e.Exception);
                AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                {
                    // Process is dying: write at once
                    DiskQueue.Close();
                    Log.Write("fatal: " + e.ExceptionObject);
                    // Never leave the user without a taskbar
                    try { Taskbar.Restore(new Settings()); } catch (Exception) { }
                    try { WinFly.ReleaseNative(); } catch (Exception) { }
                };
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                // Opt in to .NET 4.8 accessibility, for screen reader notifications
                AppContext.SetSwitch("Switch.UseLegacyAccessibilityFeatures", false);
                AppContext.SetSwitch("Switch.UseLegacyAccessibilityFeatures.2", false);
                AppContext.SetSwitch("Switch.UseLegacyAccessibilityFeatures.3", false);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new Island());
                // Saved before the mutex goes
                DiskQueue.Flush();
            }
            if (!Environment.HasShutdownStarted) Taskbar.LastLook();
            return 0;
        }
    }
}
