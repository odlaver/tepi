using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Tepi
{
    // Spoken repeating reminders
    partial class Island
    {
        static readonly Regex RepeatAsk = new Regex(@"\b(tiap|setiap|every|daily|weekdays|harian|bulanan|mingguan)\b", RegexOptions.IgnoreCase);
        static readonly Regex RepeatDaily = new Regex(@"\b((tiap|setiap)\s+hari(?!\s+(kerja|senin|selasa|rabu|kamis|jumat|jum'at|sabtu|minggu))|every\s*day|daily|harian)\b", RegexOptions.IgnoreCase);
        static readonly Regex RepeatWork = new Regex(@"\b((tiap|setiap)\s+hari\s+kerja|every\s+weekday|weekdays)\b", RegexOptions.IgnoreCase);
        static readonly Regex RepeatDay = new Regex(@"\b(((tiap|setiap)\s+(hari\s+)?(senin|selasa|rabu|kamis|jumat|jum'at|sabtu))|((tiap|setiap)\s+hari\s+(minggu))|(every\s+(monday|tuesday|wednesday|thursday|friday|saturday|sunday)))\b", RegexOptions.IgnoreCase);
        static readonly Regex RepeatDate = new Regex(@"\b((tiap|setiap)(\s+bulan)?\s+(tanggal|tgl)\s+(\d{1,2})|every\s+month\s+on\s+(?:the\s+)?(\d{1,2})(?:st|nd|rd|th)?)\b", RegexOptions.IgnoreCase);
        static readonly string[] RepeatNames = { "senin|monday", "selasa|tuesday", "rabu|wednesday", "kamis|thursday", "jumat|jum'at|friday", "sabtu|saturday", "minggu|sunday" };

        // Null when the sentence is unsupported
        static IbadahItem RepeatItem(string rest)
        {
            var it = new IbadahItem { General = true };
            Match m;
            if ((m = RepeatDate.Match(rest)).Success)
            {
                int date = int.Parse(m.Groups[5].Success ? m.Groups[5].Value : m.Groups[6].Value);
                if (date < 1 || date > 31) return null;
                it.MonthDay = date;
            }
            else if ((m = RepeatWork.Match(rest)).Success) it.Days = IbadahItem.Weekdays;
            else if ((m = RepeatDay.Match(rest)).Success)
            {
                var words = m.Value.ToLowerInvariant().Split(' ');
                string day = words[words.Length - 1];
                for (int i = 0; i < 7; i++)
                    if (Array.IndexOf(RepeatNames[i].Split('|'), day) >= 0) it.Days = 1 << i;
            }
            else if (!(m = RepeatDaily.Match(rest)).Success) return null;
            string left = rest.Remove(m.Index, m.Length);
            var c = ClockWhen.Match(left);
            if (!c.Success || c.Groups[1].Value.Length > 0) return null;
            int h = int.Parse(c.Groups[4].Value), min = c.Groups[5].Success && c.Groups[5].Value.Length > 0 ? int.Parse(c.Groups[5].Value) : 0;
            string part = c.Groups[6].Value.ToLowerInvariant();
            if (h > 23 || min > 59) return null;
            if ((part == "sore" || part == "malam" || part == "pm") && h < 12) h += 12;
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
