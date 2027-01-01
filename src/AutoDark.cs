using System;
using System.Globalization;

namespace Tepi
{
    // Windows dark mode by clock or by the sun
    partial class Island
    {
        DateTime autoDarkNext = DateTime.MinValue;
        // Pilot stub for the registry write
        Action<bool> autoDarkApply = null;

        string AutoDarkMode
        {
            get
            {
                if (Paket.Ada) return "off";
                string m = settings.Get("theme.auto", "off");
                return m == "jam" || m == "matahari" ? m : "off";
            }
        }

        // "18:30" to minutes after midnight
        static int DayMinute(string hm, int fallback)
        {
            var parts = (hm ?? "").Split(':');
            int h, m;
            if (parts.Length != 2 || !int.TryParse(parts[0], out h) || !int.TryParse(parts[1], out m) || h < 0 || h > 23 || m < 0 || m > 59) return fallback;
            return h * 60 + m;
        }

        static string HmText(int minute) { return (minute / 60).ToString("00") + ":" + (minute % 60).ToString("00"); }

        int DarkFrom { get { return DayMinute(settings.Get("theme.auto.dark", "18:00"), 18 * 60); } }
        int LightFrom { get { return DayMinute(settings.Get("theme.auto.light", "06:00"), 6 * 60); } }

        // Wanted look at t and the next switch; false if none
        internal static bool DarkPlan(string mode, DateTime t, int darkMin, int lightMin, Func<DateTime, DateTime[]> sun, out bool dark, out DateTime next)
        {
            dark = false;
            next = DateTime.MaxValue;
            if (mode == "jam")
            {
                if (darkMin == lightMin) return false;
                double m = (t - t.Date).TotalMinutes;
                dark = darkMin < lightMin ? m >= darkMin && m < lightMin : m >= darkMin || m < lightMin;
                foreach (int day in new[] { 0, 1 })
                    foreach (int at in new[] { darkMin, lightMin })
                    {
                        var c = t.Date.AddDays(day).AddMinutes(at);
                        if (c > t && c < next) next = c;
                    }
                return true;
            }
            if (mode != "matahari" || sun == null) return false;
            // Far city days straddle ours
            for (int day = -2; day <= 2; day++)
            {
                var up = sun(t.Date.AddDays(day));
                if (up == null) return false;
                if (t >= up[0] && t < up[1]) { dark = false; next = up[1]; return true; }
                if (up[0] > t && up[0] < next) next = up[0];
            }
            dark = true;
            return true;
        }

        City sunGuess;
        string sunGuessKey;

        // Prayer city, else the suggested one
        City SunCity()
        {
            var c = PrayCity();
            if (c != null) return c;
            string key = World.Home() + "|" + HomeClock.Zone.Id;
            if (key != sunGuessKey)
            {
                sunGuessKey = key;
                var s = World.Suggest();
                sunGuess = s != null && Atlas.Fits(s) ? s : null;
            }
            return sunGuess;
        }

        // Terbit and Maghrib, city clock
        static DateTime[] SunAt(City c, DateTime day)
        {
            var times = PrayTimes.For(day, c.Lat, c.Lon, c.OffsetOn(day));
            return new[] { times[1], times[4] };
        }

        // The same on the laptop's clock
        DateTime[] SunFor(DateTime day)
        {
            var c = SunCity();
            if (c == null) return null;
            var sun = SunAt(c, day);
            return new[] { HomeClock.FromUtc(c.Here(sun[0], day)), HomeClock.FromUtc(c.Here(sun[1], day)) };
        }

        // Shared clock tick: one real check per switch
        void AutoDarkTick() { AutoDarkAt(HomeClock.Now); }

        void AutoDarkAt(DateTime now)
        {
            string mode = AutoDarkMode;
            if (mode == "off" || now < autoDarkNext) return;
            bool dark;
            DateTime next;
            if (!DarkPlan(mode, now, DarkFrom, LightFrom, SunFor, out dark, out next)) { autoDarkNext = now.AddHours(1); return; }
            autoDarkNext = next;
            if (now < AutoDarkHold()) return;
            if (dark != winDark) ApplyAutoDark(dark);
        }

        DateTime AutoDarkHold()
        {
            long ticks;
            return long.TryParse(settings.Get("theme.auto.hold", ""), NumberStyles.None, CultureInfo.InvariantCulture, out ticks) && ticks > 0 && ticks < DateTime.MaxValue.Ticks ? new DateTime(ticks) : DateTime.MinValue;
        }

        // Owner flipped it: holds until the next switch
        void AutoDarkHeld(DateTime now)
        {
            string mode = AutoDarkMode;
            if (mode == "off") return;
            bool dark;
            DateTime next;
            if (!DarkPlan(mode, now, DarkFrom, LightFrom, SunFor, out dark, out next)) return;
            settings.Set("theme.auto.hold", next.Ticks.ToString(CultureInfo.InvariantCulture));
            settings.Save();
            autoDarkNext = next;
        }

        // Resume, clock change, new settings
        void AutoDarkSoon() { autoDarkNext = DateTime.MinValue; }

        void SetAutoDark(string key, string value)
        {
            settings.Set(key, value);
            settings.Set("theme.auto.hold", "");
            settings.Save();
            AutoDarkSoon();
            AutoDarkTick();
        }

        void ApplyAutoDark(bool dark)
        {
            if (autoDarkApply != null) { autoDarkApply(dark); return; }
            // Test copies never touch the real theme
            if (Settings.TestMode) { Log.Write("auto dark: would set " + (dark ? "dark" : "light")); return; }
            SetWindowsDark(dark);
        }

        // Settings row text for the chosen mode
        string AutoDarkNote()
        {
            string mode = AutoDarkMode;
            if (mode == "jam") return Lang.T("Ganti manual bertahan sampai jadwal berikutnya");
            if (mode == "matahari")
            {
                var c = SunCity();
                if (c == null) return Lang.T("Butuh kota di Pengaturan › Lokasi dan pengingat");
                var day = c.ClockAt(HomeClock.UtcNow).Date;
                var sun = SunAt(c, day);
                string today = Lang.F("Hari ini di {0}: gelap {1}, terang {2}", c.Name, Fmt.Hm(sun[1]), Fmt.Hm(sun[0]));
                return c.Abroad(day) ? today + ", " + c.Tag(day) : today;
            }
            return Lang.T("Mode gelap dan terang Windows berganti sendiri");
        }

        partial class PrefsWindow
        {
            // Look page, under the theme row
            void AutoDarkRows(Action<KitRow> add)
            {
                string mode = island.AutoDarkMode;
                var row = Row(Lang.T("Mode gelap Windows otomatis"), island.AutoDarkNote(),
                    Seg(new[] { Lang.T("Mati"), Lang.T("Jadwal"), Lang.T("Matahari") }, mode == "jam" ? 1 : mode == "matahari" ? 2 : 0, i =>
                    {
                        island.SetAutoDark("theme.auto", i == 1 ? "jam" : i == 2 ? "matahari" : "off");
                        BeginInvoke(new Action(Relayout));
                    }));
                row.Glyph = (char)0xE7A1;
                add(row);
                if (mode != "jam") return;
                var times = new string[48];
                for (int i = 0; i < 48; i++) times[i] = Fmt.Hm(DateTime.Today.AddMinutes(i * 30));
                foreach (var pair in new[] { new[] { "theme.auto.dark", "Mulai gelap" }, new[] { "theme.auto.light", "Mulai terang" } })
                {
                    string key = pair[0];
                    int at = key == "theme.auto.dark" ? island.DarkFrom : island.LightFrom;
                    var pick = Popup(times, Math.Max(0, Math.Min(47, at / 30)), i => { island.SetAutoDark(key, HmText(i * 30)); BeginInvoke(new Action(Relayout)); });
                    var r = Row(Lang.T(pair[1]), null, pick);
                    r.Glyph = (char)0xE823;
                    add(r);
                }
            }
        }
    }
}
