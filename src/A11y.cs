using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tepi
{
    // Screen reader announcements and capture visibility
    partial class Island
    {
        [DllImport("user32.dll")] static extern bool SystemParametersInfo(uint action, uint param, ref bool value, uint ini);

        bool ShowInCapture { get { return settings.GetBool("capture.show", true); } }

        // Older glass installs stay hidden
        void MigrateCapture()
        {
            // Old Dock switch, now part of this one
            bool dock = settings.GetBool("dockbar.capture", false);
            if (!dock && settings.Has("capture.show")) return;
            settings.Set("capture.show", dock || settings.Fresh || MaterialChoice == "solid" ? 1 : 0);
            settings.Remove("dockbar.capture");
            settings.Save();
        }

        static bool ScreenReaderOn()
        {
            bool on = false;
            try { SystemParametersInfo(0x0046, 0, ref on, 0); } catch (Exception) { }
            return on;
        }

        // After the view settles, so toast text is filled
        void AnnounceView(View v)
        {
            if (!settings.GetBool("a11y.announce", true) || !ScreenReaderOn()) return;
            Post(() => Speak(Describe(v), v == View.Approve));
        }

        void Announce(string text)
        {
            if (!settings.GetBool("a11y.announce", true) || !ScreenReaderOn()) return;
            Speak(text, false);
        }

        void Speak(string text, bool important)
        {
            if (string.IsNullOrEmpty(text)) return;
            try
            {
                AccessibilityObject.RaiseAutomationNotification(
                    System.Windows.Forms.Automation.AutomationNotificationKind.Other,
                    important ? System.Windows.Forms.Automation.AutomationNotificationProcessing.ImportantMostRecent
                              : System.Windows.Forms.Automation.AutomationNotificationProcessing.MostRecent,
                    text);
            }
            catch (Exception ex) { Log.Write("announce: " + ex.Message); }
        }

        string Describe(View v)
        {
            switch (v)
            {
                case View.Approve:
                    return Lang.T("Agent minta izin. Buka tab Agen atau jawab di terminal.");
                case View.Info:
                case View.Notif:
                case View.Done:
                case View.Deadline:
                case View.Power:
                case View.Network:
                case View.Privacy:
                    if (toast == null) return "";
                    return toast.Detail.Length > 0 ? toast.Title + ". " + toast.Detail : toast.Title;
                case View.Drive:
                    var dc = toast != null ? toast.Data as DriveCard : null;
                    return dc == null ? "" : DriveTitle(dc) + ". " + DriveDetail(dc);
                case View.Mic:
                    return MicTitle();
                case View.Convert:
                    return DescribeConvert();
                case View.Terima:
                    return DescribeTerima();
                case View.Kirim:
                    return DescribeKirim();
                case View.Dictate:
                    return DescribeDictate();
                case View.Record:
                    return CaptureShown ? CaptureTitle() : rapatWriting ? Lang.T("Menulis transkrip…") : RapatTitle();
                case View.Otp:
                    return Lang.F("Kode dari {0}", otpApp) + ". " + Lang.F("Berakhiran {0}", otpCode.Length > 2 ? otpCode.Substring(otpCode.Length - 2) : "");
                case View.Shot:
                    var sh = toast != null ? toast.Data as Shot : null;
                    return sh == null ? "" : (sh.Found != null ? Lang.T("Screenshot") : Lang.T("Gambar disalin")) + ". " + sh.W + " × " + sh.H;
                case View.Locks:
                    return toast == null ? "" : toast.Title + " " + LockState();
                case View.Activity:
                    return DescribeAct();
                case View.Class:
                    var c = ClassNow();
                    return c == null ? "" : Lang.F("Kelas berlangsung: {0}", c.Title);
                default:
                    return "";
            }
        }
    }
}
