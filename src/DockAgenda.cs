using System;

namespace Tepi
{
    // Next event today for the Dock calendar
    partial class Island
    {
        // Classes are sorted by day, then time
        internal ClassSlot AgendaNow()
        {
            var list = classes;
            // Sharing: date only, no titles
            if (list == null || Sharing) return null;
            var now = DateTime.Now;
            var today = now.Date;
            foreach (var c in list)
            {
                if (c.Start.Date > today) break;
                if (c.Cancelled || c.AllDay || c.Start.Date != today || c.End <= now) continue;
                return c;
            }
            return null;
        }

        // Redraws on date or event change
        internal string AgendaSig()
        {
            var c = AgendaNow();
            string day = DateTime.Today.Ticks.ToString();
            return c == null ? day : day + c.Title + c.Start.Ticks + (c.Start <= DateTime.Now);
        }
    }
}
