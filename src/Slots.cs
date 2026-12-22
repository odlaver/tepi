using System;
using System.Drawing;
using System.Globalization;

namespace Tepi
{
    // Idle side slots: clock, date, battery, weather, exam countdown, internet speed
    partial class Island
    {
        public static readonly string[] SlotIds = { "", "clock", "date", "battery", "weather", "countdown", "net" };
        public static readonly string[] SlotNames = { "Kosong", "Jam", "Tanggal", "Baterai", "Cuaca", "Hitung mundur", "Internet" };

        internal readonly NetMeter netMeter = new NetMeter();

        internal bool SlotNet { get { return settings.Get("idle.left", "") == "net" || settings.Get("idle.right", "") == "net"; } }

        string SlotText(string key)
        {
            switch (settings.Get(key, ""))
            {
                case "clock": return Fmt.Hm(DateTime.Now);
                case "date": return DateTime.Now.ToString("ddd d", Lang.English ? CultureInfo.InvariantCulture : new CultureInfo("id-ID"));
                case "battery": return hasBattery ? battery + "%" : "";
                case "weather": return weather != null ? weather.Temp + "°" : "";
                case "countdown":
                    var c = NextExam();
                    return c != null ? c.Short + " · " + DaysLeft(c.Days, false) : "";
                case "net": return NetSlotText();
            }
            return "";
        }

        // The busier direction, with its arrow
        string NetSlotText()
        {
            var m = netMeter;
            if (m.Down < 0) return "↓ 0 KB/s";
            return m.Up > m.Down * 1.5 && m.Up >= 64 * 1024 ? "↑ " + NetMeter.Text(m.Up) : "↓ " + NetMeter.Text(m.Down);
        }

        // Clock follows the clock font
        Font SlotFont(string key)
        {
            return settings.Get(key, "") == "clock" && settings.Get("idle.clock.weight", "normal") == "bold" ? Ink.DisplayBold(12f) : Ink.Semi(12f);
        }

        float SlotWidth(string key)
        {
            string t = SlotText(key);
            if (t.Length == 0) return 0;
            // Speed keeps one width so the island does not twitch
            if (settings.Get(key, "") == "net") t = "↓ 00.0 MB/s";
            float m = p.G == null ? t.Length * 7.5f : p.Measure(t, SlotFont(key));
            return m + 22;
        }

        // Clock and date need a minute tick
        bool SlotsTimed()
        {
            string l = settings.Get("idle.left", ""), r = settings.Get("idle.right", "");
            return l == "clock" || l == "date" || l == "countdown" || r == "clock" || r == "date" || r == "countdown";
        }

        string netSlotShown = "";
        int netSlotSec;

        // Every 2 s while the idle island shows the speed
        bool NetSlotTick()
        {
            if (!SlotNet || current != View.Idle || fullscreen || dormant || ++netSlotSec % 2 != 0) return false;
            netMeter.Sample();
            string t = NetSlotText();
            if (t == netSlotShown) return false;
            netSlotShown = t;
            return true;
        }
    }
}
