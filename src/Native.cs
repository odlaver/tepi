using System;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Tepi
{
    static class Native
    {
        public const int WS_POPUP = unchecked((int)0x80000000);
        public const int WS_EX_LAYERED = 0x80000, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x8000000, WS_EX_TOPMOST = 0x8;
        public const int WM_MOUSEACTIVATE = 0x21, MA_NOACTIVATE = 3, WM_POWERBROADCAST = 0x218;
        public const int WM_DISPLAYCHANGE = 0x7E, WM_DPICHANGED = 0x2E0, WM_APP = 0x8000;
        public const int ULW_ALPHA = 2, SW_HIDE = 0, SW_SHOWNOACTIVATE = 4;
        public const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOACTIVATE = 0x10;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X, Y; public POINT(int x, int y) { X = x; Y = y; } }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE { public int CX, CY; public SIZE(int cx, int cy) { CX = cx; CY = cy; } }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MONITORINFO { public int cbSize; public RECT rcMonitor; public RECT rcWork; public uint dwFlags; }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public int biSize, biWidth, biHeight;
            public short biPlanes, biBitCount;
            public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct APPBARDATA
        {
            public int cbSize;
            public IntPtr hWnd;
            public int uCallbackMessage, uEdge;
            public RECT rc;
            public IntPtr lParam;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SYSTEM_POWER_STATUS
        {
            public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag;
            public int BatteryLifeTime, BatteryFullLifeTime;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSG
        {
            public IntPtr hwnd;
            public uint message;
            public IntPtr wParam, lParam;
            public uint time;
            public POINT pt;
        }

        public delegate void WinEventProc(IntPtr hook, uint evt, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
            IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
        [DllImport("kernel32.dll")] public static extern IntPtr GetCurrentThread();
        [DllImport("kernel32.dll")] public static extern bool GetThreadTimes(IntPtr thread, out long creation, out long exit, out long kernel, out long user);
        [DllImport("kernel32.dll")] public static extern bool GetProcessTimes(IntPtr process, out long creation, out long exit, out long kernel, out long user);

        // Calling thread CPU time, 100 ns units
        public static long ThreadCpu()
        {
            long c, e, k, u;
            return GetThreadTimes(GetCurrentThread(), out c, out e, out k, out u) ? k + u : 0;
        }

        public static long ProcessCpu()
        {
            long c, e, k, u;
            return GetProcessTimes(GetCurrentProcess(), out c, out e, out k, out u) ? k + u : 0;
        }
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hwnd, int cmd);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
        [DllImport("user32.dll")] public static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr hwnd, StringBuilder name, int max);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")] public static extern bool PeekMessage(out MSG msg, IntPtr hwnd, uint min, uint max, uint remove);
        [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr module, WinEventProc proc, uint pid, uint tid, uint flags);
        [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr hook);
        [DllImport("user32.dll")] public static extern IntPtr RegisterPowerSettingNotification(IntPtr recipient, ref Guid setting, int flags);
        [DllImport("user32.dll")] public static extern bool UnregisterPowerSettingNotification(IntPtr handle);
        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr icon);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, string lParam);
        [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);

        // Control.DeviceDpi stays 96 without an app.config
        public static float ScaleOf(IntPtr hwnd)
        {
            try { uint d = GetDpiForWindow(hwnd); return d == 0 ? 1 : d / 96f; }
            catch (EntryPointNotFoundException) { return 1; }
        }
        [DllImport("shell32.dll")] public static extern IntPtr SHAppBarMessage(int msg, ref APPBARDATA data);
        [DllImport("shell32.dll")] public static extern int SHQueryUserNotificationState(out int state);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFOHEADER bmi, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("dwmapi.dll")] public static extern int DwmFlush();
        public const uint WDA_EXCLUDEFROMCAPTURE = 0x11;
        [DllImport("kernel32.dll")] public static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] public static extern bool SetProcessWorkingSetSize(IntPtr process, IntPtr min, IntPtr max);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool SetWindowDisplayAffinity(IntPtr hwnd, uint affinity);
        [DllImport("kernel32.dll")] public static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS status);
        [DllImport("advapi32.dll")] public static extern int RegNotifyChangeKeyValue(SafeRegistryHandle key, bool watchSubtree, int filter, SafeWaitHandle evt, bool async);
        [DllImport("ntdll.dll")]
        static extern int NtQueryWnfStateData(ref ulong stateName, IntPtr typeId, IntPtr explicitScope, out uint changeStamp, byte[] buffer, ref uint bufferSize);

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        // Rounded on Windows 11; ignored before
        public static void RoundCorners(IntPtr hwnd)
        {
            int round = 2;
            try { DwmSetWindowAttribute(hwnd, 33, ref round, 4); } catch (Exception) { }
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode, EntryPoint = "SetWindowTheme")] static extern int UxTheme(IntPtr hwnd, string app, string idList);

        // Scrollbars follow the theme
        public static void ThemeScroll(System.Windows.Forms.Control c)
        {
            try { UxTheme(c.Handle, Ink.Light ? "Explorer" : "DarkMode_Explorer", null); } catch (Exception) { }
        }

        public static void DarkFrame(IntPtr hwnd, bool dark)
        {
            int on = dark ? 1 : 0;
            try { DwmSetWindowAttribute(hwnd, 20, ref on, 4); } catch (Exception) { }
            // Caption blends into the window body
            FrameColor(hwnd, 35, KitInk.Window);
            FrameColor(hwnd, 34, KitInk.Line);
            FrameColor(hwnd, 36, KitInk.Sub);
        }

        // Placeholder that stays while focused
        public static void SetCue(IntPtr edit, string text) { SendMessage(edit, 0x1501, (IntPtr)1, text); }

        static void FrameColor(IntPtr hwnd, int attr, System.Drawing.Color c)
        {
            int v = c.R | (c.G << 8) | (c.B << 16);
            try { DwmSetWindowAttribute(hwnd, attr, ref v, 4); } catch (Exception) { }
        }

        public static bool HasPendingMessage()
        {
            MSG m;
            return PeekMessage(out m, IntPtr.Zero, 0, 0, 0);
        }

        // Foreground app covering the island's monitor
        public static bool IsFullscreenOn(IntPtr monitor)
        {
            int state;
            // Direct3D fullscreen or presentation mode
            if (SHQueryUserNotificationState(out state) == 0 && (state == 3 || state == 4)) return true;
            IntPtr front = GetForegroundWindow();
            // Focus elsewhere: judge this screen's top window
            if (front != IntPtr.Zero && MonitorFromWindow(front, 2) != monitor) front = TopOn(monitor);
            // Maximized with a caption is not fullscreen
            return front != IntPtr.Zero && !IsShellSurface(front) && (!HasCaption(front) || !IsZoomed(front)) && Covers(front, monitor);
        }

        [DllImport("user32.dll")] static extern IntPtr GetTopWindow(IntPtr parent);
        [DllImport("user32.dll", EntryPoint = "GetWindow")] static extern IntPtr NextWindow(IntPtr h, int cmd);
        [DllImport("user32.dll", EntryPoint = "IsWindowVisible")] static extern bool Seen(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll", EntryPoint = "IsIconic")] static extern bool Minimized(IntPtr h);
        [DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")] static extern uint OwnerOf(IntPtr h, out int pid);
        static readonly int ownPid = System.Diagnostics.Process.GetCurrentProcess().Id;

        // First real app window on a screen
        static IntPtr TopOn(IntPtr monitor)
        {
            // Tool, click-through and never-active windows
            const int Skip = 0x80 | 0x20 | 0x08000000;
            int left = 1000;
            for (IntPtr h = GetTopWindow(IntPtr.Zero); h != IntPtr.Zero && left-- > 0; h = NextWindow(h, 2))
            {
                if (!Seen(h) || Minimized(h) || (GetWindowLong(h, -20) & Skip) != 0 || MonitorFromWindow(h, 2) != monitor) continue;
                int pid;
                OwnerOf(h, out pid);
                if (pid == ownPid || DeskPlace.Cloak(h) != 0) continue;
                return h;
            }
            return IntPtr.Zero;
        }

        // Desktop and taskbar never count
        static readonly string[] ShellClasses = { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd" };

        static bool IsShellSurface(IntPtr hwnd)
        {
            var name = new StringBuilder(256);
            GetClassName(hwnd, name, name.Capacity);
            return Array.IndexOf(ShellClasses, name.ToString()) >= 0;
        }

        static bool HasCaption(IntPtr hwnd)
        {
            const int Caption = 0x00C00000, StyleIndex = -16;
            return (GetWindowLong(hwnd, StyleIndex) & Caption) == Caption;
        }

        static bool Covers(IntPtr hwnd, IntPtr monitor)
        {
            RECT win;
            if (!GetWindowRect(hwnd, out win)) return false;
            IntPtr host = MonitorFromWindow(hwnd, 2);
            if (host != monitor) return false;
            var info = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
            if (!GetMonitorInfo(host, ref info)) return false;
            var screen = info.rcMonitor;
            return win.Left <= screen.Left && win.Top <= screen.Top && win.Right >= screen.Right && win.Bottom >= screen.Bottom;
        }

        // No status: desktop on mains, full
        public static void ReadPower(out bool hasBattery, out bool onAc, out int level)
        {
            const byte NoBattery = 128, Unknown = 255;
            SYSTEM_POWER_STATUS s;
            bool known = GetSystemPowerStatus(out s);
            hasBattery = known && (s.BatteryFlag & NoBattery) == 0 && s.BatteryLifePercent != Unknown;
            onAc = !known || s.ACLineStatus == 1;
            level = !known || s.BatteryLifePercent == Unknown ? 100 : s.BatteryLifePercent;
        }

        // Focus assist profile in WNF; 0 is off
        const ulong QuietHoursState = 0x0D83063EA3BF1C75;

        public static bool DoNotDisturb()
        {
            var state = new byte[8];
            uint got = (uint)state.Length, stamp;
            ulong id = QuietHoursState;
            try
            {
                return NtQueryWnfStateData(ref id, IntPtr.Zero, IntPtr.Zero, out stamp, state, ref got) == 0 && got >= 4 && BitConverter.ToInt32(state, 0) != 0;
            }
            catch (Exception) { return false; }
        }
    }

    // Top-down 32-bit DIB selected into its own DC
    sealed class DibCanvas : IDisposable
    {
        public readonly IntPtr Dc, Bits;
        public readonly int Width, Height;
        readonly IntPtr section, displaced;

        public DibCanvas(int width, int height)
        {
            Width = width;
            Height = height;
            var head = new Native.BITMAPINFOHEADER { biSize = Marshal.SizeOf(typeof(Native.BITMAPINFOHEADER)), biWidth = width, biHeight = -height, biPlanes = 1, biBitCount = 32 };
            // Null DC: compatible with the screen
            Dc = Native.CreateCompatibleDC(IntPtr.Zero);
            section = Native.CreateDIBSection(Dc, ref head, 0, out Bits, IntPtr.Zero, 0);
            displaced = Native.SelectObject(Dc, section);
        }

        // GDI+ view over the same pixels
        public System.Drawing.Bitmap Wrap()
        {
            return new System.Drawing.Bitmap(Width, Height, Width * 4, System.Drawing.Imaging.PixelFormat.Format32bppPArgb, Bits);
        }

        public void Dispose()
        {
            Native.SelectObject(Dc, displaced);
            Native.DeleteObject(section);
            Native.DeleteDC(Dc);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct PropertyKey { public Guid fmtid; public int pid; }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
        [PreserveSig] int RegisterEndpointNotificationCallback(IMMNotificationClient client);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IMMNotificationClient client);
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class MMDeviceEnumerator { }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        [PreserveSig] int OpenPropertyStore(int access, out IntPtr store);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetState(out int state);
    }

    [ComImport, Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMNotificationClient
    {
        [PreserveSig] int OnDeviceStateChanged([MarshalAs(UnmanagedType.LPWStr)] string id, int state);
        [PreserveSig] int OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string id);
        [PreserveSig] int OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string id);
        [PreserveSig] int OnDefaultDeviceChanged(int flow, int role, [MarshalAs(UnmanagedType.LPWStr)] string id);
        [PreserveSig] int OnPropertyValueChanged([MarshalAs(UnmanagedType.LPWStr)] string id, PropertyKey key);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IAudioEndpointVolumeCallback notify);
        [PreserveSig] int UnregisterControlChangeNotify(IAudioEndpointVolumeCallback notify);
        [PreserveSig] int GetChannelCount(out uint count);
        [PreserveSig] int SetMasterVolumeLevel(float levelDb, ref Guid ctx);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid ctx);
        [PreserveSig] int GetMasterVolumeLevel(out float levelDb);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig] int SetChannelVolumeLevel(uint channel, float levelDb, ref Guid ctx);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint channel, float level, ref Guid ctx);
        [PreserveSig] int GetChannelVolumeLevel(uint channel, out float levelDb);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint channel, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    [ComImport, Guid("657804FA-D6AD-4496-8A60-352752AF4F89"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolumeCallback
    {
        [PreserveSig] int OnNotify(IntPtr notifyData);
    }

    [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioClient
    {
        [PreserveSig] int Initialize(int shareMode, int streamFlags, long bufferDuration, long periodicity, IntPtr format, IntPtr sessionGuid);
        [PreserveSig] int GetBufferSize(out uint frames);
        [PreserveSig] int GetStreamLatency(out long latency);
        [PreserveSig] int GetCurrentPadding(out uint padding);
        [PreserveSig] int IsFormatSupported(int shareMode, IntPtr format, out IntPtr closest);
        [PreserveSig] int GetMixFormat(out IntPtr format);
        [PreserveSig] int GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
        [PreserveSig] int Start();
        [PreserveSig] int Stop();
        [PreserveSig] int Reset();
        [PreserveSig] int SetEventHandle(IntPtr handle);
        [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct AudioClientProps { public uint Size; public int Offload, Category, Options; }

    [ComImport, Guid("726778CD-F60A-4EDA-82DE-E47610CD78AA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioClient2
    {
        [PreserveSig] int Initialize(int shareMode, int streamFlags, long bufferDuration, long periodicity, IntPtr format, IntPtr sessionGuid);
        [PreserveSig] int GetBufferSize(out uint frames);
        [PreserveSig] int GetStreamLatency(out long latency);
        [PreserveSig] int GetCurrentPadding(out uint padding);
        [PreserveSig] int IsFormatSupported(int shareMode, IntPtr format, out IntPtr closest);
        [PreserveSig] int GetMixFormat(out IntPtr format);
        [PreserveSig] int GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
        [PreserveSig] int Start();
        [PreserveSig] int Stop();
        [PreserveSig] int Reset();
        [PreserveSig] int SetEventHandle(IntPtr handle);
        [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
        [PreserveSig] int IsOffloadCapable(int category, [MarshalAs(UnmanagedType.Bool)] out bool capable);
        [PreserveSig] int SetClientProperties(ref AudioClientProps props);
        [PreserveSig] int GetBufferSizeLimits(IntPtr format, [MarshalAs(UnmanagedType.Bool)] bool eventDriven, out long min, out long max);
    }

    [ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioCaptureClient
    {
        [PreserveSig] int GetBuffer(out IntPtr data, out uint frames, out uint flags, out ulong devicePosition, out ulong qpcPosition);
        [PreserveSig] int ReleaseBuffer(uint frames);
        [PreserveSig] int GetNextPacketSize(out uint frames);
    }
}
