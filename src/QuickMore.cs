using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Windows.Networking.Connectivity;
using Windows.Networking.NetworkOperators;

namespace Tepi
{
    // Quick settings beyond the radios: airplane, night light, hotspot, energy saver, input language
    partial class Island
    {
        // Airplane: every radio off; what was on comes back
        bool airWifi = true, airBt;

        bool AirplaneOn { get { return (radios.HasWifi || radios.HasBluetooth) && !radios.WifiOn && !radios.BluetoothOn; } }

        void ToggleAirplane()
        {
            if (radios.Denied) { OpenSettings("ms-settings:network-airplanemode"); return; }
            if (AirplaneOn)
            {
                if (radios.HasWifi) radios.Set(true, airWifi);
                if (radios.HasBluetooth) radios.Set(false, airBt);
                return;
            }
            airWifi = radios.WifiOn;
            airBt = radios.BluetoothOn;
            radios.Set(true, false);
            radios.Set(false, false);
        }

        // Night light lives in a CloudStore blob: a nested object holds 10 00 when on
        const string NightKey = @"Software\Microsoft\Windows\CurrentVersion\CloudStore\Store\DefaultAccount\Current\default$windows.data.bluelightreduction.bluelightreductionstate\windows.data.bluelightreduction.bluelightreductionstate";

        static byte[] NightBlob()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(NightKey)) return k == null ? null : k.GetValue("Data") as byte[];
        }

        // Start of the nested state object, or -1
        static int NightAt(byte[] d)
        {
            if (d == null) return -1;
            for (int i = 0; i + 8 < d.Length; i++)
                if (d[i] == 0x2A && d[i + 1] == 0x2B && d[i + 2] == 0x0E && d[i + 4] == 0x43 && d[i + 5] == 0x42) return i + 3;
            return -1;
        }

        static bool NightLightOn
        {
            get
            {
                var d = NightBlob();
                int at = NightAt(d);
                return at >= 0 && at + 7 < d.Length && d[at + 5] == 0x10 && d[at + 6] == 0x00;
            }
        }

        static bool NightLightKnown { get { return NightAt(NightBlob()) >= 0; } }

        static bool SetNightLight(bool on)
        {
            var d = NightBlob();
            int at = NightAt(d);
            if (at < 0) return false;
            bool now = d[at + 5] == 0x10 && d[at + 6] == 0x00;
            if (now == on) return true;
            var list = new System.Collections.Generic.List<byte>(d);
            int body = at + 5;
            if (on) { list.InsertRange(body, new byte[] { 0x10, 0x00 }); list[at] = (byte)(list[at] + 2); }
            else { list.RemoveRange(body, 2); list[at] = (byte)(list[at] - 2); }
            // Newer stamp: Windows applies the change
            for (int i = 0; i + 6 < list.Count; i++)
            {
                if (list[i] != 0x2A || list[i + 1] != 0x06) continue;
                long t = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                for (int b = 0; b < 5; b++) { list[i + 2 + b] = (byte)((int)(t & 0x7F) | (b < 4 ? 0x80 : 0)); t >>= 7; }
                break;
            }
            using (var k = Registry.CurrentUser.OpenSubKey(NightKey, true)) k.SetValue("Data", list.ToArray(), RegistryValueKind.Binary);
            return true;
        }

        void ToggleNightLight()
        {
            try { if (Paket.Ada || !SetNightLight(!NightLightOn)) OpenSettings("ms-settings:nightlight"); }
            catch (Exception ex) { Log.Write("night light: " + ex.Message); OpenSettings("ms-settings:nightlight"); }
        }

        // Mobile hotspot through the tethering manager; slow calls stay off the UI thread
        volatile int hotspot = -1;

        static NetworkOperatorTetheringManager Tether()
        {
            var prof = NetworkInformation.GetInternetConnectionProfile();
            return prof == null ? null : NetworkOperatorTetheringManager.CreateFromConnectionProfile(prof);
        }

        void ReadHotspot()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                int v = -1;
                try { var m = Tether(); if (m != null) v = m.TetheringOperationalState == TetheringOperationalState.On ? 1 : 0; }
                catch (Exception) { }
                hotspot = v;
            });
        }

        void ToggleHotspot()
        {
            if (hotspot < 0) { OpenSettings("ms-settings:network-mobilehotspot"); return; }
            bool want = hotspot != 1;
            hotspot = want ? 1 : 0;
            var t = new Thread(delegate ()
            {
                try
                {
                    var m = Tether();
                    if (m == null) return;
                    var r = WinRt.Get(want ? m.StartTetheringAsync() : m.StopTetheringAsync());
                    if (r.Status != TetheringOperationStatus.Success) Log.Write("hotspot: " + r.Status + " " + r.AdditionalErrorMessage);
                }
                catch (Exception ex) { Log.Write("hotspot: " + ex.Message); }
                ReadHotspot();
            }) { IsBackground = true };
            t.SetApartmentState(ApartmentState.MTA);
            t.Start();
        }

        [StructLayout(LayoutKind.Sequential)]
        struct PowerStatus { public byte AcLine, Flag, Percent, SaverFlag; public int LifeTime, FullLifeTime; }
        [DllImport("kernel32.dll")] static extern bool GetSystemPowerStatus(out PowerStatus s);

        static bool EnergySaverOn
        {
            get { PowerStatus s; return GetSystemPowerStatus(out s) && (s.SaverFlag & 1) != 0; }
        }

        // Accessibility flyout: the same switches Windows lists
        ContextMenuStrip AccessItems()
        {
            var m = new ContextMenuStrip();
            Action<string, string> add = (text, what) => m.Items.Add(Lang.T(text), null, delegate { OpenSettings(what); });
            add("Kaca pembesar", "magnify.exe");
            add("Narator", "narrator.exe");
            add("Teks langsung", "LiveCaptions.exe");
            add("Filter warna", "ms-settings:easeofaccess-colorfilter");
            add("Audio mono", "ms-settings:easeofaccess-audio");
            add("Tombol lengket", "ms-settings:easeofaccess-keyboard");
            m.Items.Add(new ToolStripSeparator());
            add("Pengaturan aksesibilitas", "ms-settings:easeofaccess");
            return m;
        }

        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

        // "EN · English" for the app in front
        string FrontLayout(IntPtr window)
        {
            var hkl = GetKeyboardLayout(GetWindowThreadProcessId(window, IntPtr.Zero));
            if (hkl == IntPtr.Zero) return "";
            var n = LayoutName(hkl);
            return n[0] + " · " + n[1];
        }

        // Input languages; the app that was in front switches
        ContextMenuStrip LayoutItems(IntPtr window)
        {
            var m = new ContextMenuStrip();
            var now = GetKeyboardLayout(GetWindowThreadProcessId(window, IntPtr.Zero));
            foreach (InputLanguage l in InputLanguage.InstalledInputLanguages)
            {
                var hkl = l.Handle;
                m.Items.Add(new ToolStripMenuItem(l.Culture.DisplayName + " · " + l.LayoutName, null, delegate { PostMessage(window, 0x50, IntPtr.Zero, hkl); }) { Checked = hkl == now });
            }
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(Lang.T("Pengaturan bahasa"), null, delegate { OpenSettings("ms-settings:regionlanguage"); });
            return m;
        }
    }
}
