using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Tepi
{
    // Hands focus on before windows go
    static class FocusHome
    {
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
        [DllImport("user32.dll")] static extern bool PeekMessage(out Native.MSG msg, IntPtr h, uint min, uint max, uint remove);
        [DllImport("user32.dll")] static extern IntPtr DispatchMessage(ref Native.MSG msg);
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, int flags);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder sb, int n);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a, uint b, bool attach);
        [DllImport("user32.dll")] static extern bool EnableWindow(IntPtr h, bool on);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("kernel32.dll")] static extern int GetCurrentProcessId();

        const int Owner = 4, Next = 2, RootOwner = 3, ToolOrNoActivate = 0x08000080, FreshMs = 3000;

        // Shell surfaces that come and go
        static readonly string[] Shell = { "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow", "XamlExplorerHostIslandWindow_WASDK", "ForegroundStaging", "MultitaskingViewFrame", TrayPopup, "NotifyIconOverflowWindow" };
        // Explorer's popup for hidden tray icons
        const string TrayPopup = "TopLevelWindowForOverflowXamlIsland";
        public const string Label = "Xaml_WindowedPopupClass";

        // Last real window in front
        static volatile IntPtr last;
        public static IntPtr Last { get { return last; } }

        public static void Note(IntPtr h) { if (h != IntPtr.Zero && !Passing(h)) last = h; }

        public static void Forget() { last = IntPtr.Zero; }

        // Window to return to later
        public static IntPtr Now()
        {
            IntPtr fg = GetForegroundWindow();
            if (fg != IntPtr.Zero && !Passing(fg)) return fg;
            if (last != IntPtr.Zero) return last;
            // Nothing noted: the app window behind
            IntPtr under = fg != IntPtr.Zero ? Under(fg) : IntPtr.Zero;
            return under != IntPtr.Zero ? under : GetShellWindow();
        }

        // The bare desktop, whichever window shows it
        public static bool IsShell(IntPtr h)
        {
            if (h == IntPtr.Zero) return false;
            if (h == GetShellWindow()) return true;
            string cls = ClassOf(h);
            return cls == "Progman" || cls == "WorkerW";
        }

        static string ClassOf(IntPtr h)
        {
            var c = new StringBuilder(64);
            GetClassName(h, c, 64);
            return c.ToString();
        }

        // Tepi's cards and focus holders
        static bool Card(IntPtr h) { return Own(h) && (Native.GetWindowLong(h, -20) & ToolOrNoActivate) != 0; }

        static bool Own(IntPtr h)
        {
            int pid;
            GetWindowThreadProcessId(h, out pid);
            return pid == GetCurrentProcessId();
        }

        // Cards and shell surfaces, never returned to
        static bool Passing(IntPtr h) { return Own(h) ? Card(h) : Array.IndexOf(Shell, ClassOf(h)) >= 0; }

        public static bool Usable(IntPtr h)
        {
            return h != IntPtr.Zero && IsWindow(h) && IsWindowVisible(h) && !IsIconic(h) && DeskPlace.Shown(h) && !DeskPlace.Strayed(h);
        }

        // The remembered window, else the desktop
        public static IntPtr Pick(IntPtr back) { return Usable(back) ? back : GetShellWindow(); }

        // It, or its dialog, is in front
        static bool Holds(IntPtr h)
        {
            IntPtr fg = GetForegroundWindow();
            return h != IntPtr.Zero && fg != IntPtr.Zero && (fg == h || GetAncestor(fg, RootOwner) == h);
        }

        // No-op once focus moved on
        public static void Leave(IntPtr leaving, IntPtr back)
        {
            if (!Holds(leaving)) return;
            // Windows gives it to a visible owner
            IntPtr owner = GetWindow(leaving, Owner);
            if (Usable(owner) && !Passing(owner)) return;
            Put(Pick(back == leaving ? IntPtr.Zero : back), leaving);
        }

        static void Put(IntPtr h, IntPtr leaving)
        {
            if (h == IntPtr.Zero || SetForegroundWindow(h)) return;
            // Another app came forward: leave it there
            if (!Holds(leaving)) return;
            // Foreground lock: join the front window's input
            int pid;
            uint mine = GetCurrentThreadId(), theirs = GetWindowThreadProcessId(GetForegroundWindow(), out pid);
            if (theirs == 0 || theirs == mine || !AttachThreadInput(mine, theirs, true)) return;
            SetForegroundWindow(h);
            AttachThreadInput(mine, theirs, false);
        }

        // Destroyed while still active, Windows picks a stray window
        public static void Drop(NativeWindow w)
        {
            Native.MSG m;
            for (int i = 0; i < 15 && GetActiveWindow() == w.Handle; i++)
            {
                while (PeekMessage(out m, IntPtr.Zero, 0, 0, 1)) DispatchMessage(ref m);
                System.Threading.Thread.Sleep(5);
            }
            w.DestroyHandle();
        }

        // Icons added again while the popup is closed focus it
        public static bool Astray(IntPtr h)
        {
            if (h == IntPtr.Zero || IsWindowVisible(h)) return false;
            string cls = ClassOf(h);
            return cls == TrayPopup || cls == "NotifyIconOverflowWindow";
        }

        // Its icon label, left over an empty corner
        public static bool StrayLabel(IntPtr h) { return ClassOf(h) == Label && Astray(GetWindow(h, Owner)); }

        // Hidden popup in front: typing goes back
        public static bool Reclaim()
        {
            IntPtr fg = GetForegroundWindow();
            if (!Astray(fg)) return false;
            Put(Pick(last != IntPtr.Zero ? last : Under(fg)), fg);
            return true;
        }

        // First window behind h on this desktop
        public static IntPtr Under(IntPtr h)
        {
            int n = 0;
            for (IntPtr w = GetWindow(h, Next); w != IntPtr.Zero && n < 2000; w = GetWindow(w, Next), n++)
            {
                if (!IsWindowVisible(w) || (Native.GetWindowLong(w, -20) & ToolOrNoActivate) != 0 || GetWindowTextLength(w) == 0) continue;
                if (!Passing(w) && Usable(w)) return w;
            }
            return IntPtr.Zero;
        }

        // System dialog, focus handed on after
        public static DialogResult Ask(CommonDialog d, Form owner)
        {
            IntPtr back = Now();
            // The dialog disables and enables it itself
            EventHandler free = delegate { if (owner != null) EnableWindow(owner.Handle, true); };
            Application.EnterThreadModal += free;
            try { return d.ShowDialog(owner); }
            finally
            {
                Application.EnterThreadModal -= free;
                IntPtr fg = GetForegroundWindow();
                if (Card(fg)) Leave(fg, back);
            }
        }

        // Closing the form returns its focus
        public static void Guard(Form f)
        {
            IntPtr back = IntPtr.Zero;
            int born = 0;
            bool seen = false, stale = false;
            f.HandleCreated += delegate
            {
                if (f.RecreatingHandle) return;
                back = Now();
                born = Environment.TickCount;
            };
            // Visited again later: z-order knows better
            f.Activated += delegate
            {
                if (seen || Environment.TickCount - born > FreshMs) stale = true;
                seen = true;
            };
            f.FormClosed += delegate
            {
                if (f.IsHandleCreated) Leave(f.Handle, stale ? Under(f.Handle) : back);
            };
        }
    }
}
