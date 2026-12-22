using System;

namespace Tepi
{
    // How one authority sets the times
    sealed class PrayMethod
    {
        public readonly string Id, Name;
        // Degrees under the horizon; zero Maghrib means sunset
        public readonly double Subuh, Isya, Maghrib;
        // Minutes after Maghrib instead of an angle
        public readonly int IsyaAfter;
        // Minutes added per time, Subuh to Isya
        public readonly int[] Margin;
        // Up like printed schedules, else nearest
        public readonly bool RoundUp;

        static readonly int[] None = new int[6];

        PrayMethod(string id, string name, double subuh, double isya, int isyaAfter = 0, double maghrib = 0, int[] margin = null, bool up = false)
        {
            Id = id;
            Name = name;
            Subuh = subuh;
            Isya = isya;
            IsyaAfter = isyaAfter;
            Maghrib = maghrib;
            Margin = margin ?? None;
            RoundUp = up;
        }

        public static readonly PrayMethod[] All =
        {
            new PrayMethod("kemenag", "Kemenag, Indonesia", 20, 18, 0, 0, new[] { 2, -2, 2, 2, 2, 2 }, true),
            new PrayMethod("jakim", "JAKIM, Malaysia", 18, 18, 0, 0, new[] { 1, -1, 2, 1, 1, 1 }, true),
            new PrayMethod("muis", "MUIS, Singapura", 20, 18, 0, 0, new[] { 0, 0, 1, 0, 0, 0 }, true),
            new PrayMethod("mwl", "Muslim World League", 18, 17),
            new PrayMethod("isna", "ISNA, Amerika Utara", 15, 15),
            new PrayMethod("makkah", "Umm al-Qura, Arab Saudi", 18.5, 0, 90),
            new PrayMethod("egypt", "Otoritas Survei Mesir", 19.5, 17.5),
            new PrayMethod("karachi", "Universitas Karachi", 18, 18),
            new PrayMethod("diyanet", "Diyanet, Turki", 18, 17, 0, 0, new[] { 0, -7, 5, 4, 7, 0 }),
            new PrayMethod("uoif", "UOIF, Prancis", 12, 12),
            new PrayMethod("dubai", "Dubai", 18.2, 18.2, 0, 0, new[] { 0, 0, 3, 0, 3, 0 }),
            new PrayMethod("kuwait", "Kuwait", 18, 17.5),
            new PrayMethod("qatar", "Qatar", 18, 0, 90),
            new PrayMethod("tehran", "Universitas Teheran", 17.7, 14, 0, 4.5),
            new PrayMethod("morocco", "Maroko", 19, 17, 0, 0, new[] { 0, 0, 5, 0, 5, 0 }),
            new PrayMethod("algeria", "Aljazair", 18, 17),
            new PrayMethod("tunisia", "Tunisia", 18, 18),
            new PrayMethod("jordan", "Yordania", 18, 18, 0, 0, new[] { 0, 0, 0, 0, 5, 0 }),
            new PrayMethod("russia", "Rusia", 16, 15),
        };

        // Country's own authority, else the League
        static readonly string[] ByCountry =
        {
            "ID kemenag", "MY BN jakim", "SG muis", "US CA MX isna", "SA YE makkah", "EG SD SY LB LY PS IQ egypt", "PK IN BD AF NP LK karachi",
            "TR diyanet", "FR uoif", "AE OM BH dubai", "KW kuwait", "QA qatar", "IR tehran", "MA morocco", "DZ algeria", "TN tunisia", "JO jordan", "RU russia",
        };

        public static PrayMethod Find(string id)
        {
            foreach (var m in All) if (m.Id == id) return m;
            return null;
        }

        public static PrayMethod ForCountry(string iso)
        {
            if (!string.IsNullOrEmpty(iso))
                foreach (var row in ByCountry)
                {
                    int cut = row.LastIndexOf(' ');
                    if ((" " + row.Substring(0, cut) + " ").Contains(" " + iso.ToUpperInvariant() + " ")) return Find(row.Substring(cut + 1));
                }
            return Find(string.IsNullOrEmpty(iso) ? "kemenag" : "mwl");
        }

        // Ashar at twice the shadow by default
        public static bool HanafiCountry(string iso) { return iso == "PK" || iso == "BD" || iso == "AF" || iso == "IN"; }
    }

    // Prayer times from solar altitude, computed locally
    static class PrayTimes
    {
        public static readonly string[] Names = { "Subuh", "Terbit", "Dzuhur", "Ashar", "Maghrib", "Isya" };

        const double HorizonDip = 0.833;

        public static DateTime[] For(DateTime day, double lat, double lng, double tz) { return For(day, lat, lng, tz, PrayMethod.All[0], false); }

        public static DateTime[] For(DateTime day, double lat, double lng, double tz, PrayMethod m, bool hanafi)
        {
            // Hours from local mean time, past date line
            double lead = tz - lng / 15, turn = lead >= 12 ? -24 : lead < -12 ? 24 : 0;
            lead += turn;
            double jd0 = DayNumber(day) - lng / 360.0 + turn / 24;
            double rise = Cross(jd0, lat, -HorizonDip, -1), set = Cross(jd0, lat, -HorizonDip, 1);
            // No sunrise or sunset: borrow latitude 45
            if (double.IsNaN(rise) || double.IsNaN(set))
            {
                lat = lat < 0 ? -45 : 45;
                rise = Cross(jd0, lat, -HorizonDip, -1);
                set = Cross(jd0, lat, -HorizonDip, 1);
            }
            double maghrib = m.Maghrib > 0 ? Cross(jd0, lat, -m.Maghrib, 1) : set;
            if (double.IsNaN(maghrib)) maghrib = set;
            // Bright nights: a share of the night, by angle
            double night = 24 - (set - rise);
            double subuh = Cross(jd0, lat, -m.Subuh, -1), isya = m.IsyaAfter > 0 ? maghrib + m.IsyaAfter / 60.0 : Cross(jd0, lat, -m.Isya, 1);
            double early = rise - night * m.Subuh / 60, late = set + night * m.Isya / 60;
            if (double.IsNaN(subuh) || subuh < early) subuh = early;
            if (double.IsNaN(isya) || (m.IsyaAfter == 0 && isya > late)) isya = late;
            double[] local = { subuh, rise, Transit(jd0, 0.5), Ashar(jd0, lat, hanafi ? 2 : 1), maghrib, isya };
            var times = new DateTime[6];
            for (int i = 0; i < 6; i++)
            {
                var t = day.Date.AddHours(local[i] + lead).AddMinutes(m.Margin[i]);
                if (!m.RoundUp) t = t.AddSeconds(30).AddTicks(-1);
                long rest = t.Ticks % TimeSpan.TicksPerMinute;
                times[i] = !m.RoundUp ? t.AddTicks(-rest) : rest == 0 ? t : t.AddTicks(TimeSpan.TicksPerMinute - rest);
            }
            return times;
        }

        // Julian day at 0h UT, Meeus chapter 7
        static double DayNumber(DateTime d)
        {
            int y = d.Year, m = d.Month;
            if (m < 3) { y--; m += 12; }
            int century = y / 100;
            int gregorian = 2 - century + century / 4;
            return Math.Floor(365.25 * (y + 4716)) + Math.Floor(30.6001 * (m + 1)) + d.Day + gregorian - 1524.5;
        }

        const double ToRad = Math.PI / 180;

        static double Wrap(double v, double range)
        {
            double r = v % range;
            return r < 0 ? r + range : r;
        }

        // USNO approximate solar coordinates
        struct SunState { public double Decl, EqHours; }

        static SunState Sun(double jd)
        {
            double n = jd - 2451545.0;
            double anomaly = Wrap(357.529 + 0.98560028 * n, 360) * ToRad;
            double meanLong = Wrap(280.459 + 0.98564736 * n, 360);
            double eclLong = Wrap(meanLong + 1.915 * Math.Sin(anomaly) + 0.020 * Math.Sin(2 * anomaly), 360) * ToRad;
            double tilt = (23.439 - 0.00000036 * n) * ToRad;
            double rightAsc = Math.Atan2(Math.Cos(tilt) * Math.Sin(eclLong), Math.Cos(eclLong)) / ToRad / 15;
            double eq = Wrap(meanLong / 15 - Wrap(rightAsc, 24) + 12, 24) - 12;
            return new SunState { Decl = Math.Asin(Math.Sin(tilt) * Math.Sin(eclLong)) / ToRad, EqHours = eq };
        }

        // Local mean hour of solar noon
        static double Transit(double jd0, double fraction) { return 12 - Sun(jd0 + fraction).EqHours; }

        // Hours from noon to that altitude, NaN when never
        static double HalfArc(double lat, double decl, double altitude)
        {
            double c = (Math.Sin(altitude * ToRad) - Math.Sin(decl * ToRad) * Math.Sin(lat * ToRad)) / (Math.Cos(decl * ToRad) * Math.Cos(lat * ToRad));
            return c < -1 || c > 1 ? double.NaN : Math.Acos(c) / ToRad / 15;
        }

        // Refined from noon until the time settles
        static double Cross(double jd0, double lat, double altitude, int side)
        {
            double hour = 12;
            for (int pass = 0; pass < 4; pass++)
            {
                var s = Sun(jd0 + hour / 24);
                hour = Transit(jd0, hour / 24) + side * HalfArc(lat, s.Decl, altitude);
                if (double.IsNaN(hour)) return hour;
            }
            return hour;
        }

        // Shadow of one or two objects, plus noon's
        static double Ashar(double jd0, double lat, int shadow)
        {
            double hour = 15;
            for (int pass = 0; pass < 4; pass++)
            {
                var s = Sun(jd0 + hour / 24);
                double altitude = Math.Atan(1 / (shadow + Math.Tan(Math.Abs(lat - s.Decl) * ToRad))) / ToRad;
                double arc = HalfArc(lat, s.Decl, altitude);
                if (double.IsNaN(arc)) return Transit(jd0, 0.5);
                hour = Transit(jd0, hour / 24) + arc;
            }
            return hour;
        }
    }
}
