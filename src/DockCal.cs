using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Tepi
{
    partial class Island
    {
        // Notifications and calendar card (Win+N)
        sealed class CalendarSheet : GlassSheet
        {
            readonly System.Windows.Forms.Timer refresh = new System.Windows.Forms.Timer { Interval = 1000 };
            int month, rows, first;
            float notifH, cellH = 36;

            const float Pad = 20, RowH = 58, Cell = 44, Foot = 52, MaxRows = 4, ItemH = 26, HeadH = 44;
            const int MaxSlots = 5;

            DateTime picked = DateTime.Today;
            // Notes stay folded until asked
            bool holidays, notesOn;
            // Visible list rows, scroll, armed delete
            int slots = MaxSlots, scroll, armed = -1;
            DateNoteBox editor;

            float MonthH { get { return 76 + 6 * cellH; } }
            float DetailH { get { return notesOn ? HeadH + slots * ItemH + 8 : 0; } }

            public CalendarSheet(Island isle, DockWindow dock) : base(isle, dock, "cal", "Tepi Calendar")
            {
                W = 360;
                // Redraw only when the minute or the list changes
                refresh.Tick += delegate
                {
                    var list = isle.notifs;
                    string s = string.Concat(DateTime.Now.ToString("yyyyMMddHHmm"), list.Count, list.Count > 0 ? list[0].Id : 0, isle.NotifOn, isle.QuietSwitch, Ink.Epoch, isle.timerKind, CalNotes.Version);
                    if (s == drawnSig) return;
                    drawnSig = s;
                    Render();
                };
            }

            string drawnSig;

            protected override void Opening(Rectangle mon, int barTop)
            {
                holidays = isle.settings.GetBool("dockbar.cal.holidays", Libur.DefaultOn);
                CalNotes.Load();
                Fit(roomH);
                H = notifH + MonthH + DetailH + Foot;
                refresh.Start();
            }

            // Short screens: fewer rows, smaller days
            void Fit(float room)
            {
                cellH = room >= 700 ? 36 : room >= 580 ? 34 : 30;
                int count = isle.notifs.Count;
                rows = isle.NotifOn ? (int)Math.Min(MaxRows, Math.Max(1, count)) : 0;
                slots = MaxSlots;
                Func<float> total = () => (rows == 0 ? 0 : 54 + (count == 0 ? 44 : rows * RowH)) + MonthH + DetailH + Foot;
                // Folded: leave part of the screen free
                while (!notesOn && rows > 2 && total() > room * 0.8f) rows--;
                while (total() > room)
                {
                    if (rows > 2) rows--;
                    else if (notesOn && slots > 3) slots--;
                    else if (rows > 1) rows--;
                    else if (notesOn && slots > 1) slots--;
                    else break;
                }
                // Spare height goes back to the list
                while (notesOn && slots < MaxSlots && total() + ItemH <= room) slots++;
                notifH = rows == 0 ? 0 : 54 + (count == 0 ? 44 : rows * RowH);
            }

            protected override void Teardown() { refresh.Stop(); refresh.Dispose(); }

            protected override void Backdrop(RectangleF r) { Shelf(r, Foot); }

            // Holiday inks, legible on hover fills
            Color red, amber;

            protected override void Draw()
            {
                red = Tone.Legible(p.T.Negative, p.T.Text, p.T.Bg, p.T.FillHover);
                amber = Tone.Legible(p.T.Warning, p.T.Text, p.T.Bg, p.T.FillHover);
                if (isle.NotifOn) DrawNotifs();
                DrawMonth(notifH);
                if (notesOn) DrawDetail(notifH + MonthH);
                DrawFoot();
            }

            void DrawNotifs()
            {
                var list = isle.notifs;
                Caption(Lang.T("Notifikasi"), Pad + 4, 26);
                if (list.Count > 0)
                {
                    var f = Ink.Small(12f);
                    string label = Lang.T("Hapus semua");
                    float w = p.Measure(label, f) + 24;
                    var b = new RectangleF(W - Pad - w, 13, w, 26);
                    Hit(b, "clear");
                    p.FillRound(b, 8, hotId == "clear" ? p.T.FillHover : p.T.Fill);
                    p.TextCenter(label, f, p.T.Text, b.X + w / 2, 26);
                }
                float gx = list.Count > 0 ? W - Pad - p.Measure(Lang.T("Hapus semua"), Ink.Small(12f)) - 24 - 38 : W - Pad - 26;
                Button(new RectangleF(gx, 10, 32, 32), "notifGear", (char)0xE713, Lang.T("Pengaturan notifikasi"), 13f);
                if (list.Count == 0)
                {
                    p.TextCenter(Lang.T("Tidak ada notifikasi baru"), Ink.Small(12f), p.T.Sub, W / 2, 68);
                    return;
                }
                first = Math.Max(0, Math.Min(first, list.Count - rows));
                for (int i = 0; i < rows && first + i < list.Count; i++)
                {
                    var item = list[first + i];
                    var row = new RectangleF(Pad - 8, 46 + i * RowH, W - Pad * 2 + 16, RowH - 4);
                    string id = "n" + (first + i), del = "x" + (first + i);
                    bool hover = hotId == id || hotId == del;
                    float rk = Math.Max(HotK(id), HotK(del));
                    Hit(row, id);
                    if (pressId == id) p.FillRound(row, 14, p.T.FillPressed);
                    else if (rk > 0) p.FillRound(row, 14, Ink.A(p.T.Fill, rk));
                    float cy = row.Y + row.Height / 2;
                    var logo = new RectangleF(row.X + 12, cy - 16, 32, 32);
                    // The app's colour behind its logo
                    var brand = isle.Brand(item);
                    if (!brand.IsEmpty) p.Circle(logo.X + 16, cy, 20, Ink.A(brand, AppTint.Mode == "lembut" ? 0.18f : 0.3f));
                    if (item.Logo != null) p.Picture(AppTint.On ? item.Logo : NotifSource.Drained(item.Logo), RectangleF.Inflate(logo, brand.IsEmpty ? 0 : -3, brand.IsEmpty ? 0 : -3));
                    else
                    {
                        p.FillRound(logo, 9, p.T.FillHover);
                        string name = item.AppName.Length > 0 ? item.AppName : "?";
                        p.TextCenter(name.Substring(0, 1).ToUpperInvariant(), Ink.Semi(13f), p.T.Text, logo.X + 16, cy);
                    }
                    float tx = row.X + 52;
                    p.Text(isle.NotifTitle(item), Ink.Semi(12.5f), p.T.Text, tx, cy - 9, row.Right - tx - 74, StringAlignment.Near);
                    p.Text(isle.NotifBody(item), Ink.Text(11.5f), p.T.Sub, tx, cy + 9, row.Right - tx - 40, StringAlignment.Near);
                    var x = new RectangleF(row.Right - 36, cy - 14, 28, 28);
                    // Time hands over to the close button
                    if (hover) Hit(x, del);
                    float keep = p.Alpha;
                    if (rk < 1) { p.Alpha = keep * (1 - rk); p.TextRight(Fmt.Ago(item.Time), Ink.Small(11f), p.T.Sub, row.Right - 12, cy - 9); }
                    if (rk > 0)
                    {
                        p.Alpha = keep * rk;
                        p.Circle(x.X + 14, x.Y + 14, 12, Ink.Mix(p.T.Fill, p.T.FillHover, HotK(del)));
                        p.Cross(x.X + 14, x.Y + 14, 10, p.T.Sub);
                    }
                    p.Alpha = keep;
                }
                // More than fit: a thin scroll mark
                if (list.Count > rows)
                {
                    float track = rows * RowH - 8, thumb = Math.Max(20, track * rows / list.Count);
                    float y = 46 + (track - thumb) * first / Math.Max(1, list.Count - rows);
                    p.FillRound(new RectangleF(W - 7, y, 3, thumb), 1.5f, p.T.Line);
                }
                g.DrawLine(p.P(p.T.Line, 1f), Pad, notifH, W - Pad, notifH);
            }

            void DrawMonth(float top)
            {
                var ci = Fmt.Id;
                var today = DateTime.Today;
                var shown = new DateTime(today.Year, today.Month, 1).AddMonths(month);
                float end = W - Pad - 101;
                Button(new RectangleF(W - Pad - 23, top + 10, 32, 32), "next", (char)0xE76C, Lang.T("Bulan berikutnya"));
                Button(new RectangleF(W - Pad - 59, top + 10, 32, 32), "prev", (char)0xE76B, Lang.T("Bulan sebelumnya"));
                var note = new RectangleF(W - Pad - 95, top + 10, 32, 32);
                if (notesOn) p.FillRound(note, 10, p.T.FillHover);
                Button(note, "notes", (char)0xE70B, holidays ? Lang.T("Catatan dan hari libur") : Lang.T("Catatan"));
                if (month != 0 || picked != today)
                {
                    var f = Ink.Small(12f);
                    string back = Lang.T("Hari ini");
                    float w = p.Measure(back, f) + 22;
                    var chip = new RectangleF(end - w, top + 13, w, 26);
                    Hit(chip, "today");
                    p.FillRound(chip, 13, hotId == "today" ? p.T.FillHover : p.T.Fill);
                    p.TextCenter(back, f, p.T.Text, chip.X + w / 2, top + 26);
                    end = chip.X;
                }
                string name = shown.ToString("MMMM yyyy", ci);
                float room = end - Pad - 12;
                p.Text(name, p.SemiFit(name, 15f, room), p.T.Text, Pad + 4, top + 26, room, StringAlignment.Near);
                var dayOne = CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
                float x0 = (W - 7 * Cell) / 2, y = top + 56;
                for (int c = 0; c < 7; c++)
                {
                    var dow = (DayOfWeek)(((int)dayOne + c) % 7);
                    p.TextCenter(ci.DateTimeFormat.GetShortestDayName(dow), Ink.Small(11.5f), holidays && dow == DayOfWeek.Sunday ? red : p.T.Sub, x0 + c * Cell + Cell / 2, y);
                }
                y += 14;
                // Month change: grids slide the way you went
                if (month != drawnMonth)
                {
                    swapFrom = drawnMonth;
                    swapUtc = drawnMonth == int.MinValue || Anim.Reduced ? DateTime.MinValue : DateTime.UtcNow;
                    drawnMonth = month;
                    Animate();
                }
                float k = Ease.OutCubic((float)(FineClock.Utc - swapUtc).TotalSeconds / 0.22f), dir = Math.Sign(month - swapFrom), keep = p.Alpha;
                var st = g.Save();
                g.IntersectClip(new RectangleF(0, y - 2, W, 6 * cellH + 4));
                if (k < 1)
                {
                    p.Alpha = keep * (1 - k);
                    DrawDays(new DateTime(today.Year, today.Month, 1).AddMonths(swapFrom), today, dayOne, x0 - dir * 18 * k, y, false);
                }
                p.Alpha = keep * k;
                DrawDays(shown, today, dayOne, x0 + dir * 18 * (1 - k), y, true);
                p.Alpha = keep;
                g.Restore(st);
            }

            int drawnMonth = int.MinValue, swapFrom;
            DateTime swapUtc = DateTime.MinValue;

            protected override bool Animating(float dt) { return (DateTime.UtcNow - swapUtc).TotalSeconds < 0.24; }

            void DrawDays(DateTime shown, DateTime today, DayOfWeek dayOne, float x0, float y, bool live)
            {
                int lead = ((int)shown.DayOfWeek - (int)dayOne + 7) % 7;
                var day = shown.AddDays(-lead);
                float ring = Math.Min(16, cellH / 2 - 1);
                for (int r = 0; r < 6; r++)
                    for (int c = 0; c < 7; c++, day = day.AddDays(1))
                    {
                        float cx = x0 + c * Cell + Cell / 2, cy = y + r * cellH + cellH / 2;
                        bool inMonth = day.Month == shown.Month, isToday = day == today, isPicked = inMonth && day == picked;
                        var free = holidays ? Libur.On(day) : null;
                        var tint = free != null ? (free.Cuti ? amber : red) : holidays && day.DayOfWeek == DayOfWeek.Sunday ? red : p.T.Text;
                        if (!inMonth) tint = p.T.Sub;
                        if (live)
                        {
                            string id = "d" + (day.Year * 10000 + day.Month * 100 + day.Day);
                            Hit(new RectangleF(cx - Cell / 2, cy - cellH / 2, Cell, cellH), id);
                            if (hotId == id && !isToday) p.Circle(cx, cy, ring, p.T.FillHover);
                            if (hotId == id && !notesOn && free != null) Tip(new RectangleF(cx - Cell / 2, cy - cellH / 2, Cell, cellH), free.Title);
                        }
                        // Selected: ring; today: filled disc
                        if (isPicked)
                        {
                            if (!isToday) p.Circle(cx, cy, ring, p.T.Fill);
                            g.DrawEllipse(p.P(p.T.Accent, 1.5f), cx - ring, cy - ring, ring * 2, ring * 2);
                        }
                        if (isToday) p.Circle(cx, cy, ring - 3, p.T.Accent);
                        p.TextCenter(day.Day.ToString(CultureInfo.InvariantCulture), isToday ? Ink.Semi(13f) : Ink.SmallSemi(13f), isToday ? p.T.OnAccent : tint, cx, cy);
                        // Dot: holiday. Dash: has a note
                        bool note = CalNotes.Has(day);
                        float my = cy + ring - 6.5f;
                        if (free != null) p.Circle(note ? cx - 5 : cx, my, 2f, isToday ? p.T.OnAccent : tint);
                        if (note) p.FillRound(new RectangleF(free != null ? cx - 1 : cx - 4, my - 1.25f, 8, 2.5f), 1.25f, isToday ? p.T.OnAccent : inMonth ? p.T.Text : p.T.Sub);
                    }
            }

            // One line under the month
            sealed class Item
            {
                public Libur.Hari Free;
                public string Text, Date;
                public int Note = -1;
            }

            readonly List<Item> items = new List<Item>();
            string headLong, headShort, builtSig;

            void Build(DateTime shown)
            {
                string sig = string.Concat(picked.Ticks, ".", shown.Ticks, ".", CalNotes.Version);
                if (sig == builtSig) return;
                builtSig = sig;
                var ci = Fmt.Id;
                bool near = picked.Year == DateTime.Today.Year;
                headLong = picked.ToString(near ? "dddd, d MMMM" : "d MMMM yyyy", ci);
                headShort = picked.ToString(near ? "ddd, d MMM" : "d MMM yyyy", ci);
                items.Clear();
                if (CalNotes.Locked) items.Add(new Item { Text = Lang.T("Berkas catatan tidak bisa dibaca") });
                else if (CalNotes.Damaged) items.Add(new Item { Text = Lang.T("Sebagian catatan rusak, salinan disimpan") });
                var mine = CalNotes.On(picked);
                for (int i = 0; i < mine.Count; i++) items.Add(new Item { Note = i, Text = mine[i].Length > 200 ? mine[i].Substring(0, 200) : mine[i] });
                if (!holidays) return;
                for (var d = shown; d.Month == shown.Month; d = d.AddDays(1))
                {
                    var free = Libur.On(d);
                    if (free != null) items.Add(new Item { Free = free, Text = free.Title, Date = d.ToString("d MMM", ci) });
                }
            }

            void DrawDetail(float top)
            {
                var today = DateTime.Today;
                Build(new DateTime(today.Year, today.Month, 1).AddMonths(month));
                g.DrawLine(p.P(p.T.Line, 1f), Pad, top, W - Pad, top);
                var f = Ink.Small(12f);
                string add = Lang.T("Tulis catatan");
                float w = p.Measure(add, f) + 42, cy = top + HeadH / 2;
                var b = new RectangleF(W - Pad - w, cy - 14, w, 28);
                if (!CalNotes.Locked) Hit(b, "add");
                p.FillRound(b, 14, hotId == "add" ? p.T.FillHover : p.T.Fill);
                var ink = CalNotes.Locked ? p.T.Sub : p.T.Text;
                p.Icon((char)0xE710, 11f, ink, b.X + 17, cy);
                p.Text(add, f, ink, b.X + 30, cy, w - 34, StringAlignment.Near);
                var head = Ink.Semi(13.5f);
                float room = b.X - Pad - 12;
                p.Text(p.Measure(headLong, head) <= room ? headLong : headShort, head, p.T.Text, Pad + 4, cy, room, StringAlignment.Near);

                float y = top + HeadH;
                Hit(new RectangleF(0, y, W, slots * ItemH), "list");
                if (items.Count == 0)
                {
                    p.Text(Lang.T("Tidak ada catatan"), Ink.Small(12.5f), p.T.Sub, Pad + 4, y + ItemH / 2, W - Pad * 2, StringAlignment.Near);
                    return;
                }
                bool over = items.Count > slots;
                // Last slot pages through the rest
                int seen = over && slots > 1 ? slots - 1 : slots;
                scroll = Math.Max(0, Math.Min(scroll, items.Count - seen));
                for (int i = 0; i < seen && scroll + i < items.Count; i++) DrawItem(items[scroll + i], y + i * ItemH);
                if (!over) return;
                if (slots > 1)
                {
                    int left = items.Count - scroll - seen;
                    string label = left > 0 ? Lang.F("+{0} lagi", left) : Lang.T("Ke awal");
                    var m = new RectangleF(Pad - 4, y + seen * ItemH + 1, p.Measure(label, Ink.SmallSemi(12f)) + 16, ItemH - 2);
                    Hit(m, "more");
                    if (hotId == "more") p.FillRound(m, 8, p.T.Fill);
                    p.Text(label, Ink.SmallSemi(12f), p.T.AccentText, m.X + 8, m.Y + m.Height / 2, m.Width, StringAlignment.Near);
                }
                float track = seen * ItemH - 4, thumb = Math.Max(14, track * seen / items.Count);
                p.FillRound(new RectangleF(W - 7, y + 2 + (track - thumb) * scroll / (items.Count - seen), 3, thumb), 1.5f, p.T.Line);
            }

            void DrawItem(Item item, float y)
            {
                var row = new RectangleF(Pad - 4, y + 1, W - Pad * 2 + 8, ItemH - 2);
                float cy = y + ItemH / 2;
                var f = Ink.Small(12.5f);
                if (item.Free != null)
                {
                    string id = "h" + (item.Free.Date.Month * 100 + item.Free.Date.Day);
                    Hit(row, id);
                    if (item.Free.Date == picked || hotId == id) p.FillRound(row, 8, p.T.Fill);
                    var tint = item.Free.Cuti ? amber : red;
                    p.Circle(Pad + 8, cy, 3, tint);
                    p.Text(item.Date, Ink.SmallSemi(12f), p.T.Text, Pad + 20, cy, 48, StringAlignment.Near);
                    p.Text(item.Text, f, p.T.Text, Pad + 70, cy, row.Right - Pad - 76, StringAlignment.Near);
                    return;
                }
                if (item.Note < 0)
                {
                    p.Icon((char)0xE7BA, 12f, amber, Pad + 8, cy);
                    p.Text(item.Text, f, p.T.Text, Pad + 20, cy, row.Right - Pad - 26, StringAlignment.Near);
                    return;
                }
                string edit = "e" + item.Note, drop = "r" + item.Note, sure = "k" + item.Note;
                bool hover = hotId == edit || hotId == drop || hotId == sure, asking = armed == item.Note;
                Hit(row, edit);
                if (hover) p.FillRound(row, 8, pressId == edit ? p.T.FillPressed : p.T.Fill);
                p.FillRound(new RectangleF(Pad + 4, cy - 1.25f, 8, 2.5f), 1.25f, p.T.Text);
                float end = row.Right - 8;
                if (asking)
                {
                    string yes = Lang.T("Hapus");
                    float w = p.Measure(yes, Ink.SmallSemi(12f)) + 18;
                    var x = new RectangleF(row.Right - w - 2, cy - 11, w, 22);
                    Hit(x, sure);
                    p.FillRound(x, 11, p.T.FillHover);
                    p.TextCenter(yes, Ink.SmallSemi(12f), red, x.X + w / 2, cy);
                    end = x.X - 6;
                }
                else if (hover)
                {
                    var x = new RectangleF(row.Right - 26, cy - 11, 22, 22);
                    Hit(x, drop);
                    if (hotId == drop) { p.Circle(x.X + 11, cy, 11, p.T.FillHover); Tip(x, Lang.T("Hapus catatan")); }
                    p.Cross(x.X + 11, cy, 9, p.T.Sub);
                    end = x.X - 4;
                }
                p.Text(item.Text, f, p.T.Text, Pad + 20, cy, end - Pad - 20, StringAlignment.Near);
            }

            void Fold()
            {
                notesOn = !notesOn;
                scroll = 0;
                Fit(roomH);
                Refit(Math.Min(roomH, notifH + MonthH + DetailH + Foot), true);
            }

            void Pick(DateTime day)
            {
                var today = DateTime.Today;
                picked = day;
                month = (day.Year - today.Year) * 12 + day.Month - today.Month;
                scroll = 0;
            }

            // Note window over the card's list
            void Write(int index)
            {
                if (CalNotes.Locked || (editor != null && !editor.IsDisposed)) return;
                var day = picked;
                var mine = CalNotes.On(day);
                string old = index >= 0 && index < mine.Count ? mine[index] : null;
                var box = editor = new DateNoteBox(day.ToString("dddd, d MMMM yyyy", Fmt.Id), old,
                    text =>
                    {
                        isle.KeepDateNote(day, old, text);
                        // A new note scrolls into view
                        if (old == null) scroll = Math.Max(0, CalNotes.On(day).Count - Math.Max(1, slots - 1));
                    },
                    () => { isle.KeepDateNote(day, old, null); });
                menuOpen = true;
                box.FormClosed += delegate
                {
                    if (IsDisposed || !IsHandleCreated) return;
                    BeginInvoke(new Action(delegate
                    {
                        menuOpen = false;
                        if (IsDisposed) return;
                        // Clicked elsewhere: the card goes too
                        if (!box.Answered && Form.ActiveForm != this) { Done(); return; }
                        if (!DockWindow.Dry) Activate();
                        Render();
                    }));
                };
                box.StartPosition = FormStartPosition.Manual;
                box.Show(this);
                var area = Screen.FromHandle(Handle).WorkingArea;
                int top = Top + (int)((notifH + MonthH) * scale);
                box.Location = new Point(Math.Max(area.Left, Math.Min(area.Right - box.Width, Left + (Width - box.Width) / 2)),
                    Math.Max(area.Top, Math.Min(area.Bottom - box.Height, top)));
                if (!DockWindow.Dry) Native.SetForegroundWindow(box.Handle);
            }

            void DrawFoot()
            {
                float cy = H - Foot / 2;
                bool quiet = isle.QuietSwitch;
                var f = Ink.Small(12f);
                string label = Lang.T("Senyap");
                var b = new RectangleF(Pad, cy - 15, p.Measure(label, f) + 46, 30);
                Hit(b, "quiet");
                p.FillRound(b, 15, quiet ? p.T.Accent : hotId == "quiet" ? p.T.FillHover : p.T.Fill);
                p.Icon(Ink.IcoQuiet, 13f, quiet ? p.T.OnAccent : p.T.Text, b.X + 17, cy);
                p.Text(label, f, quiet ? p.T.OnAccent : p.T.Text, b.X + 32, cy, b.Width - 36, StringAlignment.Near);
                DrawFocusRow(b.Right + 6, cy);
                Button(new RectangleF(W - Pad - 30, cy - 19, 38, 38), "gear", (char)0xE713, Lang.T("Tanggal dan waktu"));
            }

            // Focus session as Windows offers it: length, then start; running, a stop
            static int focusMins = 30;

            void DrawFocusRow(float x, float cy)
            {
                var f = Ink.Small(12f);
                if (isle.timerKind == TimerKind.Focus)
                {
                    string stop = Lang.T("Hentikan fokus");
                    var s = new RectangleF(x, cy - 15, p.Measure(stop, f) + 24, 30);
                    Hit(s, "focusStop");
                    p.FillRound(s, 15, hotId == "focusStop" ? Ink.Mix(p.T.Accent, p.T.OnAccent, 0.1f) : p.T.Accent);
                    p.TextCenter(stop, f, p.T.OnAccent, s.X + s.Width / 2, cy);
                    return;
                }
                Button(new RectangleF(x, cy - 14, 28, 28), "focusLess", (char)0xE738, Lang.T("Lebih singkat"), 11f);
                p.TextCenter(Lang.F("{0} mnt", focusMins), f, p.T.Text, x + 28 + 22, cy);
                Button(new RectangleF(x + 72, cy - 14, 28, 28), "focusMore", (char)0xE710, Lang.T("Lebih lama"), 11f);
                string go = Lang.T("Fokus");
                var b = new RectangleF(x + 106, cy - 15, p.Measure(go, f) + 24, 30);
                Hit(b, "focus");
                p.FillRound(b, 15, hotId == "focus" ? p.T.FillHover : p.T.Fill);
                p.TextCenter(go, f, p.T.Text, b.X + b.Width / 2, cy);
            }

            static int IndexOf(string id, char tag)
            {
                int i;
                return id != null && id.Length > 1 && id[0] == tag && int.TryParse(id.Substring(1), out i) ? i : -1;
            }

            int wheelAcc;

            protected override void Wheel(string id, int delta)
            {
                // Whole notches only, so touchpads don't race
                wheelAcc += delta;
                int steps = wheelAcc / 120;
                if (steps == 0) return;
                wheelAcc -= steps * 120;
                if (IndexOf(id, 'n') >= 0 || IndexOf(id, 'x') >= 0) first -= steps;
                else if (id == "list" || id == "more" || IndexOf(id, 'e') >= 0 || IndexOf(id, 'r') >= 0 || IndexOf(id, 'k') >= 0 || IndexOf(id, 'h') >= 0) { scroll -= steps; armed = -1; }
                else month -= steps;
            }

            protected override void Clicked(string id, MouseButtons button)
            {
                if (button != MouseButtons.Left) return;
                var list = isle.notifs;
                int n = IndexOf(id, 'n'), x = IndexOf(id, 'x');
                if (n >= 0 && n < list.Count) { var item = list[n]; Done(); isle.OpenSender(item); return; }
                if (x >= 0 && x < list.Count) { isle.DropNotifs(new List<NotifItem> { list[x] }); return; }
                int sure = IndexOf(id, 'k'), ask = IndexOf(id, 'r');
                // Delete asks once, then removes
                armed = ask;
                if (ask >= 0) return;
                if (sure >= 0)
                {
                    var mine = CalNotes.On(picked);
                    if (sure < mine.Count) isle.KeepDateNote(picked, mine[sure], null);
                    return;
                }
                int d = IndexOf(id, 'd'), h = IndexOf(id, 'h'), e = IndexOf(id, 'e');
                if (d >= 0) { Pick(new DateTime(d / 10000, d / 100 % 100, d % 100)); return; }
                if (h >= 0) { Pick(new DateTime(DateTime.Today.AddMonths(month).Year, h / 100, h % 100)); return; }
                if (e >= 0) { Write(e); return; }
                switch (id)
                {
                    case "clear": isle.DropNotifs(new List<NotifItem>(list)); break;
                    case "prev": month--; break;
                    case "next": month++; break;
                    case "today": Pick(DateTime.Today); break;
                    case "notes": Fold(); break;
                    case "add": Write(-1); break;
                    case "more": scroll = scroll >= items.Count - (slots - 1) ? 0 : scroll + slots - 1; break;
                    case "quiet": isle.actQuiet(); break;
                    case "gear": Open("ms-settings:dateandtime", null); Done(); break;
                    case "notifGear": Open("ms-settings:notifications", null); Done(); break;
                    case "focusLess": focusMins = Math.Max(5, focusMins - (focusMins > 60 ? 15 : 5)); break;
                    case "focusMore": focusMins = Math.Min(240, focusMins + (focusMins >= 60 ? 15 : 5)); break;
                    case "focus": isle.StartFocus(focusMins); Done(); break;
                    case "focusStop": isle.StopTimer(); break;
                }
            }
        }
    }
}
