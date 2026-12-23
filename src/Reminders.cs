using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tepi
{
    enum RemindKind { None, Drink, Eyes, Stretch }

    // Pengingat: prayer, water, eyes, moving
    partial class Island
    {
        [StructLayout(LayoutKind.Sequential)]
        struct LASTINPUTINFO { public uint cbSize, dwTime; }
        [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO info);

        static double IdleSeconds()
        {
            var li = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO)) };
            if (!GetLastInputInfo(ref li)) return 0;
            return (uint)(Environment.TickCount - (int)li.dwTime) / 1000.0;
        }

        DateTime[] prayToday;
        DateTime prayDay = DateTime.MinValue;
        int prayAnnounced = -1, prayWarned = -1;
        DateTime activeSinceUtc = DateTime.UtcNow, lastDrinkUtc = DateTime.UtcNow, lastEyesUtc = DateTime.UtcNow, lastStretchUtc = DateTime.UtcNow, snoozeUntilUtc = DateTime.MinValue;
        DateTime restUntilUtc = DateTime.MinValue;
        RemindKind remindShown;

        bool PrayOn { get { return settings.GetBool("pray", false) && PrayCity() != null; } }

        City cityNow;
        string placeName = "", placeMore = "";

        // Chosen city, listed or searched
        public City PrayCity()
        {
            string name = settings.Get("pray.city", ""), more = settings.Get("pray.place", "");
            if (name == placeName && more == placeMore) return cityNow;
            placeName = name;
            placeMore = more;
            var p = City.Parse(more);
            return cityNow = p != null && p.Name == name ? p : Cities.Find(name);
        }

        public void UseCity(City p)
        {
            var listed = Cities.Find(p.Name);
            bool known = listed != null && listed.Same(p);
            if (!known) p = City.Parse(p.Save());
            if (p == null) return;
            settings.Set("pray.city", p.Name);
            if (known) settings.Remove("pray.place"); else settings.Set("pray.place", p.Save());
            settings.Save();
            weather = null;
            weatherAskedUtc = DateTime.MinValue;
            autoDarkNext = DateTime.MinValue;
            PrayChanged();
        }

        public void PrayChanged()
        {
            prayToday = null;
            Kick();
        }

        // Chosen authority, else the country's own
        public PrayMethod Method
        {
            get
            {
                var c = PrayCity();
                return PrayMethod.Find(settings.Get("pray.method", "")) ?? PrayMethod.ForCountry(c == null ? "" : c.Country);
            }
        }

        public bool Hanafi
        {
            get
            {
                string v = settings.Get("pray.asr", "");
                var c = PrayCity();
                return v == "hanafi" || (v != "standar" && c != null && PrayMethod.HanafiCountry(c.Country));
            }
        }

        readonly string[] prayHm = new string[6];
        string prayTomorrowHm = "", todayKey = "", prayAbroad = "";
        City prayFor;
        TimeZoneInfo prayZone;
        DateTime prayTomorrow, todayKeyDay;

        // City clock times, kept for reformatting
        DateTime[] prayWall;
        DateTime prayWallNext;

        // City day as UTC instants, cached
        DateTime[] Prayers()
        {
            var city = PrayCity();
            if (city == null) return null;
            DateTime now = HomeClock.UtcNow, there = city.ClockAt(now), today = there.Date;
            bool same = prayToday != null && ReferenceEquals(city, prayFor) && ReferenceEquals(prayZone, HomeClock.Zone);
            if (same && (prayDay == today || (prayDay == today.AddDays(-1) && prayToday[5] > now))) return prayToday;
            var method = Method;
            bool hanafi = Hanafi;
            var day = today;
            // Far north, Isya can land after midnight
            if (there.Hour < 4 && city.Here(city.Prayers(today.AddDays(-1), method, hanafi)[5], today.AddDays(-1)) > now) day = today.AddDays(-1);
            var times = city.Prayers(day, method, hanafi);
            var next = city.Prayers(day.AddDays(1), method, hanafi)[0];
            // Show city time, compare instants
            prayWall = (DateTime[])times.Clone();
            prayWallNext = next;
            PrayText();
            for (int i = 0; i < 6; i++) times[i] = city.Here(times[i], day);
            // A new zone alone never rings twice
            if (prayToday == null || !ReferenceEquals(city, prayFor) || day != prayDay) prayAnnounced = prayWarned = -1;
            prayTomorrow = city.Here(next, day.AddDays(1));
            prayAbroad = city.Abroad(day) ? city.Tag(day) : "";
            prayToday = times;
            prayDay = day;
            prayFor = city;
            prayZone = HomeClock.Zone;
            prayLeftKey = prayTailKey = -1;
            return prayToday;
        }

        void PrayText()
        {
            if (prayWall == null) return;
            for (int i = 0; i < 6; i++) prayHm[i] = Fmt.Hm(prayWall[i]);
            prayTomorrowHm = Fmt.Hm(prayWallNext);
        }

        // City clock text for next prayer
        string PrayClock(int i, DateTime at) { return at == prayTomorrow ? prayTomorrowHm : prayHm[i]; }

        // Next prayer; after Isya, tomorrow's Subuh
        int NextPrayer(out DateTime at)
        {
            at = DateTime.MaxValue;
            var times = Prayers();
            if (times == null) return -1;
            var now = HomeClock.UtcNow;
            for (int i = 0; i < 6; i++)
                if (i != 1 && times[i] > now) { at = times[i]; return i; }
            at = prayTomorrow;
            return 0;
        }

        // Day stamp built once per day
        string TodayKey()
        {
            if (todayKeyDay != DateTime.Today)
            {
                todayKeyDay = DateTime.Today;
                todayKey = todayKeyDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }
            return todayKey;
        }

        int DrinkCount()
        {
            if (settings.Get("drink.day", "") != TodayKey()) return 0;
            return settings.GetInt("drink.count", 0);
        }

        int DrinkGoal { get { return Math.Max(1, Math.Min(20, settings.GetInt("drink.goal", 8))); } }

        void Drank()
        {
            settings.Set("drink.day", TodayKey());
            settings.Set("drink.count", DrinkCount() + 1);
            settings.Save();
            lastDrinkUtc = DateTime.UtcNow;
            if (toast != null && toast.View == View.Remind) DismissToast();
            Kick();
        }

        void Snooze(int minutes)
        {
            if (toast != null && toast.View == View.Remind && toast.Data is RemindKind) Snooze(minutes, (RemindKind)toast.Data);
            else snoozeUntilUtc = DateTime.UtcNow.AddMinutes(minutes);
        }

        // Due again at that time
        void Snooze(int minutes, RemindKind k)
        {
            snoozeUntilUtc = DateTime.UtcNow.AddMinutes(minutes);
            if (k == RemindKind.Drink) lastDrinkUtc = snoozeUntilUtc.AddMinutes(-DrinkGap);
            if (k == RemindKind.Stretch) lastStretchUtc = snoozeUntilUtc.AddMinutes(-StretchGap);
            if (toast != null && toast.View == View.Remind) DismissToast();
        }

        int DrinkGap { get { return Math.Max(15, settings.GetInt("drink.every", 60)); } }

        int StretchGap { get { return Math.Max(30, settings.GetInt("stretch.every", 60)); } }

        // Each clock tick
        bool RemindTick(DateTime nowUtc)
        {
            bool redraw = false;
            var now = HomeClock.Now;
            // In use: input within 5 minutes
            double idle = IdleSeconds();
            if (idle > 300) { activeSinceUtc = nowUtc; lastEyesUtc = nowUtc; lastStretchUtc = nowUtc; }
            if (PrayOn)
            {
                var times = Prayers();
                int before = Math.Max(0, settings.GetInt("pray.before", 10));
                for (int i = 0; i < 6; i++)
                {
                    if (i == 1) continue;
                    if (before > 0 && prayWarned < i && nowUtc >= times[i].AddMinutes(-before) && nowUtc < times[i])
                    {
                        prayWarned = i;
                        redraw |= ShowWorship(i, false, settings.Get("sound.pray.before", ""));
                    }
                    if (prayAnnounced < i && nowUtc >= times[i] && nowUtc < times[i].AddMinutes(10))
                    {
                        prayAnnounced = prayWarned = i;
                        redraw |= ShowWorship(i, true, settings.Get("sound.pray", ""));
                    }
                }
            }
            redraw |= IbadahTick(now, idle <= 120, dormant);
            // Nudges wait: away, fullscreen, or quiet
            if (idle > 120 || fullscreen || Quiet || PrompterOn || nowUtc < snoozeUntilUtc || toast != null) return redraw;
            int hour = now.Hour;
            if (settings.GetBool("drink", false) && hour >= 7 && hour < 22 && DrinkCount() < DrinkGoal &&
                (nowUtc - lastDrinkUtc).TotalMinutes >= DrinkGap)
                return Nudge(RemindKind.Drink, ref lastDrinkUtc);
            if (settings.GetBool("eyes", false) && (nowUtc - lastEyesUtc).TotalMinutes >= 20)
                return Nudge(RemindKind.Eyes, ref lastEyesUtc);
            if (settings.GetBool("stretch", false) && (nowUtc - lastStretchUtc).TotalMinutes >= StretchGap)
                return Nudge(RemindKind.Stretch, ref lastStretchUtc);
            return redraw;
        }

        bool Nudge(RemindKind kind, ref DateTime last)
        {
            last = DateTime.UtcNow;
            remindShown = kind;
            var t = ShowToast(View.Remind, 20, 2, true);
            if (t == null) return false;
            t.Data = kind;
            t.Hold = true;
            PlayRemind(settings.Get("sound." + WellKeys[(int)kind - 1], ""));
            if (kind == RemindKind.Eyes) restUntilUtc = DateTime.UtcNow.AddSeconds(20);
            if (!Anim.Reduced) topGap.Velocity += 80;
            return true;
        }

        // Compact views

        const char IcoPray = '\uE708';
        static readonly string[] Secs = MakeSecs();
        readonly Roller prayRoller = new Roller(), eyesRoller = new Roller();
        Action actCity, actPraySwitch, actDrinkPlus, actLater, actRemindOk, actRemindDone;
        readonly Action[] wellActs = new Action[3];
        Func<DateTime, double> prayLeftPaint, eyesLeftPaint;
        Action<DateTime> eyesRingPaint;
        static readonly string[] WellKeys = { "drink", "eyes", "stretch" }, WellIds = { "swdrink", "sweyes", "swstretch" };

        static string[] MakeSecs()
        {
            var s = new string[21];
            for (int i = 0; i < s.Length; i++) s[i] = i.ToString(CultureInfo.InvariantCulture);
            return s;
        }

        // Delegates built once, never per frame
        void RemindActs()
        {
            if (actCity != null) return;
            actCity = CityMenu;
            actPraySwitch = delegate
            {
                if (PrayCity() == null) { CityMenu(); return; }
                settings.Toggle("pray", false);
                Kick();
            };
            actDrinkPlus = Drank;
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                wellActs[i] = delegate { ToggleWell(k); };
            }
            actLater = delegate { Snooze(15); };
            actRemindOk = delegate
            {
                if (toast != null && toast.Data is RemindKind && (RemindKind)toast.Data == RemindKind.Drink) Drank();
                else DismissToast();
            };
            actRemindDone = DismissToast;
            prayLeftPaint = PaintPrayLeft;
            eyesLeftPaint = PaintEyesLeft;
            eyesRingPaint = PaintEyesRing;
        }

        void ToggleWell(int i)
        {
            string key = WellKeys[i];
            settings.Toggle(key, false);
            // Start counting from now, not from launch
            if (i == 0) lastDrinkUtc = DateTime.UtcNow;
            if (i == 1) lastEyesUtc = DateTime.UtcNow;
            if (i == 2) lastStretchUtc = DateTime.UtcNow;
            Kick();
        }

        // Leading glyph in a round tile
        void LeadTile(float cy, char glyph)
        {
            p.Module(new RectangleF(PillEnd, cy - 15, 30, 30), 15, p.T.Fill);
            p.Icon(glyph, 15f, p.T.Text, TileX, cy);
        }

        // Tile centre and the text after it
        const float TileX = PillEnd + 15, TileText = PillEnd + 41;

        int prayTitleKey = -1, prayTailKey = -1;
        string prayTitleText = "", prayTailText = "";

        float PrayWidth()
        {
            if (toast == null || p.G == null) return 280;
            if (toast.Data is SleepCard) return Clamp(p.Measure(SleepTitle(), Ink.Headline) + p.Measure(Lang.F("{0} detik", 60), Ink.Semi(13f)) + TileText + 44 + DoneW + 12, 300, 460);
            return Clamp(p.Measure(PrayTitle(), Ink.Headline) + p.Measure(PrayTail(), Ink.Semi(13f)) + TileText + 44 + DoneW + 12, 300, 460);
        }

        string PrayTitle()
        {
            if (toast != null && toast.Data is SleepCard) return SleepTitle();
            bool due = toast != null && toast.Flag;
            var custom = toast != null ? toast.Data as IbadahItem : null;
            if (custom != null) return due ? custom.Name : Lang.F("{0} sebentar lagi", custom.Name);
            int i = toast != null && toast.Data is int ? (int)toast.Data : 0;
            int key = i * 4 + (due ? 2 : 0) + (Lang.English ? 1 : 0);
            if (key != prayTitleKey)
            {
                prayTitleKey = key;
                string name = Lang.T(PrayTimes.Names[i]);
                prayTitleText = due ? Lang.F("Waktu {0}", name) : Lang.F("{0} sebentar lagi", name);
            }
            return prayTitleText;
        }

        // Time when due, else minutes left
        string PrayTail()
        {
            if (toast != null && toast.Data is SleepCard) return SleepLeft();
            var custom = toast != null ? toast.Data as IbadahItem : null;
            if (custom != null)
            {
                if (toast.Flag) return custom.Late ? Lang.F("tadi pukul {0}", custom.Hm) : custom.Hm;
                return Fmt.Left(custom.At(HomeClock.Now) - HomeClock.Now);
            }
            var times = Prayers();
            if (times == null || toast == null || !(toast.Data is int)) return "";
            int i = (int)toast.Data;
            if (toast.Flag) return prayAbroad.Length > 0 ? prayHm[i] + " " + prayAbroad : prayHm[i];
            var left = times[i] - HomeClock.UtcNow;
            int key = i * 100000 + Math.Max(0, (int)left.TotalMinutes) * 2 + (Lang.English ? 1 : 0);
            if (key != prayTailKey) { prayTailKey = key; prayTailText = Fmt.Left(left); }
            return prayTailText;
        }

        void DrawPray(float w, float h, DateTime now)
        {
            if (toast == null || !(toast.Data is int || toast.Data is IbadahItem || toast.Data is SleepCard)) return;
            RemindActs();
            bool sleeping = toast.Data is SleepCard;
            if (sleeping && actSleepCancel == null) actSleepCancel = SleepCancel;
            float cy = h / 2;
            LeadTile(cy, PrayGlyph());
            var done = new RectangleF(w - PillEnd - DoneW, cy - RemindPillH / 2, DoneW, RemindPillH);
            string tail = PrayTail();
            float tw = tail.Length > 0 ? p.Measure(tail, Ink.Semi(13f)) + 12 : 0;
            p.Text(PrayTitle(), Ink.Headline, p.T.Text, TileText, cy, done.X - 12 - TileText - tw, StringAlignment.Near);
            if (tw > 0) p.TextRight(tail, Ink.Semi(13f), p.T.Sub, done.X - 12, cy);
            Pill(done, "prayDone", sleeping ? Lang.T("Batal") : Lang.T("Selesai"), PillKind.Primary, sleeping ? actSleepCancel : actRemindDone);
        }

        // Bell for plain reminders
        char PrayGlyph()
        {
            if (toast != null && toast.Data is SleepCard) return Ink.IcoQuiet;

            var custom = toast != null ? toast.Data as IbadahItem : null;
            return custom != null && custom.General ? Ink.IcoBell : IcoPray;
        }

        const float RemindPillH = 30, LaterW = 66, DoneW = 72;


        float RemindWidth()
        {
            if (p.G == null) return 360;
            var k = remindShown;
            float text = Math.Max(p.Measure(RemindTitle(k), Ink.Headline), p.Measure(RemindDetail(k), Ink.Callout));
            float tail = k == RemindKind.Eyes ? 44 : LaterW + DoneW + 8 + 14;
            return Clamp(TileText + text + 16 + tail, 300, 440);
        }

        string RemindTitle(RemindKind k)
        {
            if (k == RemindKind.Drink) return Lang.T("Waktunya minum");
            if (k == RemindKind.Eyes) return Lang.T("Istirahatkan mata");
            return Lang.T("Waktunya bergerak");
        }

        int drinkDetailKey = -1;
        string drinkDetail = "";

        string RemindDetail(RemindKind k)
        {
            if (k == RemindKind.Drink)
            {
                int key = DrinkCount() * 1000 + DrinkGoal * 2 + (Lang.English ? 1 : 0);
                if (key != drinkDetailKey) { drinkDetailKey = key; drinkDetail = Lang.F("{0} dari {1} gelas", DrinkCount(), DrinkGoal); }
                return drinkDetail;
            }
            if (k == RemindKind.Eyes) return Lang.T("pandang jauh 20 detik");
            return Lang.T("berdiri dan regangkan badan");
        }

        static char RemindGlyph(RemindKind k) { return k == RemindKind.Drink ? '\uEB42' : k == RemindKind.Eyes ? '\uE7B3' : '\uE805'; }

        float remindCy, remindRight;

        void DrawRemind(float w, float h, DateTime now)
        {
            if (toast == null || !(toast.Data is RemindKind)) return;
            RemindActs();
            var k = (RemindKind)toast.Data;
            float cy = h / 2, tx = TileText;
            remindCy = cy;
            if (k == RemindKind.Eyes)
            {
                AddHit(new RectangleF(0, 0, w, h), "remindDone", actRemindDone);
                // Ring and seconds count down alone
                p.Icon(RemindGlyph(k), 13f, p.T.Text, TileX, cy);
                LiveRect(new RectangleF(PillEnd, cy - 15, 30, 30), 15f, eyesRingPaint);
                remindRight = w - PillEnd;
                LiveRect(new RectangleF(w - PillEnd - 46, cy - 14, 48, 28), eyesLeftPaint);
                p.Text(RemindTitle(k), Ink.Headline, p.T.Text, tx, cy - 9, w - tx - 70, StringAlignment.Near);
                p.Text(RemindDetail(k), Ink.Callout, p.T.Sub, tx, cy + 10, w - tx - 70, StringAlignment.Near);
                return;
            }
            LeadTile(cy, RemindGlyph(k));
            var done = new RectangleF(w - PillEnd - DoneW, cy - RemindPillH / 2, DoneW, RemindPillH);
            var later = new RectangleF(done.X - 8 - LaterW, done.Y, LaterW, RemindPillH);
            float room = later.X - 12 - tx;
            p.Text(RemindTitle(k), Ink.Headline, p.T.Text, tx, cy - 9, room, StringAlignment.Near);
            p.Text(RemindDetail(k), Ink.Callout, p.T.Sub, tx, cy + 10, room, StringAlignment.Near);
            Pill(later, "remindLater", Lang.T("Nanti"), PillKind.Secondary, actLater);
            Pill(done, "remindOk", Lang.T("Sudah"), PillKind.Primary, actRemindOk);
        }

        void PaintEyesRing(DateTime t)
        {
            float left = (float)Math.Max(0, (restUntilUtc - t).TotalSeconds);
            Ring(TileX, remindCy, 13.5f, left / 20, p.T.Accent, 2.4f);
        }

        // Whole seconds roll, then wait
        double PaintEyesLeft(DateTime t)
        {
            double left = Math.Max(0, (restUntilUtc - t).TotalSeconds);
            int n = Math.Min(20, (int)Math.Ceiling(left));
            eyesRoller.Set(Secs[n]);
            eyesRoller.Draw(p, Ink.Display(17f), p.T.Text, remindRight + Ink.BearRight("0:0", Ink.Display(17f)), remindCy, StringAlignment.Far, t);
            if (eyesRoller.Moving(t)) return 1 / 60.0;
            if (n == 0) return 0;
            double wait = left - Math.Floor(left);
            return (wait < 0.001 ? 1 : wait) + 0.004;
        }

        // Page

        const float PrayCardH = 102, PrayEmptyH = 56, WellRowH = 40, WellPad = 4;

        float RemindHeight()
        {
            float pray = PrayCity() != null ? PrayCardH : PrayEmptyH;
            return Math.Min(MaxH, PanelTop + 2 + pray + Ink.ModuleGap + 3 * WellRowH + 2 * WellPad + Ink.ModuleInset);
        }

        void DrawRemindPage(float w, float h, DateTime now)
        {
            RemindActs();
            float x0 = Ink.ModuleInset, full = w - 2 * x0, y = PanelTop + 2, keep = p.Alpha, dy;
            bool city = PrayCity() != null;
            float ph = city ? PrayCardH : PrayEmptyH;
            p.Alpha = keep * RowIn(0, now, out dy);
            Mark("pray", new RectangleF(x0, y + dy, full, ph), Ink.RadiusModule - 2);
            if (city) DrawPrayCard(new RectangleF(x0, y + dy, full, ph));
            else DrawPrayEmpty(new RectangleF(x0, y + dy, full, ph));
            y += ph + Ink.ModuleGap;
            p.Alpha = keep * RowIn(1, now, out dy);
            var well = new RectangleF(x0, y + dy, full, 3 * WellRowH + 2 * WellPad);
            Module(well, Ink.RadiusModule);
            Mark("well", well, Ink.RadiusModule - 2);
            for (int i = 0; i < 3; i++)
                DrawWellRow(new RectangleF(well.X + 6, well.Y + WellPad + i * WellRowH, well.Width - 12, WellRowH), i, i < 2);
            p.Alpha = keep;
        }

        // No city yet: one row, one action
        void DrawPrayEmpty(RectangleF r)
        {
            Module(r, Ink.RadiusModule);
            float cy = r.Y + r.Height / 2, pad = Ink.ModulePad;
            p.Icon(IcoPray, 16f, p.T.Text, r.X + pad + Ink.IconHalf(IcoPray, 16f), cy);
            string label = Lang.T("Pilih kota");
            float bw = p.Measure(label, Ink.Semi(13f)) + 32;
            var pill = new RectangleF(r.Right - pad - bw, cy - 16, bw, 32);
            p.Text(Lang.T("Waktu sholat"), Ink.Headline, p.T.Text, r.X + pad + 28, cy, pill.X - 12 - r.X - pad - 28, StringAlignment.Near);
            Pill(pill, "prayCity", label, PillKind.Primary, actCity);
        }

        static readonly int[] PrayRow = { 0, 2, 3, 4, 5 };
        float prayLeftX, prayLeftY, prayLeftRoom;
        int prayLeftKey = -1;
        string prayLeftText = "";
        DateTime prayNextUtc;

        void DrawPrayCard(RectangleF r)
        {
            Module(r, Ink.RadiusModule);
            var times = Prayers();
            if (times == null) return;
            DateTime nextAt;
            int next = NextPrayer(out nextAt);
            bool today = nextAt != prayTomorrow;
            float pad = Ink.ModulePad, hy = r.Y + 26;
            // Header right: city chip, then switch
            var sw = new RectangleF(r.Right - pad - 38, hy - 11, 38, 22);
            string name = PrayCity().Name;
            var chipFont = Ink.Semi(12.5f);
            float cw = Math.Min(120, p.Measure(name, chipFont));
            string hero = Lang.T(PrayTimes.Names[next]), at = today ? prayHm[next] : prayTomorrowHm;
            float x = r.X + pad - Ink.BearLeft(hero, Ink.Title1), heroW = p.Measure(hero, Ink.Title1), tw = p.Measure(at, Ink.Title1), leftW = 76;
            prayNextUtc = nextAt;
            // Long countdown borrows from chip
            if (prayAbroad.Length > 0)
            {
                leftW = p.Measure(PrayLeftLabel(prayNextUtc - HomeClock.UtcNow, true), Ink.Callout);
                float over = x + heroW + 8 + tw + 10 + leftW - (sw.X - 12 - cw - 38 - 12);
                if (over > 0) cw = Math.Max(Math.Min(cw, 64), cw - over);
            }
            var chip = new RectangleF(sw.X - 12 - cw - 38, hy - 14, cw + 38, 28);
            AddHit(chip, "prayCity", actCity);
            float s = Squish("prayCity", chip, 0.94f);
            p.Module(chip, 14, FillFor("prayCity"));
            p.Text(name, chipFont, p.T.Text, chip.X + 12, hy, cw + 2, StringAlignment.Near);
            p.Symbol(Sym.ChevronDown, chip.Right - 15, hy, 9f, p.T.Sub);
            Unsquish(chip, s);
            Switch(sw, "praySwitch", settings.GetBool("pray", false), actPraySwitch);
            // Hero: name, time, minutes left
            float room = chip.X - 12 - x, nw = Math.Min(room, heroW);
            p.Text(hero, Ink.Title1, p.T.Text, x, hy, room, StringAlignment.Near);
            float lx = x + nw + 8;
            // Narrow panel: the row shows the time
            if (lx + tw + 10 + leftW <= chip.X - 12)
            {
                p.Text(at, Ink.Title1, p.T.Sub, lx, hy, tw + 2, StringAlignment.Near);
                lx += tw + 10;
            }
            prayLeftX = lx;
            prayLeftRoom = chip.X - 8 - lx;
            prayLeftY = OnBase(hy, Ink.Title1, Ink.Callout);
            LiveRect(new RectangleF(lx - 2, prayLeftY - 10, Math.Max(10, chip.X - 8 - lx), 20), prayLeftPaint);
            // Five times: past dims, next takes accent
            var nowUtc = HomeClock.UtcNow;
            float top = r.Y + 51, cellW = (r.Width - 18) / PrayRow.Length;
            for (int k = 0; k < PrayRow.Length; k++)
            {
                int i = PrayRow[k];
                float cx = r.X + 9 + cellW * (k + 0.5f);
                bool isNext = today && i == next, past = times[i] <= nowUtc;
                if (isNext) p.FillRound(new RectangleF(cx - cellW / 2 + 2, top, cellW - 4, 40), Ink.RadiusControl, Ink.A(p.T.Accent, 0.16f));
                Color ink = isNext ? p.T.Text : past ? p.T.Hint : p.T.Sub;
                p.TextCenter(Lang.T(PrayTimes.Names[i]), Ink.Caption, isNext ? p.T.AccentText : ink, cx, top + 12);
                p.TextCenter(prayHm[i], Ink.Semi(13.5f), isNext ? p.T.Text : past ? p.T.Hint : p.T.Text, cx, top + 28);
            }
        }

        // Minutes left; rolls, then sleeps
        double PaintPrayLeft(DateTime t)
        {
            var left = prayNextUtc - t;
            if (left.Ticks <= 0) return 0;
            int key = (int)left.TotalMinutes * 2 + (Lang.English ? 1 : 0);
            if (key != prayLeftKey)
            {
                prayLeftKey = key;
                prayLeftText = PrayLeftLabel(left, true);
                if (prayAbroad.Length > 0 && p.Measure(prayLeftText, Ink.Callout) > prayLeftRoom)
                    prayLeftText = PrayLeftLabel(left, false);
            }
            prayRoller.Set(prayLeftText);
            prayRoller.Draw(p, Ink.Callout, p.T.Sub, prayLeftX, prayLeftY, StringAlignment.Near, t);
            if (prayRoller.Moving(t)) return 1 / 60.0;
            return left.TotalSeconds - Math.Floor(left.TotalMinutes) * 60 + 0.02;
        }

        string PrayLeftLabel(TimeSpan left, bool lead)
        {
            string text = lead ? Lang.F("dalam {0}", Fmt.Left(left)) : Fmt.Left(left);
            return prayAbroad.Length > 0 ? text + ", " + prayAbroad : text;
        }

        // Picking a city enables the reminder
        void CityMenu()
        {
            var at = MenuAt("prayCity");
            new CityPick(scale, PrayCity(), p => { settings.Set("pray", true); UseCity(p); }).ShowAt(new Rectangle(at.X, at.Y, 1, 1), null);
        }

        // Keyboard opens under the control
        Point MenuAt(string id)
        {
            if (keyboardMode)
                foreach (var h in hits)
                    if (h.Id == id) return PointToScreen(new Point((int)(h.Rect.X * scale), (int)(h.Rect.Bottom * scale)));
            return Control.MousePosition;
        }


        // Slim row: glyph, title, switch
        void DrawWellRow(RectangleF r, int i, bool separator)
        {
            float cy = r.Y + r.Height / 2, tx = r.X + 38;
            var kind = i == 0 ? RemindKind.Drink : i == 1 ? RemindKind.Eyes : RemindKind.Stretch;
            p.Icon(RemindGlyph(kind), 15f, p.T.Text, r.X + 17.2f, cy);
            var sw = new RectangleF(r.Right - 10 - 38, cy - 11, 38, 22);
            float right = sw.X - 14;
            if (i == 0)
            {
                // +1, then glasses as dots
                var plus = new RectangleF(right - 40, cy - 13, 40, 26);
                Pill(plus, "drinkPlus", "+1", PillKind.Secondary, actDrinkPlus);
                right = plus.X - 12;
                right -= DrinkDots(right, cy) + 12;
            }
            Switch(sw, WellIds[i], settings.GetBool(WellKeys[i], false), wellActs[i]);
            string title = i == 0 ? Lang.T("Minum air") : i == 1 ? Lang.T("Istirahat mata 20-20-20") : Lang.T("Peregangan");
            p.Text(title, Ink.Body, p.T.Text, tx, cy, right - tx, StringAlignment.Near);
            if (separator) p.G.DrawLine(p.P(p.T.Line, 1f), tx, r.Bottom - 0.5f, r.Right - 10, r.Bottom - 0.5f);
        }

        // Dots up to 12, else a bar
        float DrinkDots(float right, float cy)
        {
            int goal = DrinkGoal, n = Math.Min(goal, DrinkCount());
            // The count in words, so the dots need no guessing
            var cf = Ink.SmallSemi(11f);
            string count = n + "/" + goal;
            float cw = p.Measure(count, cf);
            p.TextRight(count, cf, p.T.Sub, right, cy);
            right -= cw + 10;
            if (goal <= 12)
            {
                const float d = 7, gap = 4;
                float width = goal * d + (goal - 1) * gap, x = right - width;
                for (int k = 0; k < goal; k++)
                {
                    float cx = x + k * (d + gap) + d / 2;
                    if (k < n) p.Circle(cx, cy, d / 2, p.T.Accent);
                    else p.G.DrawEllipse(p.P(p.T.Hint, 1.2f), cx - d / 2 + 0.6f, cy - d / 2 + 0.6f, d - 1.2f, d - 1.2f);
                }
                return width + cw + 10;
            }
            var bar = new RectangleF(right - 96, cy - 2.5f, 96, 5);
            p.FillRound(bar, 2.5f, p.T.Quaternary);
            if (n > 0) p.FillRound(bar, 2.5f, p.Split(bar.X, bar.Width, bar.X + bar.Width * n / goal, p.T.Accent, Color.Transparent));
            return 96 + cw + 10;
        }
    }
}
