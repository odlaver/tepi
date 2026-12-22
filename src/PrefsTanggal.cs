using System;
using System.Collections.Generic;
using System.Globalization;

namespace Tepi
{
    partial class Island
    {
        partial class PrefsWindow
        {
            bool dateOpen;
            Tanggal dateDraft;
            string dateError;
            // Picked month offset and day
            int dateMonth, dateDay;

            static readonly CultureInfo IdCulture = new CultureInfo("id-ID");

            static CultureInfo DateCulture { get { return Lang.English ? CultureInfo.GetCultureInfo("en-US") : IdCulture; } }

            void DateRows(Action<string> cap, Action<KitRow> add)
            {
                var today = HomeClock.Now.Date;
                var list = island.Tanggals().FindAll(t => t.DaysFrom(today) >= 0);
                cap(Lang.T("Tanggal penting"));
                for (int i = 0; i < list.Count; i++)
                {
                    int k = i;
                    var it = list[i];
                    int days = it.DaysFrom(today);
                    string when = it.Monthly ? Lang.F("Tiap tanggal {0}", it.Date.Day) : it.Date.ToString("d MMMM yyyy", DateCulture);
                    var del = Button(Lang.T("Hapus"), false, delegate
                    {
                        var next = new List<Tanggal>(list);
                        next.RemoveAt(k);
                        island.SaveTanggal(next);
                        Relayout();
                    });
                    del.AccessibleName = Lang.F("Hapus {0}", it.Name);
                    var row = Row(it.Name, when + " · " + DaysLeft(days, true), del);
                    row.Glyph = '\uE787';
                    add(row);
                }
                if (list.Count > 0) SideRow(add);
                if (dateOpen) { DateForm(cap, add, list); return; }
                if (list.Count >= TanggalMax)
                {
                    var full = Row(Lang.F("Sudah {0} tanggal", TanggalMax), Lang.T("Hapus satu untuk menambah yang baru"), null);
                    full.Glyph = '\uE787';
                    add(full);
                    return;
                }
                var fresh = Row(Lang.T("Tambah tanggal"), list.Count == 0 ? Lang.T("Belum ada. Sisa harinya tampil di island dan Ringkasan") : Lang.T("Yang terdekat tampil, termasuk jadwal ujian"),
                    Button(Lang.T("Tambah"), false, delegate
                    {
                        dateOpen = true;
                        dateError = null;
                        var next = HomeClock.Now.Date.AddDays(1);
                        dateDraft = new Tanggal();
                        dateMonth = next.Month == HomeClock.Now.Month ? 0 : 1;
                        dateDay = next.Day;
                        Relayout();
                    }));
                fresh.Glyph = '\uE710';
                add(fresh);
            }

            // Offer the side slot, never overwrite
            void SideRow(Action<KitRow> add)
            {
                string left = settings.Get("idle.left", ""), right = settings.Get("idle.right", "");
                if (left == "countdown" || right == "countdown") return;
                string free = right.Length == 0 ? "idle.right" : left.Length == 0 ? "idle.left" : null;
                var row = free == null
                    ? Row(Lang.T("Belum tampil di samping island"), Lang.T("Kedua sisi terisi. Pilih Hitung mundur di Isi kiri atau Isi kanan"), null)
                    : Row(Lang.T("Belum tampil di samping island"), Lang.T("Sisa hari di samping mata atau jam"),
                        Button(Lang.T("Tampilkan di samping island"), true, delegate { island.SetChoice(free, "countdown"); Relayout(); }));
                row.Glyph = '\uE737';
                add(row);
            }

            void DateForm(Action<string> cap, Action<KitRow> add, List<Tanggal> list)
            {
                var d = dateDraft;
                var today = HomeClock.Now.Date;
                cap(Lang.T("Tanggal baru"));
                var name = new KitField(Ui, false, Lang.T("Contoh: Sidang"), 30);
                name.Box.Text = d.Name;
                name.Box.TextChanged += delegate { d.Name = name.Box.Text; };
                add(Row(Lang.T("Nama"), null, name));
                var repeat = Row(Lang.T("Ulang"), null, Seg(new[] { Lang.T("Sekali"), Lang.T("Tiap bulan") }, d.Monthly ? 1 : 0, i => { d.Monthly = i == 1; dateError = null; BeginInvoke(new Action(Relayout)); }));
                repeat.Glyph = '\uE72C';
                add(repeat);
                var first = new DateTime(today.Year, today.Month, 1);
                var days = new string[31];
                for (int i = 0; i < 31; i++) days[i] = (i + 1).ToString(CultureInfo.InvariantCulture);
                if (!d.Monthly)
                {
                    var months = new string[13];
                    for (int i = 0; i < 13; i++) months[i] = first.AddMonths(i).ToString("MMMM yyyy", DateCulture);
                    var monthRow = Row(Lang.T("Bulan"), null, Popup(months, dateMonth, i => dateMonth = i));
                    monthRow.Glyph = '\uE787';
                    add(monthRow);
                }
                var dayRow = Row(Lang.T("Tanggal"), dateError ?? (d.Monthly ? Lang.T("Bulan yang lebih pendek memakai hari terakhirnya") : null), Popup(days, dateDay - 1, i => dateDay = i + 1));
                dayRow.Glyph = '\uE787';
                add(dayRow);
                var cancel = Button(Lang.T("Batal"), false, delegate { dateOpen = false; Relayout(); });
                var save = Button(Lang.T("Simpan"), true, delegate
                {
                    string clean = d.Name.Replace("|", " ").Trim();
                    if (clean.Length == 0) { name.Box.Focus(); return; }
                    d.Name = clean;
                    // Monthly only needs the day
                    if (d.Monthly) d.Date = new DateTime(2000, 1, dateDay);
                    else
                    {
                        var at = first.AddMonths(dateMonth);
                        dateError = dateDay > DateTime.DaysInMonth(at.Year, at.Month) ? Lang.T("Tanggal itu tidak ada di bulan tersebut") : null;
                        if (dateError == null)
                        {
                            d.Date = new DateTime(at.Year, at.Month, dateDay);
                            dateError = d.Date < today ? Lang.T("Tanggal sudah lewat") : (d.Date - today).TotalDays > TanggalDays ? Lang.T("Paling jauh 366 hari dari sekarang") : null;
                        }
                        if (dateError != null) { Relayout(); return; }
                    }
                    var next = new List<Tanggal>(list);
                    next.Add(d);
                    island.SaveTanggal(next);
                    dateOpen = false;
                    Relayout();
                });
                var actions = Row("", null, new KitPair(Ui, cancel, save));
                actions.Glyph = '\0';
                add(actions);
            }
        }
    }
}
