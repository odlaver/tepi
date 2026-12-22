using System;
using System.Collections.Generic;

namespace Tepi
{
    // Tour steps: main, Dock, per feature
    partial class Island
    {
        enum TurKind { Rest, Open, Tabs, Song, Message, Shelf, Convert, Hide, Choose, Menu, Panel, Picture, DockBar, DockOpen, DockFirst, DockWidgets, DockNote, DockAsk,
                       Card, Mini, Prompter, Window, Sheet, BarLeft, BarRight, Row, Sketch }

        sealed class TurStep
        {
            public TurKind Kind;
            public string Title, Body;
            // Panel page held, or -1
            public int Page = -1;
            // Settings page behind a button
            public string Link, LinkRow;
            public bool LyricWin;

            // Below: steps handed in by name
            public string Id = "", Arg = "", Ring, Alt = "", With = "";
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

        public static readonly string[] TourChapters = { "musik", "pesan", "berkas", "dock", "suara", "agen" };

        public static string TourChapterTitle(string id)
        {
            Lang.LoadTur();
            switch (id)
            {
                case "musik": return Lang.T("Musik dan lirik");
                case "pesan": return Lang.T("Pesan dan Senyap");
                case "berkas": return Lang.T("Rak dan ubah format");
                case "dock": return "Dock";
                case "suara": return Lang.T("Dikte dan Suruh Tepi");
                case "agen": return Lang.T("Agen coding");
            }
            return "";
        }

        public bool TourChapterDone(string id) { return Array.IndexOf(settings.Get("tour.bab", "").Split(','), id) >= 0; }

        public int TourChapterSteps(string id) { Lang.LoadTur(); return ChapterList(id).Count; }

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
            list.Add(Langkah(TurKind.Menu, Lang.T("Menu dan Pengaturan"), Lang.T("Klik kanan island untuk membuka menunya.")));
            return list;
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
            list.Add(Langkah(TurKind.DockBar, Lang.T("Atur Dock"), Lang.T("Klik kanan bagian kosong Dock, lalu Pengaturan Dock.")));
            return list;
        }

        List<TurStep> ChapterList(string id)
        {
            var list = new List<TurStep>();
            string title = TourChapterTitle(id);
            switch (id)
            {
                case "musik":
                    list.Add(SongStep(title));
                    if (TourHasTab(PageMusic))
                    {
                        var tab = Langkah(TurKind.Panel, title, Lang.T("Tombol putar, lompat, dan daftar pemutar ada di tab Musik."));
                        tab.Page = PageMusic;
                        list.Add(tab);
                    }
                    var win = Langkah(TurKind.Song, title, Lang.T("Lirik juga bisa tampil di jendela sendiri."));
                    win.LyricWin = true;
                    list.Add(win);
                    break;
                case "pesan":
                    list.Add(Langkah(TurKind.Message, title, Lang.T("Pesan baru tampil sebentar, lalu tersimpan di tab Pesan.")));
                    if (TourHasTab(PageMessages))
                    {
                        var tab = Langkah(TurKind.Panel, title, Lang.T("Pesan dikelompokkan per pengirim di tab Pesan."));
                        tab.Page = PageMessages;
                        list.Add(tab);
                    }
                    var quiet = Langkah(TurKind.Rest, title, Lang.T("Senyap menahan pesan biasa. Izin, tenggat, sholat, dan timer tetap tampil."));
                    quiet.Link = "messages";
                    quiet.LinkRow = Lang.T("Senyap");
                    list.Add(quiet);
                    break;
                case "berkas":
                    if (ShelfOn) list.Add(Langkah(TurKind.Shelf, title, Lang.T("Seret berkas ke island dan lepas di sini. Ambil lagi kapan saja dari tab Rak.")));
                    if (ConvertSetting) list.Add(Langkah(TurKind.Convert, title, Lang.T("Lepas di sini untuk mengubah format berkasnya.")));
                    if (ShelfOn && TourHasTab(PageShelf))
                    {
                        var tab = Langkah(TurKind.Panel, title, Lang.T("Berkas yang dititipkan ada di tab Rak. Seret keluar untuk memakainya."));
                        tab.Page = PageShelf;
                        list.Add(tab);
                    }
                    break;
                case "dock":
                    return DockList();
                case "suara":
                    string dictKey = settings.Get("dictate.key", "rctrl") == "ralt" ? Lang.T("Alt kanan") : Lang.T("Ctrl kanan");
                    list.Add(Langkah(TurKind.Rest, title, Lang.F("Tahan {0}, bicara, lalu lepas. Teksnya ditempel di aplikasi yang aktif.", dictKey)));
                    list.Add(Langkah(TurKind.Rest, title, Lang.T("Suruh Tepi menerima perintah seperti \"timer 25 menit\".")));
                    var need = Langkah(TurKind.Rest, title, Lang.T("Dikte membutuhkan layanan atau model. Statusnya ada di halaman ini."));
                    need.Link = "siap";
                    list.Add(need);
                    break;
                case "agen":
                    if (TourHasTab(PageAgents))
                    {
                        var tab = Langkah(TurKind.Panel, title, Lang.T("Agen yang sedang bekerja tampil di tab Agen."));
                        tab.Page = PageAgents;
                        list.Add(tab);
                    }
                    list.Add(Langkah(TurKind.Picture, title, Lang.T("Izin yang diminta agen dijawab di island.")));
                    var link = Langkah(TurKind.Rest, title, Lang.T("Agen disambungkan dari halaman Agen di Pengaturan."));
                    link.Link = "agents";
                    list.Add(link);
                    break;
            }
            return list;
        }
    }
}
