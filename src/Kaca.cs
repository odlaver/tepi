using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Tepi
{
    // Liquid: outline, shadow, Windows switches
    partial class Island
    {
        // Windows wants no transparency
        bool winPlainGlass;
        IntPtr powerSaver;
        static readonly Guid SaverGuid = new Guid("E00958C0-C213-4ACE-AC77-FECCED2EEEA5");

        bool FollowWinOn { get { return settings.GetBool("glass.followwin", false); } }

        // Glass settings into the shared look
        void LoadGlassLook()
        {
            LiquidLook.SetClarity(settings.Get("glass.clarity", "seimbang"));
            LiquidLook.CursorOn = settings.GetBool("glass.cursor", true);
            FollowWindows();
        }

        // New look or colours: every surface redraws
        void Repaint()
        {
            if (dockWin != null) dockWin.Guard();
            if (topBar != null) topBar.Guard();
            if (lyricWin != null && !lyricWin.IsDisposed) lyricWin.Reglass();
            Kick();
        }

        // Follow Windows transparency, contrast, saver
        void FollowWindows()
        {
            bool on = FollowWinOn;
            if (on && powerSaver == IntPtr.Zero && IsHandleCreated) powerSaver = PowerNotice(SaverGuid);
            else if (!on && powerSaver != IntPtr.Zero)
            {
                Native.UnregisterPowerSettingNotification(powerSaver);
                powerSaver = IntPtr.Zero;
            }
            bool plain = on && (saverOn || WindowsWantsPlain());
            if (plain == winPlainGlass) return;
            winPlainGlass = plain;
            GlassCameOrWent();
        }

        static bool WindowsWantsPlain()
        {
            if (SystemInformation.HighContrast) return true;
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object v = k == null ? null : k.GetValue("EnableTransparency");
                    return v is int && (int)v == 0;
                }
            }
            catch (Exception) { return false; }
        }

        // Battery saver notice
        bool SaverNotice(Guid setting, IntPtr data)
        {
            if (setting != SaverGuid) return false;
            // May come while still registering
            BeginInvoke(new Action(FollowWindows));
            return true;
        }

        partial class PrefsWindow
        {
            // Rows under Material
            void GlassRows(Action<KitRow> add, string mat)
            {
                if (mat != "solid")
                {
                    string c = settings.Get("glass.clarity", "seimbang");
                    add(Row(Lang.T("Tingkat bening"), Lang.T("Bening memperlihatkan lebih banyak latar, Pekat lebih sedikit; teks terbaca di ketiganya"),
                        Seg(new[] { Lang.T("Bening"), Lang.T("Seimbang"), Lang.T("Pekat") }, c == "bening" ? 0 : c == "pekat" ? 2 : 1,
                            i => island.SetChoice("glass.clarity", i == 0 ? "bening" : i == 2 ? "pekat" : "seimbang"))));
                    add(Row(Lang.T("Kilau ikut kursor"), Lang.T("Tepi kaca menyala di dekat kursor"), Switch("glass.cursor", true, on =>
                    {
                        settings.Set("glass.cursor", on);
                        settings.Save();
                        LiquidLook.CursorOn = on;
                    })));
                    add(Row(Lang.T("Ikuti Windows"), Lang.T("Hitam saat efek transparansi mati, kontras tinggi, atau Penghemat baterai menyala"), Switch("glass.followwin", false, on =>
                    {
                        settings.Set("glass.followwin", on);
                        settings.Save();
                        island.FollowWindows();
                        BeginInvoke(new Action(Relayout));
                    })));
                }
            }
        }
    }
}
