using System;
using System.Collections.Generic;

namespace Tepi
{
    // Steps of the short tour
    partial class Island
    {
        enum TurKind { Rest, Open, Tabs, Song, Message, Shelf, Convert, Hide, Choose, Menu, Panel, DockBar, DockOpen, DockFirst, DockWidgets, DockNote, DockAsk,
                       Card, Mini, Prompter, Window, Sheet, BarLeft, BarRight, Row, Sketch }

        sealed class TurStep
        {
            public TurKind Kind;
            public string Title, Body;
            // Panel page held, or -1
            public int Page = -1;
            // Last one: the guide holds the rest
            public bool Guide;

            // Below: steps handed in by name
            public string Id = "", Arg = "", Ring, Alt = "", With = "";
            // Key of the switch it waits for
            public string Need = "";
            public View View;
            // Segment of a panel page, or -1
            public int Seg = -1;
            public TurIsi Isi;
            // The part is off: a picture instead
            public bool Off;
            // Island view that picture shows
            public TurStep Shown;
            public bool Named { get { return Isi != null; } }
        }

        static TurStep Langkah(TurKind kind, string title, string body) { return new TurStep { Kind = kind, Title = title, Body = body }; }

        // Settings page offered after the tour
        const string TurQuickPage = "mulai";

        // Last stopped step, 0 if none
        public int TourStoppedAt { get { return settings.GetInt("tour.step", 0); } }

        public int TourMainSteps { get { Lang.LoadTur(); return (islandOff ? DockList() : MainList()).Count; } }

        int TourHomePage { get { return Array.IndexOf(tabs, PageHome) >= 0 ? PageHome : tabs[0]; } }

        bool TourHasTab(int pg) { return Array.IndexOf(tabs, pg) >= 0; }

        List<TurStep> MainList()
        {
            var list = new List<TurStep>();
            // Only dark without glass looks black
            string shape = !Ink.Light && !GlassOn ? Lang.T("Bentuk hitam di tepi layar ini membesar saat ada lagu, pesan, atau unduhan.")
                : Lang.T("Bentuk di tepi layar ini membesar saat ada lagu, pesan, atau unduhan.");
            if (MiniMode != "normal") shape += " " + Lang.T("Saat tidak dipakai ia mengecil jadi garis tipis.");
            list.Add(Langkah(TurKind.Rest, Lang.T("Ini island"), shape));
            list.Add(Langkah(TurKind.Open, Lang.T("Buka panelnya"), settings.Get("panel.open", "hover") != "click" ? Lang.T("Arahkan kursor ke island.") : Lang.T("Klik island.")));
            if (tabs.Length > 1) list.Add(Langkah(TurKind.Tabs, Lang.T("Pindah tab"), Lang.T("Klik ikon di bagian atas panel, atau putar roda mouse di panel.")));
            if (TourHasTab(PageMusic)) list.Add(SongStep(Lang.T("Lagu dan lirik")));
            if (TourHasTab(PageMessages) && NotifOn) list.Add(Langkah(TurKind.Message, Lang.T("Pesan masuk"), Lang.T("Pesan baru tampil sebentar, lalu tersimpan di tab Pesan.")));
            if (TourHasTab(PageShelf) && ShelfOn) list.Add(Langkah(TurKind.Shelf, Lang.T("Titip berkas"), Lang.T("Seret berkas ke island dan lepas di sini. Ambil lagi kapan saja dari tab Rak.")));
            string key = HotkeyText(HideHotkey);
            list.Add(Langkah(TurKind.Hide, Lang.T("Sembunyikan island"), key.Length > 0 && !HotkeyTaken(HideHotkey)
                ? Lang.F("Tekan {0}. Tekan lagi untuk memunculkannya.", key) : Lang.T("Sembunyikan island dari menu klik kanan.")));
            if (settings.Fresh && OfferIslandChoice()) list.Add(Langkah(TurKind.Choose, Lang.T("Pilih yang ditampilkan"), Lang.T("Island menampilkan lagu dan pesan. Dock berisi aplikasi dan widget.")));
            list.Add(LastStep(TurKind.Menu, Lang.T("Menu dan Pengaturan"), Lang.T("Klik kanan island untuk membuka menunya.")));
            return list;
        }

        // Says how much is left to see
        TurStep LastStep(TurKind kind, string title, string body)
        {
            Lang.LoadPanduan();
            int left = ChaptersLeft;
            string more = left == 1 ? Lang.T("Ada 1 bab lagi untuk bagian lain Tepi. Bisa dilihat sekarang atau nanti.")
                : Lang.F("Ada {0} bab lagi untuk bagian lain Tepi. Bisa dilihat sekarang atau nanti.", left);
            var s = Langkah(kind, title, left > 0 ? body + " " + more : body);
            s.Guide = true;
            return s;
        }

        // Skipped once tour done or chosen
        bool OfferIslandChoice() { return !settings.GetBool("tour.done", false) && !settings.Has("island.on"); }

        TurStep SongStep(string title)
        {
            return Langkah(TurKind.Song, title, settings.GetBool("lyrics", true)
                ? Lang.T("Saat musik diputar, judul dan liriknya tampil di sini.") : Lang.T("Saat musik diputar, judulnya tampil di sini."));
        }

        List<TurStep> DockList()
        {
            var list = new List<TurStep>
            {
                Langkah(TurKind.DockBar, Lang.T("Ini Dock"), Lang.T("Aplikasimu ada di sini. Klik ikon untuk membukanya.")),
                Langkah(TurKind.DockOpen, Lang.T("Aplikasi yang terbuka"), Lang.T("Titik di bawah ikon berarti aplikasinya terbuka. Arahkan kursor untuk melihat jendelanya.")),
                Langkah(TurKind.DockFirst, Lang.T("Sematkan aplikasi"), Lang.T("Klik kanan ikon, lalu pilih Sematkan di Dock.")),
            };
            if (dockWin != null && dockWin.TourHasWidgets)
                list.Add(Langkah(TurKind.DockWidgets, "Widget", Lang.T("Jam, cuaca, dan musik ada di samping ikon. Klik untuk membukanya.")));
            if (islandOff) list.Add(Langkah(TurKind.DockNote, Lang.T("Notifikasi"), Lang.T("Pesan tampil sebagai kartu di atas Dock.")));
            list.Add(LastStep(TurKind.DockBar, Lang.T("Atur Dock"), Lang.T("Klik kanan bagian kosong Dock, lalu Pengaturan Dock.")));
            return list;
        }
    }
}
