using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Tepi
{
    partial class Island
    {
        // Shell.Application.WindowSwitcher is a silent no-op
        internal static void OpenTaskView()
        {
            const ushort win = 0x5B, tab = 0x09;
            ShellKeys(new[] { Key(win, '\0', 1), Key(tab, '\0', 0), Key(tab, '\0', 2), Key(win, '\0', 3) });
        }

        // Ctrl+Win+arrow, once per desktop
        internal static void StepDesktop(int by)
        {
            const ushort win = 0x5B, ctrl = 0x11;
            ushort arrow = (ushort)(by < 0 ? 0x25 : 0x27);
            var keys = new List<INPUT> { Key(ctrl, '\0', 0), Key(win, '\0', 1) };
            for (int i = Math.Abs(by); i > 0; i--) { keys.Add(Key(arrow, '\0', 1)); keys.Add(Key(arrow, '\0', 3)); }
            keys.Add(Key(win, '\0', 3));
            keys.Add(Key(ctrl, '\0', 2));
            ShellKeys(keys.ToArray());
        }

        static void ShellKeys(INPUT[] keys)
        {
            // Admin windows block simulated keys
            if (!selfElevated && Elevated(GetForegroundWindow())) Native.SetForegroundWindow(GetShellWindow());
            if (SendInput((uint)keys.Length, keys, Marshal.SizeOf(typeof(INPUT))) != keys.Length)
                Log.Write("shell keys blocked " + Marshal.GetLastWin32Error());
        }
    }
}
