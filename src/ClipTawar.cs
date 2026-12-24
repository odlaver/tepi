using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Tepi
{
    // Copy on the laptop: a few seconds to send it to the phone, never on its own
    partial class Island
    {
        readonly System.Windows.Forms.Timer clipOfferWait = new System.Windows.Forms.Timer { Interval = 300 };
        bool clipOfferWired;
        // Last text offered, last text the phone sent here
        string clipOffered, clipFromPhone;

        [DllImport("user32.dll")] static extern IntPtr GetClipboardOwner();
        [DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")] static extern uint ClipOwnerPid(IntPtr h, out uint pid);

        bool ClipOfferOn { get { return settings.GetBool("phone", false) && settings.GetBool("phone.clip.offer", true); } }

        // WM_CLIPBOARDUPDATE: only the last of a burst
        void ClipOfferSoon()
        {
            if (!ClipOfferOn) return;
            if (!clipOfferWired)
            {
                clipOfferWired = true;
                clipOfferWait.Tick += delegate { clipOfferWait.Stop(); ClipOfferNow(); };
            }
            clipOfferWait.Stop();
            // Tepi putting something back
            if (DateTime.UtcNow < clipQuietUtc) return;
            clipOfferWait.Start();
        }

        static readonly uint SelfPid = (uint)Process.GetCurrentProcess().Id;

        // The copy came from Tepi itself
        static bool ClipFromTepi()
        {
            IntPtr owner = GetClipboardOwner();
            if (owner == IntPtr.Zero) return false;
            uint pid;
            ClipOwnerPid(owner, out pid);
            return pid == SelfPid;
        }

        void ClipOfferNow()
        {
            if (!ClipOfferOn || phone == null || !phone.IsPaired || !phone.Online) return;
            // Fullscreen, games and presentations: no offer
            if (fullscreen || hiddenByUser || expanded || DateTime.UtcNow < clipQuietUtc) return;
            string text;
            try
            {
                if (ClipFromTepi()) return;
                var data = Clipboard.GetDataObject();
                if (data == null || ClipGuard.Excluded(data) || !data.GetDataPresent(DataFormats.UnicodeText)) return;
                text = data.GetData(DataFormats.UnicodeText) as string;
            }
            catch (ExternalException) { return; }
            catch (Exception ex) { Log.Write("clip offer: " + ex.Message); return; }
            if (!ClipGuard.Offerable(text, clipOffered, clipFromPhone)) return;
            var t = ShowToast(View.Info, 4, 2, true);
            if (t == null) return;
            clipOffered = text;
            t.Glyph = IcoPhone;
            t.Title = Lang.T("Kirim ke HP?");
            t.Detail = Fmt.Visible(Fmt.OneLine(text, 80));
            string sending = text;
            // After the toast closes, so the answer shows
            t.Data = new Action(delegate { Post(delegate { SendClipText(sending); }); });
            Kick();
        }

        // One text to the phone, with feedback
        void SendClipText(string text)
        {
            if (phone == null || !phone.IsPaired || string.IsNullOrEmpty(text)) return;
            clipOffered = text;
            bool cut = Encoding.UTF8.GetByteCount(text) > PhoneLink.ClipMax;
            if (!phone.OfferClip(text)) { ShowFail(IcoPhone, Lang.T("Clipboard tidak bisa dikirim"), "", true); return; }
            if (!phone.Online) ShowWarn(IcoPhone, Lang.T("Menunggu HP"), Lang.T("Clipboard menunggu 2 menit sampai HP tersambung"), true);
            else ShowOk(IcoPhone, Lang.T("Clipboard dikirim ke HP"), cut ? Lang.T("Dipotong jadi 64 KB") : Fmt.Visible(Fmt.OneLine(text, 80)), true);
        }
    }
}
