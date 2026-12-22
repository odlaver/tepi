using System;
using System.Drawing;

namespace Tepi
{
    // Settings › Mulai cepat
    partial class Island
    {
        partial class PrefsWindow
        {
            void MulaiRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Kenalan"));
                int step = island.TourStoppedAt;
                add(TepiTourRow(step > 0 ? Lang.F("Berhenti di langkah {0}", step) : Lang.F("{0} langkah", island.TourMainSteps), step > 0 ? "Lanjutkan" : "Mulai", Math.Max(1, step)));
                add(Row(Lang.T("Tur Pengaturan"), Lang.F("{0} langkah", TourSteps.Length), Button(Lang.T("Mulai"), false, StartPrefsTour)));

                cap(Lang.T("Tampilan"));
                bool isle = settings.GetBool("island.on", true), dock = settings.GetBool("dockbar.on", false);
                add(Row(Lang.T("Yang ditampilkan"), null, Seg(new[] { "Island", "Dock", Lang.T("Keduanya") }, isle && dock ? 2 : dock ? 1 : 0, ShowParts)));
                add(ThemeRow());
                add(Link(Lang.T("Letak island"), Lang.T(PlaceNames[island.placeMode]), '\uE759', delegate { OpenAt("island", "Letak"); }));
                add(ClockFontRow());

                cap(Lang.T("Kebiasaan"));
                add(PanelOpenRow());
                add(Row(Lang.T("Notifikasi pesan"), null, Switch("notif", true, on => { island.SetFlag("notif", on); })));
                var city = island.PrayCity();
                add(Link(Lang.T("Lokasi"), city == null ? Lang.T("Belum dipilih") : city.Name, '\uE707', delegate { OpenAt("remind", "Lokasi"); }));
                add(Row(Lang.T("Tampil di rekaman layar"), Lang.T("Mati: island, Dock, dan bar atas tidak ikut terekam"), CaptureSwitch()));
                add(Row(Lang.T("Mulai bersama Windows"), null, StartupSwitch()));

                cap(Lang.T("Susunan siap pakai"));
                add(SubRow("profil"));
            }

            KitRow TepiTourRow(string detail, string button, int from = 1)
            {
                return Row(Lang.T("Tur Tepi"), detail, Button(Lang.T(button), false, delegate { Close(); island.StartTour(from); }));
            }

            // Island, Dock, or both
            void ShowParts(int pick)
            {
                island.SetIslandOn(pick != 1);
                if (pick != 1) island.SetFlag("dockbar.on", pick == 2);
                Rebuild();
            }

            KitRow ThemeRow()
            {
                string mode = settings.Get("theme", "gelap");
                return Row(Lang.T("Tema"), mode == "otomatis" ? Lang.T("Mengikuti mode aplikasi Windows") : null,
                    Seg(new[] { Lang.T("Gelap"), Lang.T("Terang"), Lang.T("Otomatis") }, mode == "terang" ? 1 : mode == "otomatis" ? 2 : 0, i =>
                    {
                        island.SetThemeMode(i == 1 ? "terang" : i == 2 ? "otomatis" : "gelap");
                        BeginInvoke(new Action(Relayout));
                    }));
            }

            // Note only while no clock shows
            KitRow ClockFontRow()
            {
                bool shown = !settings.GetBool("island.eyes", true) || settings.Get("idle.face", "eyes") == "clock"
                    || settings.Get("idle.left", "") == "clock" || settings.Get("idle.right", "") == "clock";
                return Row(Lang.T("Huruf jam"), shown ? null : Lang.T("Terlihat saat Tampilan saat diam memakai Jam"),
                    Seg(new[] { Lang.T("Normal"), Lang.English ? "Bold" : "Tebal" }, settings.Get("idle.clock.weight", "normal") == "bold" ? 1 : 0,
                        i => island.SetChoice("idle.clock.weight", i == 1 ? "bold" : "normal")));
            }

            KitRow PanelOpenRow()
            {
                return Row(Lang.T("Buka panel"), null, Seg(new[] { Lang.T("Arahkan kursor"), Lang.T("Klik") }, settings.Get("panel.open", "hover") == "click" ? 1 : 0, i =>
                {
                    island.SetChoice("panel.open", i == 1 ? "click" : "hover");
                    Relayout();
                }));
            }
        }
    }
}
