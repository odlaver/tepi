using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace Tepi
{
    // One dated countdown of the user's
    class Tanggal
    {
        public string Name = "";
        public DateTime Date;
        public bool Monthly;

        // name|yyyy-MM-dd|monthly
        public string Pack() { return Name.Replace("|", " ") + "|" + Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "|" + (Monthly ? "1" : "0"); }

        public static Tanggal Unpack(string s)
        {
            var f = s.Split('|');
            DateTime date;
            if (f.Length < 3 || f[0].Trim().Length == 0 || !DateTime.TryParseExact(f[1], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date)) return null;
            return new Tanggal { Name = f[0].Trim(), Date = date, Monthly = f[2] == "1" };
        }

        // Days until it; -1 once passed
        public int DaysFrom(DateTime today)
        {
            today = today.Date;
            if (!Monthly) return Date < today ? -1 : (int)(Date - today).TotalDays;
            var next = InMonth(today.Year, today.Month, Date.Day);
            if (next < today)
            {
                var later = today.AddMonths(1);
                next = InMonth(later.Year, later.Month, Date.Day);
            }
            return (int)(next - today).TotalDays;
        }

        // Short months use their last day
        public static DateTime InMonth(int year, int month, int day) { return new DateTime(year, month, Math.Min(day, DateTime.DaysInMonth(year, month))); }
    }

    partial class Island
    {
        const int TanggalMax = 8, TanggalDays = 366;
        List<Tanggal> tanggal;

        internal List<Tanggal> Tanggals()
        {
            if (tanggal != null) return tanggal;
            tanggal = new List<Tanggal>();
            int n = Math.Min(TanggalMax, settings.GetInt("tanggal.count", 0));
            for (int i = 0; i < n; i++)
            {
                var it = Tanggal.Unpack(settings.Get("tanggal." + i, ""));
                if (it != null) tanggal.Add(it);
            }
            return tanggal;
        }

        // Passed dates leave on save
        internal void SaveTanggal(List<Tanggal> list)
        {
            var today = HomeClock.Now.Date;
            var keep = list.FindAll(t => t.DaysFrom(today) >= 0);
            if (keep.Count > TanggalMax) keep.RemoveRange(TanggalMax, keep.Count - TanggalMax);
            int old = Math.Min(100, settings.GetInt("tanggal.count", 0));
            for (int i = 0; i < old; i++) settings.Remove("tanggal." + i);
            for (int i = 0; i < keep.Count; i++) settings.Set("tanggal." + i, keep[i].Pack());
            settings.Set("tanggal.count", keep.Count);
            settings.Save();
            tanggal = keep;
            Kick();
        }

        // Closest within a year, else null
        static Tanggal NearestDate(List<Tanggal> list, DateTime today, out int days)
        {
            Tanggal best = null;
            days = 0;
            foreach (var t in list)
            {
                int d = t.DaysFrom(today);
                if (d < 0 || d > TanggalDays || (best != null && d >= days)) continue;
                best = t;
                days = d;
            }
            return best;
        }

        bool HasOwnDate()
        {
            int days;
            return NearestDate(Tanggals(), HomeClock.Now, out days) != null;
        }

        // Names stay private while sharing
        string DateName(Tanggal t) { return Sharing ? Lang.T("Hitung mundur") : t.Name; }

        // Ringkasan card without class or task
        void DrawDateCard(RectangleF r)
        {
            int days;
            var t = NearestDate(Tanggals(), HomeClock.Now, out days);
            if (t == null) return;
            CardBase(r, "homeDate", HomeCard.Class, delegate { OpenPrefs("idle"); });
            CardCaption(r, Ink.IcoCalendar, Lang.T("Hitung mundur"));
            p.Text(DaysLeft(days, true), Ink.Display(20f), days <= 1 ? p.T.AccentText : p.T.Text, r.X + 16, r.Y + 50, r.Width - 30, StringAlignment.Near);
            p.Text(DateName(t), Ink.Small(11.5f), p.T.Sub, r.X + 16, r.Y + 72, r.Width - 30, StringAlignment.Near);
        }
    }
}
