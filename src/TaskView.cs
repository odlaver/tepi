using System;
using System.Runtime.InteropServices;

namespace Tepi
{
    partial class Island
    {
        // Shell.Application.WindowSwitcher is a silent no-op
        internal static void OpenTaskView()
        {
            // Admin windows block simulated keys
            if (!selfElevated && Elevated(GetForegroundWindow())) Native.SetForegroundWindow(GetShellWindow());
            const ushort win = 0x5B, tab = 0x09;
            var keys = new[] { Key(win, '\0', 1), Key(tab, '\0', 0), Key(tab, '\0', 2), Key(win, '\0', 3) };
            if (SendInput((uint)keys.Length, keys, Marshal.SizeOf(typeof(INPUT))) != keys.Length)
                Log.Write("task view: keys blocked " + Marshal.GetLastWin32Error());
        }
    }
}
