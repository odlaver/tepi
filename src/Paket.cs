using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Windows.ApplicationModel;

namespace Tepi
{
    // Microsoft Store package: detection, paths, startup task
    static class Paket
    {
        const string TaskId = "TepiStartup";

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern int GetCurrentPackageFamilyName(ref int length, StringBuilder name);

        static readonly string family = Family();
        public static bool Ada { get { return family != null; } }

        static string Family()
        {
            int n = 256;
            var sb = new StringBuilder(n);
            return GetCurrentPackageFamilyName(ref n, sb) == 0 ? sb.ToString() : null;
        }

        static string Local { get { return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); } }

        // Stable path; the package folder changes per version
        public static string Exe
        {
            get { return Ada ? Path.Combine(Local, @"Microsoft\WindowsApps\Tepi.exe") : System.Reflection.Assembly.GetEntryAssembly().Location; }
        }

        // Keeps data from the GitHub build
        public static string DataDir(string usual)
        {
            if (!Ada) return usual;
            string own = Path.Combine(Local, "Packages", family, "LocalState", "Tepi");
            return !Directory.Exists(own) && Directory.Exists(usual) ? usual : own;
        }

        public static bool Startup
        {
            get
            {
                var state = WinRt.Get(StartupTask.GetAsync(TaskId)).State;
                return state == StartupTaskState.Enabled || state == StartupTaskState.EnabledByPolicy;
            }
            set
            {
                var task = WinRt.Get(StartupTask.GetAsync(TaskId));
                if (!value) { task.Disable(); return; }
                // Off in Task Manager: only the user can undo
                if (WinRt.Get(task.RequestEnableAsync()) == StartupTaskState.DisabledByUser) ShellApp.Open("ms-settings:startupapps");
            }
        }
    }
}
