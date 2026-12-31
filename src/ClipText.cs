using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tepi
{
    // Clipboard text in one short open
    partial class Island
    {
        const uint CfBitmap = 2, CfUnicodeText = 13, CfHdrop = 15;
        static readonly uint CfNoMonitor = RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing");
        static readonly uint CfViewerIgnore = RegisterClipboardFormat("Clipboard Viewer Ignore");
        static readonly uint CfInHistory = RegisterClipboardFormat("CanIncludeInClipboardHistory");

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterClipboardFormat(string name);
        [DllImport("user32.dll")] static extern bool IsClipboardFormatAvailable(uint format);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr mem);
        [DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr mem);
        [DllImport("kernel32.dll")] static extern UIntPtr GlobalSize(IntPtr mem);

        // Answers without opening the clipboard
        static bool ClipHas(uint format) { return IsClipboardFormatAvailable(format); }

        void ReadClipText(bool retry)
        {
            if (ClipHas(CfNoMonitor) || ClipHas(CfViewerIgnore)) return;
            if (!OpenClipboard(Handle)) { if (retry) clipRetry.Start(); return; }
            string text = null;
            try { if (!ClipOptedOut()) text = ClipString(GetClipboardData(CfUnicodeText)); }
            finally { CloseClipboard(); }
            KeepClipText(text);
        }

        void RetryClip()
        {
            if (ClipHas(CfUnicodeText) && !ClipHas(CfHdrop)) { if (ClipsOn) ReadClipText(false); }
            else ReadClipboard(false);
        }

        void KeepClipText(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || ClipGuard.Secret(text)) return;
            if (text.Length > ClipChars) text = text.Substring(0, ClipChars);
            PutClip(new ClipItem { Kind = ClipKind.Text, Text = text, Utc = DateTime.UtcNow });
        }

        // DWORD 0: the app opted out
        static bool ClipOptedOut()
        {
            if (!ClipHas(CfInHistory)) return false;
            IntPtr mem = GetClipboardData(CfInHistory);
            if (mem == IntPtr.Zero || (ulong)GlobalSize(mem) < 4) return false;
            IntPtr at = GlobalLock(mem);
            if (at == IntPtr.Zero) return false;
            try { return Marshal.ReadInt32(at) == 0; }
            finally { GlobalUnlock(mem); }
        }

        static string ClipString(IntPtr mem)
        {
            if (mem == IntPtr.Zero) return null;
            int max = (int)Math.Min((ulong)GlobalSize(mem) / 2, (ulong)ClipChars + 1);
            IntPtr at = GlobalLock(mem);
            if (at == IntPtr.Zero) return null;
            try
            {
                string s = Marshal.PtrToStringUni(at, max);
                int end = s.IndexOf('\0');
                return end < 0 ? s : s.Substring(0, end);
            }
            finally { GlobalUnlock(mem); }
        }
    }
}
