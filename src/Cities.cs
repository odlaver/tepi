using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Tepi
{
    // City behind prayer times, weather and sunset
    sealed class City
    {
        public readonly string Name, Area, Country, Zone;
        // Extra spelling the search accepts
        public string Alias = "";
        public readonly double Lat, Lon;
        // Hours from UTC when the zone is unknown
        readonly double offset;
        TimeZoneInfo zone;
        bool looked;

        public City(string name, string area, string country, double lat, double lon, string zone, double offset)
        {
            Name = name;
            Area = area ?? "";
            Country = country ?? "";
            Lat = lat;
            Lon = lon;
            Zone = zone ?? "";
            this.offset = offset;
        }

        // At noon, after any daylight saving change
        public double OffsetOn(DateTime day)
        {
            if (Zone.Length == 0) return offset;
            double pinned;
            if (Zones.Pinned(Zone, day, out pinned)) return pinned;
            if (!looked) { looked = true; zone = Zones.Find(Zone); }
            return zone == null ? offset : zone.GetUtcOffset(DateTime.SpecifyKind(day.Date.AddHours(12), DateTimeKind.Unspecified)).TotalHours;
        }

        public DateTime[] Prayers(DateTime day, PrayMethod method, bool hanafi) { return PrayTimes.For(day, Lat, Lon, OffsetOn(day), method, hanafi); }

        // The city's wall clock at that instant
        public DateTime ClockAt(DateTime utc)
        {
            var near = utc.AddHours(OffsetOn(utc.Date));
            return DateTime.SpecifyKind(utc.AddHours(OffsetOn(near.Date)), DateTimeKind.Unspecified);
        }

        // City time as an instant
        public DateTime Here(DateTime mine, DateTime day) { return DateTime.SpecifyKind(mine.AddHours(-OffsetOn(day)), DateTimeKind.Utc); }

        // Folded name and aliases, built once
        string[] keys;
        public string[] Keys
        {
            get
            {
                if (keys != null) return keys;
                var all = (Name + ";" + Alias).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                return keys = Array.ConvertAll(all, Cities.Fold);
            }
        }

        public bool Abroad(DateTime day) { return Math.Abs(OffsetOn(day) - HomeClock.OffsetOn(day)) > 0.01; }

        public string Tag(DateTime day) { return Zones.Utc(OffsetOn(day)); }

        public bool Same(City o)
        {
            return o != null && o.Name == Name && Math.Abs(o.Lat - Lat) < 0.02 && Math.Abs(o.Lon - Lon) < 0.02;
        }

        public string Save()
        {
            return string.Join("|", Clean(Name), Clean(Area), Country, Lat.ToString("0.####", CultureInfo.InvariantCulture),
                Lon.ToString("0.####", CultureInfo.InvariantCulture), Zone, offset.ToString("0.##", CultureInfo.InvariantCulture));
        }

        static string Clean(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s) sb.Append(c == '|' || char.IsControl(c) ? ' ' : c);
            return sb.ToString().Trim();
        }

        // Null for anything malformed or out of range
        public static City Parse(string text)
        {
            var p = (text ?? "").Split('|');
            double lat, lon, off;
            if (p.Length != 7 || p[0].Trim().Length == 0 || p[0].Length > 80 || p[1].Length > 120) return null;
            if (!Number(p[3], 90, out lat) || !Number(p[4], 180, out lon) || !Number(p[6], 15, out off)) return null;
            return new City(p[0].Trim(), p[1].Trim(), Iso(p[2]), lat, lon, Zones.Valid(p[5]) ? p[5] : "", off);
        }

        static bool Number(string s, double limit, out double v)
        {
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && Math.Abs(v) <= limit;
        }

        static string Iso(string s) { return s != null && s.Length == 2 && char.IsLetter(s[0]) && char.IsLetter(s[1]) ? s.ToUpperInvariant() : ""; }

        // Typed coordinates; zone from nearest place
        public static City FromNumbers(string text)
        {
            var p = text.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            double lat, lon;
            if (p.Length != 2 || !Number(p[0], 90, out lat) || !Number(p[1], 180, out lon)) return null;
            string name = lat.ToString("0.###", CultureInfo.InvariantCulture) + ", " + lon.ToString("0.###", CultureInfo.InvariantCulture);
            string country, zone;
            double standard;
            if (Atlas.Near(lat, lon, out country, out zone, out standard)) return new City(name, "", country, lat, lon, zone, standard);
            // Open sea: clock from longitude
            return new City(name, "", Iso(RegionInfo.CurrentRegion.TwoLetterISORegionName), lat, lon, "", Math.Round(lon / 15));
        }

        // One geocoding hit
        public static City FromHit(object hit)
        {
            string name = Json.Str(hit, "name").Trim();
            double lat = Json.Num(hit, "latitude", double.NaN), lon = Json.Num(hit, "longitude", double.NaN);
            if (name.Length == 0 || name.Length > 80 || !(Math.Abs(lat) <= 90) || !(Math.Abs(lon) <= 180)) return null;
            string country = Iso(Json.Str(hit, "country_code")), zone = Json.Str(hit, "timezone");
            if (!Zones.Valid(zone)) zone = "";
            var area = new List<string>();
            foreach (var part in new[] { Json.Str(hit, "admin1"), Json.Str(hit, "country") })
                if (part.Length > 0 && part.Length < 60 && part != name && !area.Contains(part)) area.Add(part);
            var tz = Zones.Find(zone);
            double off = tz != null ? tz.GetUtcOffset(DateTime.UtcNow).TotalHours : Math.Round(lon / 15);
            return new City(name, string.Join(", ", area.ToArray()), country, lat, lon, zone, off);
        }
    }

    // IANA names to Windows time zones
    static class Zones
    {
        [DllImport("icu.dll", EntryPoint = "ucal_getWindowsTimeZoneID", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        static extern int ToWindows(string id, int length, char[] result, int capacity, ref int status);

        public static bool Valid(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 64) return false;
            foreach (char c in id) if (!char.IsLetterOrDigit(c) && "/_-+. ()".IndexOf(c) < 0) return false;
            return true;
        }

        // Rules newer than older Windows copies
        static readonly string[] Newer =
        {
            "Africa/Casablanca 2026-09-20 0", "Africa/El_Aaiun 2026-09-20 0", "America/Chihuahua 2022-10-30 -6",
            "America/Edmonton 2026-03-08 -6", "America/Inuvik 2026-11-01 -6", "America/Vancouver 2026-03-08 -7", "America/Winnipeg 2026-03-08 -5",
            "Asia/Almaty 2024-03-01 5", "Asia/Qostanay 2024-03-01 5",
        };

        public static bool Pinned(string id, DateTime day, out double hours)
        {
            hours = 0;
            foreach (var row in Newer)
            {
                if (row.Length <= id.Length || row[id.Length] != ' ' || !row.StartsWith(id, StringComparison.Ordinal)) continue;
                var p = row.Split(' ');
                if (day.Date < DateTime.ParseExact(p[1], "yyyy-MM-dd", CultureInfo.InvariantCulture)) return false;
                hours = double.Parse(p[2], CultureInfo.InvariantCulture);
                return true;
            }
            return false;
        }

        // "UTC+5:30"; the sign part alone for ranges
        public static string Utc(double hours) { return "UTC" + Signed(hours); }

        public static string Signed(double hours)
        {
            int m = (int)Math.Round(hours * 60), a = Math.Abs(m);
            string s = (m < 0 ? "-" : "+") + (a / 60).ToString(CultureInfo.InvariantCulture);
            return a % 60 == 0 ? s : s + ":" + (a % 60).ToString("00", CultureInfo.InvariantCulture);
        }

        public static TimeZoneInfo Find(string id)
        {
            if (!Valid(id)) return null;
            try { return TimeZoneInfo.FindSystemTimeZoneById(Windows(id)); }
            catch (Exception) { return null; }
        }

        static string Windows(string id)
        {
            if (id.IndexOf('/') < 0) return id;
            // Unknown or mismatched on Windows
            if (id == "America/Ciudad_Juarez") return "Mountain Standard Time";
            if (id == "America/Ojinaga") return "Central Standard Time";
            if (id == "America/Scoresbysund") return "Greenland Standard Time";
            var buf = new char[128];
            int status = 0, n = ToWindows(id, id.Length, buf, buf.Length, ref status);
            return status > 0 || n <= 0 || n > buf.Length ? id : new string(buf, 0, n);
        }
    }

    static class Cities
    {
        static City Id(string name, double lat, double lon, int offset) { return new City(name, "Indonesia", "ID", lat, lon, "", offset); }

        // Saved by name since the first release
        public static readonly City[] List =
        {
            Id("Banda Aceh", 5.5483, 95.3238, 7), Id("Medan", 3.5952, 98.6722, 7), Id("Padang", -0.9471, 100.4172, 7),
            Id("Pekanbaru", 0.5071, 101.4478, 7), Id("Palembang", -2.9761, 104.7754, 7), Id("Bandar Lampung", -5.4292, 105.261, 7),
            Id("Serang", -6.12, 106.1503, 7), Id("Tangerang", -6.1783, 106.6319, 7), Id("Jakarta", -6.2088, 106.8456, 7),
            Id("Depok", -6.4025, 106.7942, 7), Id("Bogor", -6.595, 106.8166, 7), Id("Bekasi", -6.2383, 106.9756, 7),
            Id("Bandung", -6.9175, 107.6191, 7), Id("Semarang", -6.9667, 110.4167, 7), Id("Yogyakarta", -7.7956, 110.3695, 7),
            Id("Surakarta", -7.5755, 110.8243, 7), Id("Surabaya", -7.2575, 112.7521, 7), Id("Malang", -7.9666, 112.6326, 7),
            Id("Pontianak", -0.0263, 109.3425, 7), Id("Banjarmasin", -3.3186, 114.5944, 8), Id("Balikpapan", -1.2379, 116.8529, 8),
            Id("Samarinda", -0.5022, 117.1536, 8), Id("Denpasar", -8.6705, 115.2126, 8), Id("Mataram", -8.5833, 116.1167, 8),
            Id("Makassar", -5.1477, 119.4327, 8), Id("Manado", 1.4748, 124.8421, 8), Id("Kupang", -10.1772, 123.607, 8),
            Id("Ambon", -3.6954, 128.1814, 9), Id("Jayapura", -2.5916, 140.669, 9),
        };

        public static City Find(string name)
        {
            foreach (var c in List) if (c.Name == name) return c;
            return null;
        }

        // Letters that never decompose
        static readonly char[] Odd = { '\u00f8', '\u0142', '\u0111', '\u0127', '\u0131', '\u00df', '\u00e6', '\u0153', '\u00f0', '\u00fe' };
        static readonly string[] Plain = { "o", "l", "d", "h", "i", "ss", "ae", "oe", "d", "th" };

        // Hyphens, dots, apostrophes: word breaks
        const string Breaks = " -.'`\u2018\u2019\u02BB\u02BC\u2010\u2011\u2013";

        // Case, accents and punctuation ignored
        public static string Fold(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s.Normalize(NormalizationForm.FormD))
            {
                if (Breaks.IndexOf(c) >= 0)
                {
                    if (sb.Length > 0 && sb[sb.Length - 1] != ' ') sb.Append(' ');
                    continue;
                }
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark || !char.IsLetterOrDigit(c)) continue;
                char low = char.ToLowerInvariant(c);
                int at = low < 128 ? -1 : Array.IndexOf(Odd, low);
                if (at < 0) sb.Append(low); else sb.Append(Plain[at]);
            }
            return sb.ToString().Trim();
        }

        // Worker thread only; null when the network failed
        public static List<City> Search(string query, bool english, string country = "")
        {
            string url = "https://geocoding-api.open-meteo.com/v1/search?count=10&format=json&language=" + (english ? "en" : "id") + "&name=" + Uri.EscapeDataString(query.Trim()) +
                (country.Length == 2 ? "&countryCode=" + Uri.EscapeDataString(country) : "");
            var r = Fetch.Send("GET", url, null, null, 128 * 1024, 10000);
            return r.Ok ? Read(r.Text) : null;
        }

        public static List<City> Read(string json)
        {
            object root;
            try { root = Json.Parse(json); } catch (Exception) { return null; }
            var found = new List<City>();
            foreach (var h in Json.Arr(root, "results"))
            {
                // Settlements only: no peaks, rivers, airports
                string kind = Json.Str(h, "feature_code");
                if (kind.Length > 0 && !kind.StartsWith("PPL", StringComparison.Ordinal) && !kind.StartsWith("ADM", StringComparison.Ordinal)) continue;
                var p = City.FromHit(h);
                if (p != null && !found.Exists(x => x.Same(p))) found.Add(p);
            }
            return found;
        }
    }

    // Laptop clock and zone, replaceable in pilots
    static class HomeClock
    {
        public static Func<DateTime> Fake = null;
        public static TimeZoneInfo FakeZone = null;

        public static TimeZoneInfo Zone { get { return FakeZone ?? TimeZoneInfo.Local; } }
        public static DateTime UtcNow { get { return Fake == null ? DateTime.UtcNow : Fake(); } }
        public static DateTime Now { get { return Fake == null && FakeZone == null ? DateTime.Now : FromUtc(UtcNow); } }

        public static DateTime FromUtc(DateTime utc) { return TimeZoneInfo.ConvertTimeFromUtc(utc, Zone); }

        public static DateTime ToUtc(DateTime local)
        {
            return FakeZone == null ? local.ToUniversalTime() : TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), FakeZone);
        }

        public static double OffsetOn(DateTime day) { return Zone.GetUtcOffset(DateTime.SpecifyKind(day.Date.AddHours(12), DateTimeKind.Unspecified)).TotalHours; }
    }
}
