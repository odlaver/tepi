using System;
using System.Collections.Generic;
using System.Drawing;

namespace Tepi
{
    partial class Island
    {
        partial class PrefsWindow
        {
            // City and weather, then prayer times
            void PrayRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Lokasi"));
                var city = island.PrayCity();
                add(CityRow(city));
                var weather = Switch("weather", false, null);
                weather.Enabled = city != null;
                add(Row(Lang.T("Cuaca dan hujan"), weather.Enabled ? Lang.T("Suhu di Ringkasan dan peringatan hujan, dari Open-Meteo") : Lang.T("Pilih kota dulu"), weather));
                cap(Lang.T("Sholat"));
                add(Row(Lang.T("Sholat"), Lang.F("Dihitung di laptop ini, metode {0}", Lang.T(island.Method.Name)), Switch("pray", false, on =>
                {
                    if (on && island.PrayCity() == null) island.UseCity(Cities.Find("Jakarta"));
                    settings.Set("pray", on);
                    settings.Save();
                    island.PrayChanged();
                    BeginInvoke(new Action(Relayout));
                })));
                bool on2 = settings.GetBool("pray", false);
                if (!on2 && !listing) return;
                add(MethodRow(city));
                add(AsharRow());
                var before = Slider(0, 30, 5, settings.GetInt("pray.before", 10), v => v == 0 ? Lang.T("tidak") : v + Lang.T(" menit"), v => { settings.Set("pray.before", v); settings.Save(); });
                before.Enabled = on2;
                add(Row(Lang.T("Ingatkan sebelum"), null, before));
                if (!on2) return;
                add(Row(Lang.T("Suara adzan"), null, SoundSetting("sound.pray", Lang.T("Bawaan"))));
                add(Row(Lang.T("Suara sebelum waktu"), null, SoundSetting("sound.pray.before", Lang.T("Bawaan"))));
            }

            KitRow CityRow(City city)
            {
                KitButton b = null;
                b = Button((city == null ? Lang.T("Pilih kota") : city.Name) + "  ▾", false, delegate
                {
                    new CityPick(Ui, island.PrayCity(), p => { island.UseCity(p); Rebuild(); }).ShowAt(b.RectangleToScreen(b.ClientRectangle), this);
                });
                b.Width = Math.Min(b.Width, (int)(260 * Ui));
                string where = city == null || city.Area.Length == 0 ? "" : city.Area + ". ";
                return Row(Lang.T("Lokasi"), where + Lang.T("Untuk sholat dan cuaca"), b);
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
