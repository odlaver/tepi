using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    partial class Island
    {
        partial class PrefsWindow
        {
            // Country, city, weather, then prayer times
            void PrayRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Lokasi"));
                var city = island.PrayCity();
                add(CountryRow(city));
                add(CityRow(city));
                var weather = Switch("weather", false, null);
                weather.Enabled = city != null;
                add(Row(Lang.T("Cuaca dan hujan"), weather.Enabled ? Lang.T("Suhu di Ringkasan dan peringatan hujan, dari Open-Meteo") : Lang.T("Pilih kota dulu"), weather));
                cap(Lang.T("Sholat"));
                add(Row(Lang.T("Sholat"), Lang.F("Dihitung di laptop ini, metode {0}", Lang.T(island.Method.Name)), Switch("pray", false, on =>
                {
                    if (on && island.PrayCity() == null) island.UseCity(World.Suggest() ?? Cities.Find("Jakarta"));
                    settings.Set("pray", on);
                    settings.Save();
                    island.PrayChanged();
                    BeginInvoke(new Action(Relayout));
                })));
                bool on2 = settings.GetBool("pray", false);
                if (!on2 && !listing) { add(Turunan("Metode waktu sholat", "Waktu Ashar", "Ingatkan sebelum", "Suara adzan", "Suara sebelum waktu")); return; }
                add(MethodRow(city));
                add(AsharRow());
                var before = Slider(0, 30, 5, settings.GetInt("pray.before", 10), v => v == 0 ? Lang.T("tidak") : v + Lang.T(" menit"), v => { settings.Set("pray.before", v); settings.Save(); });
                before.Enabled = on2;
                add(Row(Lang.T("Ingatkan sebelum"), null, before));
                if (!on2) return;
                add(Row(Lang.T("Suara adzan"), null, SoundSetting("sound.pray", Lang.T("Default"))));
                add(Row(Lang.T("Suara sebelum waktu"), null, SoundSetting("sound.pray.before", Lang.T("Default"))));
            }

            KitRow CountryRow(City city)
            {
                string iso = city == null ? "" : city.Country;
                string name = iso.Length != 2 ? Lang.T("Pilih negara") : World.CountryName(iso, Lang.Code) ?? World.CountryName(iso, "en") ?? iso;
                var row = Row(Lang.T("Negara"), null, PlaceButton(name, true));
                row.Glyph = (char)0xE774;
                return row;
            }

            KitRow CityRow(City city)
            {
                string detail = Lang.T("Untuk sholat dan cuaca");
                if (city != null)
                {
                    var day = city.ClockAt(HomeClock.UtcNow).Date;
                    detail = city.Abroad(day) ? Lang.F("{0}, laptop ini {1}. Untuk sholat dan cuaca", city.Tag(day), Zones.Utc(HomeClock.OffsetOn(day)))
                        : Lang.F("{0}. Untuk sholat dan cuaca", city.Tag(day));
                }
                return Row(Lang.T("Kota"), detail, PlaceButton(city == null ? Lang.T("Pilih kota") : city.Name, false));
            }

            // Opens the picker at its own step
            KitButton PlaceButton(string name, bool countries)
            {
                KitButton b = null;
                b = Button(name + "  ▾", false, delegate
                {
                    // Rebuild waits: it would close the picker
                    bool changed = false;
                    var pick = new CityPick(Ui, island.PrayCity(), p => { island.UseCity(p); changed = true; }, countries);
                    pick.FormClosed += delegate { PlaceDone(b, countries, changed); };
                    pick.ShowAt(b.RectangleToScreen(b.ClientRectangle), this);
                });
                int most = (int)(240 * Ui);
                while (b.Width > most && name.Length > 4)
                {
                    name = name.Substring(0, name.Length - 2).TrimEnd();
                    b.Text = name + "…  ▾";
                    b.Width = TextRenderer.MeasureText(b.Text, b.Font).Width + (int)(32 * Ui);
                }
                return b;
            }

            // Fresh rows, focus back on the button
            void PlaceDone(Control was, bool countries, bool changed)
            {
                if (IsDisposed || Disposing) return;
                bool away = ActiveControl != null && ActiveControl != was;
                if (away && !changed) return;
                string title = countries ? Lang.T("Negara") : Lang.T("Kota");
                Later(delegate
                {
                    // At once: a late refill drops focus
                    if (changed) Fill(Soft);
                    if (away) return;
                    foreach (Control g in content.Controls)
                        foreach (Control r in g.Controls)
                        {
                            var row = r as KitRow;
                            if (row != null && row.Title == title && row.Field != null) { row.Field.Focus(); return; }
                        }
                });
            }

            KitRow MethodRow(City city)
            {
                var names = new List<string> { Lang.T("Otomatis") };
                int at = 0;
                string now = settings.Get("pray.method", "");
                foreach (var m in PrayMethod.All)
                {
                    if (m.Id == now) at = names.Count;
                    names.Add(Lang.T(m.Name));
                }
                var auto = PrayMethod.ForCountry(city == null ? "" : city.Country);
                var pop = Popup(names.ToArray(), at, i => SetPray("pray.method", i == 0 ? "" : PrayMethod.All[i - 1].Id));
                return Row(Lang.T("Metode waktu sholat"), at == 0 ? Lang.F("Mengikuti kota: {0}", Lang.T(auto.Name)) : Lang.T("Dipilih sendiri"), pop);
            }

            KitRow AsharRow()
            {
                string now = settings.Get("pray.asr", "");
                var pop = Popup(new[] { Lang.T("Otomatis"), Lang.T("Standar"), "Hanafi" }, now == "standar" ? 1 : now == "hanafi" ? 2 : 0,
                    i => SetPray("pray.asr", i == 0 ? "" : i == 1 ? "standar" : "hanafi"));
                return Row(Lang.T("Waktu Ashar"), island.Hanafi ? Lang.T("Mulai saat bayangan dua kali tinggi benda") : Lang.T("Mulai saat bayangan sama dengan tinggi benda"), pop);
            }

            void SetPray(string key, string value)
            {
                if (value.Length == 0) settings.Remove(key); else settings.Set(key, value);
                settings.Save();
                island.PrayChanged();
                Rebuild();
            }
        }
    }
}
