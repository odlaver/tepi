using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Tepi
{
    // Spoken repeating reminders
    partial class Island
    {
        static readonly Regex RepeatAsk = new Regex(@"\b(tiap|setiap|every|daily|weekdays)\b", RegexOptions.IgnoreCase);
        static readonly Regex RepeatDaily = new Regex(@"\b((tiap|setiap)\s+hari(?!\s+(kerja|senin|selasa|rabu|kamis|jumat|jum'at|sabtu|minggu))|every\s*day|daily|harian)\b", RegexOptions.IgnoreCase);
        static readonly Regex RepeatWork = new Regex(@"\b((tiap|setiap)\s+hari\s+kerja|every\s+weekday|weekdays)\b", RegexOptions.IgnoreCase);
        static readonly Regex RepeatDay = new Regex(@"\b(((tiap|setiap)\s+(hari\s+)?(senin|selasa|rabu|kamis|jumat|jum'at|sabtu))|((tiap|setiap)\s+hari\s+(minggu))|(every\s+(monday|tuesday|wednesday|thursday|friday|saturday|sunday)))\b", RegexOptions.IgnoreCase);
        static readonly Regex RepeatDate = new Regex(@"\b((tiap|setiap)(\s+bulan)?\s+(tanggal|tgl)\s+(\d{1,2})|every\s+month\s+on\s+(?:the\s+)?(\d{1,2})(?:st|nd|rd|th)?)\b", RegexOptions.IgnoreCase);
        static readonly Regex RepeatMore = new Regex(@"^\s*(,\s*dan|,\s*and|,|dan|and|&|sampai|hingga|to|through|-)?\s*(?:hari\s+)?(senin|selasa|rabu|kamis|jumat|jum'at|sabtu|minggu|monday|tuesday|wednesday|thursday|friday|saturday|sunday)\b", RegexOptions.IgnoreCase);
        static readonly string[] RepeatNames = { "senin|monday", "selasa|tuesday", "rabu|wednesday", "kamis|thursday", "jumat|jum'at|friday", "sabtu|saturday", "minggu|sunday" };

        static int RepeatIndex(string day) { return Array.FindIndex(RepeatNames, n => Array.IndexOf(n.Split('|'), day.ToLowerInvariant()) >= 0); }

        // Null when the sentence is unsupported
        static IbadahItem RepeatItem(string rest)
        {
            var it = new IbadahItem { General = true };
            Match m;
            int used = 0;
            if ((m = RepeatDate.Match(rest)).Success)
            {
                int date = int.Parse(m.Groups[5].Success ? m.Groups[5].Value : m.Groups[6].Value);
                if (date < 1 || date > 31) return null;
                it.MonthDay = date;
            }
            else if ((m = RepeatWork.Match(rest)).Success) it.Days = IbadahItem.Weekdays;
            else if ((m = RepeatDay.Match(rest)).Success)
            {
                var words = m.Value.Split(' ');
                int day = RepeatIndex(words[words.Length - 1]);
                it.Days = 1 << day;
                // "senin dan kamis", "senin sampai jumat"
                Match more;
                while ((more = RepeatMore.Match(rest.Substring(m.Index + m.Length + used))).Success)
                {
                    int next = RepeatIndex(more.Groups[2].Value);
                    string join = more.Groups[1].Value.ToLowerInvariant();
                    if (join == "sampai" || join == "hingga" || join == "to" || join == "through" || join == "-")
                        for (; day != next; day = (day + 1) % 7) it.Days |= 1 << day;
                    it.Days |= 1 << next;
                    day = next;
                    used += more.Length;
                }
            }
            else if (!(m = RepeatDaily.Match(rest)).Success) return null;
            string left = rest.Remove(m.Index, m.Length + used);
            var c = ClockWhen.Match(left);
            if (!c.Success || c.Groups[1].Value.Length > 0) return null;
            int h = int.Parse(c.Groups[4].Value), min = c.Groups[5].Success && c.Groups[5].Value.Length > 0 ? int.Parse(c.Groups[5].Value) : 0;
            string part = c.Groups[6].Value.ToLowerInvariant();
            if (h > 23 || min > 59) return null;
            // "jam 12 malam" is midnight, "jam 2 malam" is 02.00
            if (part == "malam" && h == 12) h = 0;
            else if ((part == "sore" || part == "pm" || (part == "malam" && h > 4)) && h < 12) h += 12;
            else if (part == "siang" && h < 11) h += 12;
            else if ((part == "pagi" || part == "am") && h == 12) h = 0;
            it.Minute = h * 60 + min;
            string what = Tidy(left.Remove(c.Index, c.Length));
            if (what.Length == 0) what = Lang.T("Pengingat");
            it.Name = char.ToUpper(what[0]) + what.Substring(1).Replace("|", " ");
            if (it.Name.Length > 40) it.Name = it.Name.Substring(0, 40).TrimEnd();
            return it;
        }

        OfflinePlan RepeatPlan(string rest)
        {
            var it = RepeatItem(rest);
            if (it == null)
                return Plan(Ink.IcoBell, Lang.T("Pengingat rutin belum dibuat"), delegate
                {
                    return Said(Lang.T("Pengingat rutin perlu jam dan hari, misalnya: ingatkan minum obat tiap hari jam 8. Pilihan lain ada di Pengaturan, Lokasi dan pengingat."));
                });
            string when = it.DaysText() + " · " + it.Hm;
            return Plan(Ink.IcoBell, Lang.F("Pengingat rutin: {0}, {1}", it.Name, when), delegate
            {
                var list = new List<IbadahItem>(Ibadah());
                if (list.Count >= IbadahMax) return Said(Lang.F("Sudah {0} pengingat. Hapus satu dulu di Pengaturan, Lokasi dan pengingat.", IbadahMax));
                list.Add(it);
                SaveIbadah(list);
                return Did(Ink.IcoBell, Lang.F("Pengingat rutin disimpan: {0}, {1}", it.Name, when));
            });
        }
    }
}
