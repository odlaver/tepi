using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

namespace Tepi
{
    // Opens things through Explorer, so they are not child processes of Tepi
    // and Task Manager does not group their memory under it
    static partial class ShellApp
    {
        public static void Open(string file, string args = null, string verb = null)
        {
            string dir = !IsAppsFolder(file) && File.Exists(file) ? Path.GetDirectoryName(file) : "";
            // Tepi never takes focus, so pass ours on: the new window opens in front
            AllowSetForegroundWindow(-1);
            if (string.Equals(verb, "runas", StringComparison.OrdinalIgnoreCase))
            {
                // Explorer's elevated ShellExecute can wait on the UAC prompt.
                // Keep that wait off Tepi's UI thread so the Dock and island stay responsive.
                var thread = new Thread(delegate ()
                {
                    try { OpenCore(file, args, dir, verb); }
                    catch (Win32Exception ex)
                    {
                        // 1223: the UAC prompt was cancelled
                        if (ex.NativeErrorCode != 1223) Log.Write("elevated open " + file + ": " + ex.Message);
                    }
                    catch (Exception ex) { Log.Write("elevated open " + file + ": " + ex.Message); }
                }) { IsBackground = true, Name = "Tepi elevated launch" };
                try
                {
                    thread.SetApartmentState(ApartmentState.STA);
                    thread.Start();
                }
                catch (Exception ex) { Log.Write("elevated open " + file + ": " + ex.Message); }
                return;
            }
            OpenCore(file, args, dir, verb);
        }

        static void OpenCore(string file, string args, string dir, string verb)
        {
            try
            {
                object shell = ExplorerShell();
                shell.GetType().InvokeMember("ShellExecute", BindingFlags.InvokeMethod, null, shell,
                    new object[] { file, args ?? "", dir, verb ?? "", 1 });
            }
            catch (Exception ex)
            {
                // Explorer is restarting or absent: start it ourselves
                Log.Write("open via explorer " + file + ": " + ex.Message);
                var psi = new ProcessStartInfo(file, args ?? "") { UseShellExecute = true, WorkingDirectory = dir };
                if (verb != null) psi.Verb = verb;
                Process.Start(psi);
            }
        }

        // Shell.Application as it lives inside the desktop's Explorer process.
        // Creating it with new would run it inside Tepi instead.
        static object ExplorerShell()
        {
            Type windowsType = Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39"));
            object windows = Activator.CreateInstance(windowsType);

            // FindWindowSW(CSIDL_DESKTOP, empty, SWC_DESKTOP, out hwnd, SWFO_NEEDDISPATCH)
            var find = new object[] { 0, null, 8, 0, 1 };
            var byRef = new ParameterModifier(5);
            byRef[0] = byRef[1] = byRef[3] = true;
            object desktop = windowsType.InvokeMember("FindWindowSW", BindingFlags.InvokeMethod, null, windows,
                find, new[] { byRef }, null, null);

            Guid topBrowser = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837");
            Guid browserId = typeof(IShellBrowser).GUID;
            object browser;
            ((IComServiceProvider)desktop).QueryService(ref topBrowser, ref browserId, out browser);

            IShellView view;
            ((IShellBrowser)browser).QueryActiveShellView(out view);

            Guid dispatch = new Guid("00020400-0000-0000-C000-000000000046");
            object background;
            view.GetItemObject(0, ref dispatch, out background);

            return background.GetType().InvokeMember("Application", BindingFlags.GetProperty, null, background, null);
        }

        [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IComServiceProvider
        {
            void QueryService(ref Guid service, ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object result);
        }

        // The unused methods only keep the vtable slots in order
        [ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellBrowser
        {
            void GetWindow();
            void ContextSensitiveHelp();
            void InsertMenusSB();
            void SetMenuSB();
            void RemoveMenusSB();
            void SetStatusTextSB();
            void EnableModelessSB();
            void TranslateAcceleratorSB();
            void BrowseObject();
            void GetViewStateStream();
            void GetControlWindow();
            void SendControlMsg();
            void QueryActiveShellView(out IShellView view);
        }

        [ComImport, Guid("000214E3-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellView
        {
            void GetWindow();
            void ContextSensitiveHelp();
            void TranslateAccelerator();
            void EnableModeless();
            void UIActivate();
            void Refresh();
            void CreateViewWindow();
            void DestroyViewWindow();
            void GetCurrentInfo();
            void AddPropertySheetPages();
            void SaveViewState();
            void SelectItem();
            void GetItemObject(uint item, ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object result);
        }
    }
}
