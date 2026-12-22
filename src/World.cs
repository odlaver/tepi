using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace Tepi
{
    // One country in the offline table
    sealed class Nation
    {
        public string Code, English, Name;
        public string[] Langs;
        // Zones its listed places use
        public int[] Zones;
        // Folded names the search accepts
        public string[] Keys;
    }

    // Offline countries and cities, header only
    sealed class Atlas
    {
        public string[] Zones;
        public double[] Standard;
        public readonly List<Nation> Nations = new List<Nation>();

        public Nation Find(string code)
        {
            foreach (var n in Nations) if (n.Code == code) return n;
            return null;
        }

        static StreamReader Reader()
        {
            var raw = Assembly.GetExecutingAssembly().GetManifestResourceStream("kota.gz");
            return new StreamReader(new GZipStream(raw, CompressionMode.Decompress), Encoding.UTF8);
        }

        // Throws on missing or damaged table
        public static Atlas Open()
        {
            using (var r = Reader()) return Header(r);
        }

        static Atlas Header(TextReader r)
        {
            if (r.ReadLine() != "kota 1") throw new InvalidDataException("kota.gz");
            var a = new Atlas();
            int n = Int(r.ReadLine());
            a.Zones = new string[n];
            a.Standard = new double[n];
            for (int i = 0; i < n; i++)
            {
                var p = r.ReadLine().Split('|');
                a.Zones[i] = p[0];
                a.Standard[i] = double.Parse(p[1], CultureInfo.InvariantCulture);
            }
            n = Int(r.ReadLine());
            for (int i = 0; i < n; i++)
            {
                var p = r.ReadLine().Split('|');
                a.Nations.Add(new Nation
                {
                    Code = p[0], English = p[1], Name = p[1], Langs = p[2].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries),
                    Zones = Array.ConvertAll(p[3].Split(','), Int),
                });
            }
            return a;
        }

        static int Int(string s) { return int.Parse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture); }

        // Nearest listed place within 3 degrees
        public static bool Near(double lat, double lon, out string country, out string zone, out double standard)
        {
            country = zone = "";
            standard = 0;
            double best = 9, across = Math.Cos(lat * Math.PI / 180);
            try
            {
                using (var r = Reader())
                {
                    var a = Header(r);
                    string line;
                    while ((line = r.ReadLine()) != null && line.Length > 0)
                    {
                        var head = line.Substring(1).Split('|');
                        var nation = a.Find(head[0]);
                        for (int i = Int(head[2]); i > 0; i--) r.ReadLine();
                        var origin = r.ReadLine().Split('|');
                        int y0 = Int(origin[0]), x0 = Int(origin[1]);
                        for (int i = Int(head[3]); i > 0; i--)
                        {
                            var p = r.ReadLine().Split('|');
                            double y = (y0 + Int(p[1])) / 100.0 - lat;
                            if (y * y >= best) continue;
                            double x = Math.IEEERemainder((x0 + Int(p[2])) / 100.0 - lon, 360) * across, d = x * x + y * y;
                            if (d >= best) continue;
                            best = d;
                            int z = nation.Zones[p.Length > 4 && p[4].Length > 0 ? Int(p[4]) : 0];
                            country = nation.Code;
                            zone = a.Zones[z];
                            standard = a.Standard[z];
                        }
                    }
                }
            }
            catch (Exception ex) { Log.Write("kota: " + ex.GetType().Name); }
            return zone.Length > 0;
        }

        // One country's places, largest first
        public List<City> Places(string code, out int capital)
        {
            capital = 0;
            var found = new List<City>();
            var nation = Find(code);
            if (nation == null) return found;
            using (var r = Reader())
            {
                string line, mark = "=" + code + "|";
                while ((line = r.ReadLine()) != null && !line.StartsWith(mark, StringComparison.Ordinal)) { }
                if (line == null) return found;
                var head = line.Split('|');
                capital = Int(head[1]);
                var regions = new string[Int(head[2])];
                int n = Int(head[3]);
                for (int i = 0; i < regions.Length; i++) regions[i] = r.ReadLine();
                var origin = r.ReadLine().Split('|');
                int lat = Int(origin[0]), lon = Int(origin[1]);
                for (int i = 0; i < n; i++)
                {
                    var p = r.ReadLine().Split('|');
                    int zone = nation.Zones[p.Length > 4 && p[4].Length > 0 ? Int(p[4]) : 0];
                    string area = p.Length > 3 && p[3].Length > 0 ? regions[Int(p[3])] : "";
                    var c = new City(p[0], area, code, (lat + Int(p[1])) / 100.0, (lon + Int(p[2])) / 100.0, Zones[zone], Standard[zone]);
                    if (p.Length > 5) c.Alias = p[5];
                    found.Add(c);
                }
            }
            if (code == "ID") Listed(found);
            return found;
        }

        // Keep spots saved by older versions
        static void Listed(List<City> found)
        {
            foreach (var known in Cities.List)
            {
                int at = found.FindIndex(c => c.Name == known.Name && Math.Abs(c.Lat - known.Lat) < 0.4 && Math.Abs(c.Lon - known.Lon) < 0.4);
                if (at < 0) { found.Add(known); continue; }
                var c0 = found[at];
                found[at] = new City(known.Name, c0.Area, "ID", known.Lat, known.Lon, c0.Zone, c0.OffsetOn(DateTime.Today)) { Alias = c0.Alias };
            }
        }

        public City Suggest(string code)
        {
            int capital;
            var places = Places(code, out capital);
            return Suggest(places, capital);
        }

        // Largest place on laptop zone, else capital
        public City Suggest(List<City> places, int capital)
        {
            if (places.Count == 0) return null;
            var here = HomeClock.Zone;
            var seen = new Dictionary<string, int>();
            City alike = null;
            foreach (var c in places)
            {
                int fit;
                if (!seen.TryGetValue(c.Zone, out fit))
                {
                    var z = Tepi.Zones.Find(c.Zone);
                    fit = z != null && z.Id == here.Id && Fits(c) ? 2 : Fits(c) ? 1 : 0;
                    seen[c.Zone] = fit;
                }
                if (fit == 2) return c;
                if (fit == 1 && alike == null) alike = c;
            }
            return alike ?? places[capital];
        }

        // Same clock as laptop all year
        public static bool Fits(City c)
        {
            int year = HomeClock.Now.Year;
            DateTime jan = new DateTime(year, 1, 15), jul = new DateTime(year, 7, 15);
            return c.OffsetOn(jan) == HomeClock.OffsetOn(jan) && c.OffsetOn(jul) == HomeClock.OffsetOn(jul);
        }
    }

    static class World
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern int GetUserDefaultGeoName([Out] char[] name, int count);

        [DllImport("icu.dll", CallingConvention = CallingConvention.Cdecl)]
        static extern int uloc_getDisplayCountry([MarshalAs(UnmanagedType.LPStr)] string locale, [MarshalAs(UnmanagedType.LPStr)] string display,
            [Out, MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.U2)] char[] result, int capacity, ref int status);

        // Country set in Windows; replaceable in pilots
        public static Func<string> Home = ReadHome;

        static string ReadHome()
        {
            try
            {
                var buf = new char[16];
                if (GetUserDefaultGeoName(buf, buf.Length) == 3 && char.IsLetter(buf[0]) && char.IsLetter(buf[1])) return new string(buf, 0, 2).ToUpperInvariant();
            }
            catch (EntryPointNotFoundException) { }
            try { return RegionInfo.CurrentRegion.TwoLetterISORegionName.ToUpperInvariant(); }
            catch (ArgumentException) { return ""; }
        }

        // Null when ICU has no name
        public static string CountryName(string code, string language)
        {
            try
            {
                var buf = new char[128];
                int status = 0, n = uloc_getDisplayCountry("_" + code, language, buf, buf.Length, ref status);
                if (status > 0 || n <= 0 || n > buf.Length) return null;
                var s = new string(buf, 0, n);
                return s == code ? null : s;
            }
            catch (DllNotFoundException) { return null; }
            catch (EntryPointNotFoundException) { return null; }
        }

        // Everyday spellings ICU does not give
        static readonly string[] Spoken =
        {
            "AE uae,uea,emirat,emirates", "BA bosnia", "BN brunei darussalam", "CD zaire,drc,rd kongo,kongo kinshasa", "CG kongo brazzaville",
            "CI pantai gading,ivory coast", "CN cina,china,tiongkok,rrc,rrt", "CV cape verde,tanjung verde", "CZ czech republic,ceko,republik ceko",
            "FR perancis,prancis", "GB uk,inggris,britania,britania raya,britain,great britain,england,skotlandia,scotland,wales", "KP korut", "KR korea,korsel",
            "KZ kazakstan", "LB libanon", "MK macedonia,makedonia", "MM burma,birma", "NL holland,belanda", "PG png", "PH filipina", "PS palestine,palestina",
            "RU russia,rusia", "SA saudi,ksa", "SZ swaziland,eswatini", "TH muangthai", "TL east timor,timor timur,timor leste", "TR turkey,turki", "US usa,america,amerika",
            "VA vatikan,vatican", "VN viet nam",
        };

        // Localized names plus search keys
        public static void Label(Atlas a, string language)
        {
            var words = new List<string>();
            foreach (var n in a.Nations)
            {
                n.Name = CountryName(n.Code, language) ?? n.English;
                words.Clear();
                Key(words, n.Name);
                Key(words, n.English);
                Key(words, CountryName(n.Code, "en"));
                Key(words, CountryName(n.Code, "id"));
                foreach (var own in n.Langs) Key(words, CountryName(n.Code, own));
                foreach (var row in Spoken)
                    if (row.StartsWith(n.Code + " ", StringComparison.Ordinal))
                        foreach (var other in row.Substring(3).Split(',')) Key(words, other);
                n.Keys = words.ToArray();
            }
        }

        static void Key(List<string> into, string name)
        {
            if (name == null) return;
            string k = Cities.Fold(name);
            if (k.Length > 0 && !into.Contains(k)) into.Add(k);
        }

        // Code or full name, starts, words, parts
        public static int Rank(Nation n, string folded)
        {
            if (folded.Length == 2 && folded == n.Code.ToLowerInvariant()) return 0;
            int best = 9;
            foreach (var k in n.Keys) best = Math.Min(best, Match(k, folded));
            return best;
        }

        public static int Match(string key, string folded)
        {
            if (key.StartsWith(folded, StringComparison.Ordinal)) return key.Length == folded.Length ? 0 : 1;
            if (key.IndexOf(" " + folded, StringComparison.Ordinal) >= 0) return 2;
            if (folded.Length < 2) return 9;
            // Spacing differs: compare without spaces
            if (key.IndexOf(' ') >= 0 || folded.IndexOf(' ') >= 0)
            {
                string tight = folded.Replace(" ", "");
                for (int at = 0; at >= 0; )
                {
                    string rest = key.Substring(at).Replace(" ", "");
                    if (rest.StartsWith(tight, StringComparison.Ordinal)) return at > 0 ? 2 : rest.Length == tight.Length ? 0 : 1;
                    at = key.IndexOf(' ', at);
                    if (at >= 0) at++;
                }
            }
            return key.IndexOf(folded, StringComparison.Ordinal) >= 0 ? 3 : 9;
        }

        // Suggested city, null if unknown
        public static City Suggest()
        {
            try
            {
                var a = Atlas.Open();
                string home = Home();
                var mine = a.Suggest(home);
                if (mine != null && Atlas.Fits(mine)) return mine;
                // Foreign Windows region: try Indonesia
                var older = home == "ID" ? null : a.Suggest("ID");
                return older != null && Atlas.Fits(older) ? older : mine;
            }
            catch (Exception ex) { Log.Write("kota: " + ex.GetType().Name); return null; }
        }
    }
}
