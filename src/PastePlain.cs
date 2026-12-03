using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Tepi
{
    // Paste the clipboard as plain text
    partial class Island
    {
        const int PlainHotkey = 41;

        static readonly string[] PlainFormats = { DataFormats.UnicodeText, DataFormats.Text, DataFormats.OemText, DataFormats.Locale, "System.String" };

        // Text only already: nothing to strip
        static bool PlainOnly(IDataObject data)
        {
            foreach (var f in data.GetFormats(false)) if (Array.IndexOf(PlainFormats, f) < 0) return false;
            return true;
        }

        static string PlainText(IDataObject data)
        {
            if (data == null || !data.GetDataPresent(DataFormats.UnicodeText)) return null;
            return data.GetData(DataFormats.UnicodeText) as string;
        }

        void PastePlain()
        {
            IntPtr target = GetAncestor(GetForegroundWindow(), 3);
            if (target == IntPtr.Zero || target == Handle) return;
            string text;
            bool plain;
            try
            {
                var data = Clipboard.GetDataObject();
                text = PlainText(data);
                plain = text != null && PlainOnly(data);
            }
            catch (ExternalException) { ShowWarn('\uE77F', Lang.T("Clipboard sedang dipakai aplikasi lain"), "", true); return; }
            if (string.IsNullOrEmpty(text)) { ShowWarn('\uE77F', Lang.T("Clipboard tidak berisi teks"), "", true); return; }
            if (!selfElevated && Elevated(target)) { ShowWarn('\uE77F', Lang.T("Jendela admin, tempel sendiri dengan Ctrl+V"), "", true); return; }
            // Temporary copy: hidden from every history
            DataObject saved = null;
            if (!plain)
            {
                saved = Snapshot();
                clipQuietUtc = DateTime.UtcNow.AddSeconds(1.5);
                try { Clipboard.SetDataObject(Marked(text), false, 5, 40); }
                catch (Exception ex) { Log.Write("plain paste: " + ex.Message); ShowWarn('\uE77F', Lang.T("Clipboard sedang dipakai aplikasi lain"), "", true); return; }
            }
            ThreadPool.QueueUserWorkItem(delegate
            {
                var keys = Chord(0x56);
                bool sent = false;
                if (GetAncestor(GetForegroundWindow(), 3) == target)
                    sent = SendInput((uint)keys.Length, keys, Marshal.SizeOf(typeof(INPUT))) == keys.Length;
                // App reads the clipboard after the keys
                if (saved != null) Thread.Sleep(450);
                Post(delegate
                {
                    if (saved != null) Restore(saved);
                    if (!sent) ShowWarn('\uE77F', Lang.T("Gagal menempel"), Lang.T("Jendela berganti"), true);
                });
            });
        }
    }
}
