using System;
using System.Collections.Generic;
using System.Globalization;

namespace Tepi
{
    // Indonesian holidays, offline
    static class Libur
    {
        public sealed class Hari
        {
            public DateTime Date;
            public string Name;
            public bool Cuti;

            public string Title { get { return Cuti ? Lang.F("Cuti bersama {0}", Lang.T(Name)) : Lang.T(Name); } }
        }

        // SKB 3 Menteri; * marks cuti bersama
        static readonly string[] Data =
        {
            "2026-01-01 Tahun Baru Masehi",
            "2026-01-16 Isra Mikraj",
            "2026-02-16 *Tahun Baru Imlek",
            "2026-02-17 Tahun Baru Imlek",
            "2026-03-18 *Hari Suci Nyepi",
            "2026-03-19 Hari Suci Nyepi",
            "2026-03-20 *Idulfitri",
            "2026-03-21 Idulfitri",
            "2026-03-22 Idulfitri",
            "2026-03-23 *Idulfitri",
            "2026-03-24 *Idulfitri",
            "2026-04-03 Wafat Yesus Kristus",
            "2026-04-05 Paskah",
            "2026-05-01 Hari Buruh",
            "2026-05-14 Kenaikan Yesus Kristus",
            "2026-05-15 *Kenaikan Yesus Kristus",
            "2026-05-27 Iduladha",
            "2026-05-28 *Iduladha",
            "2026-05-31 Hari Raya Waisak",
            "2026-06-01 Hari Lahir Pancasila",
            "2026-06-16 Tahun Baru Islam",
            "2026-08-17 Proklamasi Kemerdekaan",
            "2026-08-25 Maulid Nabi Muhammad",
            "2026-12-24 *Natal",
            "2026-12-25 Natal",

            "2027-01-01 Tahun Baru Masehi",
            "2027-01-05 Isra Mikraj",
            "2027-02-05 *Tahun Baru Imlek",
            "2027-02-06 Tahun Baru Imlek",
            "2027-03-08 Hari Suci Nyepi",
            "2027-03-09 *Idulfitri",
            "2027-03-10 Idulfitri",
            "2027-03-11 Idulfitri",
            "2027-03-12 *Idulfitri",
            "2027-03-15 *Idulfitri",
            "2027-03-25 *Wafat Yesus Kristus",
            "2027-03-26 Wafat Yesus Kristus",
            "2027-03-28 Paskah",
            "2027-05-01 Hari Buruh",
            "2027-05-06 Kenaikan Yesus Kristus",
            "2027-05-17 Iduladha",
            "2027-05-18 *Iduladha",
            "2027-05-19 *Hari Raya Waisak",
            "2027-05-20 Hari Raya Waisak",
            "2027-06-01 Hari Lahir Pancasila",
            "2027-06-06 Tahun Baru Islam",
            "2027-08-15 Maulid Nabi Muhammad",
            "2027-08-17 Proklamasi Kemerdekaan",
            "2027-12-24 *Natal",
            "2027-12-25 Natal",
            "2027-12-26 Isra Mikraj",
        };

        static readonly Dictionary<DateTime, Hari> days = Read();

        static Dictionary<DateTime, Hari> Read()
        {
            var all = new Dictionary<DateTime, Hari>();
            foreach (var line in Data)
            {
                bool cuti = line[11] == '*';
                var day = DateTime.ParseExact(line.Substring(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture);
                all.Add(day, new Hari { Date = day, Name = line.Substring(cuti ? 12 : 11), Cuti = cuti });
            }
            return all;
        }

        public static Hari On(DateTime day)
        {
            Hari h;
            return days.TryGetValue(day.Date, out h) ? h : null;
        }

        // On for Indonesian language or region
        public static bool DefaultOn
        {
            get
            {
                if (Lang.Code == "id") return true;
                try { return RegionInfo.CurrentRegion.TwoLetterISORegionName == "ID"; }
                catch (ArgumentException) { return false; }
            }
        }
    }
}
