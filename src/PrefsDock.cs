using System;
using System.Collections.Generic;

namespace Tepi
{
    partial class Island
    {
        void SetDockChoice(string key, string value)
        {
            settings.Set(key, value);
            settings.Save();
            ApplyDock();
        }

        partial class PrefsWindow
        {
            // Dock page and its sub pages
            void DockRows(Action<string> cap, Action<KitRow> add)
            {
                bool on = settings.GetBool("dockbar.on", false), replacing = settings.GetBool("dockbar.replace", false);
                // The whole desktop look in one choice
                var desk = Seg(new[] { Lang.T("Biasa"), Lang.T("Bar atas") }, island.TopBarOn ? 1 : 0, i => { island.SetDesk(i == 1); Relayout(); });
                var deskRow = Row(Lang.T("Tampilan desktop"), Lang.T("Bar di tepi atas dengan menu, status, dan jam; island jadi notch di tengahnya"), desk);
                deskRow.Glyph = (char)0xE7F4;
                add(deskRow);
                var dock = Row(Lang.T("Dock"), Lang.T("Aplikasi, widget, dan jam di tepi bawah layar"), Switch("dockbar.on", false, v => { island.SetFlag("dockbar.on", v); Relayout(); }));
                dock.Glyph = (char)0xE8A9;
                add(dock);
                if (on || listing)
                {
                    var replace = Switch("dockbar.replace", false, v => { island.SetFlag("dockbar.replace", v); Relayout(); });
                    replace.Enabled = on;
                    var replaceRow = Row(Lang.T("Ganti taskbar Windows"), Lang.T("Start, tray, dan jam pindah ke dock; taskbar kembali saat dimatikan"), replace);
                    replaceRow.Glyph = (char)0xE75B;
                    add(replaceRow);
                    cap(Lang.T("Dock"));
                    add(SubRow("dock-look"));
                    add(SubRow("dock-behave"));
                    add(SubRow("dock-items"));
                    add(SubRow("dock-widgets"));
                    if (replacing || listing) add(SubRow("dock-taskbar"));
                }
                cap(Lang.T("Layar"));
                if (island.TopBarOn || listing) add(SubRow("dock-bar"));
                add(SubRow("dock-corners", settings.GetBool("corners.on", false) ? Lang.T("Sudut aktif nyala") : null));
            }

            // Dock › Tampilan
            void DockLookRows(Action<KitRow> add)
            {
                bool on = settings.GetBool("dockbar.on", false), replacing = settings.GetBool("dockbar.replace", false);
                string style = settings.Get("dockbar.style", "float");
                var styleSeg = Seg(new[] { Lang.T("Mengambang"), Lang.T("Selebar layar") }, style == "full" ? 1 : 0, i => island.SetDockChoice("dockbar.style", i == 1 ? "full" : "float"));
                styleSeg.Enabled = on;
                add(Row(Lang.T("Bentuk"), null, styleSeg));
                // A side dock needs the tray and clock somewhere else
                bool sideOk = !replacing || island.TopBarOn;
                string pos = settings.Get("dockbar.pos", "bottom");
                var posSeg = Seg(new[] { Lang.T("Bawah"), Lang.T("Kiri"), Lang.T("Kanan") }, pos == "left" ? 1 : pos == "right" ? 2 : 0, i => island.SetDockChoice("dockbar.pos", i == 1 ? "left" : i == 2 ? "right" : "bottom"));
                posSeg.Enabled = on && sideOk;
                add(Row(Lang.T("Posisi"), sideOk ? Lang.T("Di kiri atau kanan, Dock hanya berisi aplikasi; widget dan pratinjau jendela tampil di tepi bawah saja") : Lang.T("Kiri dan kanan tersedia saat Dock tidak menggantikan taskbar, atau saat tampilan bar atas dipakai"), posSeg));
                var sizeSlider = Slider(28, 64, 2, island.DockIconPx(), v => v + " px", v => island.SetDockChoice("dockbar.icon", v.ToString()));
                sizeSlider.Enabled = on;
                add(Row(Lang.T("Ukuran ikon"), null, sizeSlider));
                int mag = settings.GetBool("dockbar.magnify", true) ? settings.GetInt("dockbar.mag", 150) : 100;
                var magSlider = Slider(100, 200, 10, mag, v => v <= 100 ? Lang.T("Mati") : v + "%", v =>
                {
                    settings.Set("dockbar.magnify", v > 100);
                    island.SetDockChoice("dockbar.mag", v.ToString());
                });
                magSlider.Enabled = on;
                var magRow = Row(Lang.T("Perbesar saat disorot"), Lang.T("Ikon membesar seperti gelombang mengikuti kursor"), magSlider);
                magRow.Glyph = (char)0xE8A3;
                add(magRow);
                bool still = settings.Get("dockbar.magmode", "tetap") != "geser";
                var modeSeg = Seg(new[] { Lang.T("Tetap"), Lang.T("Bergeser") }, still ? 0 : 1, i => island.SetDockChoice("dockbar.magmode", i == 1 ? "geser" : "tetap"));
                modeSeg.Enabled = on;
                add(Row(Lang.T("Lebar Dock saat ikon membesar"), Lang.T("Tetap: ikon lain diam dan Dock tidak memanjang. Bergeser: ikon lain menyingkir dan Dock ikut melebar"), modeSeg));
                var markSeg = Seg(new[] { Lang.T("Jelas"), Lang.T("Klasik") }, settings.Get("dockbar.mark", "jelas") == "klasik" ? 1 : 0, i => island.SetDockChoice("dockbar.mark", i == 1 ? "klasik" : "jelas"));
                markSeg.Enabled = on;
                add(Row(Lang.T("Penanda aplikasi"), Lang.T("Jelas: titik tegas per jendela, ikon yang belum dibuka redup. Klasik mengembalikan titik kecil lama, sedikit lebih tegas di kaca"), markSeg));
                bool ownStart = System.IO.File.Exists(StartIconPath);
                var startBtn = Button(ownStart ? Lang.T("Kembalikan") : Lang.T("Pilih gambar…"), false, delegate
                {
                    if (System.IO.File.Exists(StartIconPath)) { try { System.IO.File.Delete(StartIconPath); } catch (Exception) { } }
                    else
                    {
                        string f = AskIconFile();
                        if (f == null || !SaveCustomIcon(f, StartIconPath)) return;
                    }
                    var d = island.dockWin;
                    if (d != null) d.StartIconChanged();
                    Relayout();
                });
                startBtn.Enabled = on;
                add(Row(Lang.T("Ikon Start"), ownStart ? Lang.T("Gambar pilihanmu") : Lang.T("Logo Windows. Ikon tiap aplikasi diganti lewat klik kanan ikonnya."), startBtn));
            }

            // Dock › Perilaku
            void DockBehaveRows(Action<string> cap, Action<KitRow> add)
            {
                bool on = settings.GetBool("dockbar.on", false), replacing = settings.GetBool("dockbar.replace", false);
                string hide = settings.Get("dockbar.hide", "never");
                var hidePick = Popup(new[] { Lang.T("Selalu tampil"), Lang.T("Otomatis"), Lang.T("Saat tertutup") }, hide == "auto" ? 1 : hide == "smart" ? 2 : 0, i =>
                {
                    island.SetDockChoice("dockbar.hide", i == 1 ? "auto" : i == 2 ? "smart" : "never");
                    Relayout();
                });
                hidePick.Enabled = on;
                add(Row(Lang.T("Sembunyikan dock"), Lang.T("Muncul lagi saat kursor menyentuh tepi bawah"), hidePick));
                if (hide == "auto" || listing)
                {
                    var onDesk = Switch("dockbar.desktop", true, null);
                    onDesk.Enabled = on && hide == "auto";
                    add(Row(Lang.T("Tetap tampil di desktop kosong"), Lang.T("Saat sembunyi otomatis dan tidak ada jendela di depan"), onDesk));
                }
                var reserve = Switch("dockbar.reserve", true, null);
                reserve.Enabled = on && !replacing && hide == "never";
                add(Row(Lang.T("Sisakan ruang untuk dock"), replacing ? Lang.T("Selalu, selama menggantikan taskbar") : Lang.T("Jendela yang dimaksimalkan berhenti di atas dock"), reserve));
                cap(Lang.T("Jendela"));
                var previews = Switch("dockbar.previews", true, null);
                previews.Enabled = on;
                var previewRow = Row(Lang.T("Pratinjau jendela"), Lang.T("Isi jendela langsung, saat kursor di atas aplikasi yang terbuka"), previews);
                previewRow.Glyph = (char)0xE7C4;
                add(previewRow);
                var allDesks = Switch("dockbar.alldesktops", false, null);
                allDesks.Enabled = on;
                var allDesksRow = Row(Lang.T("Jendela dari semua desktop"), Lang.T("Aplikasi yang terbuka di desktop virtual lain ikut tampil. Mati: hanya jendela desktop ini"), allDesks);
                allDesksRow.Glyph = (char)0xE7C4;
                add(allDesksRow);
                var clickMin = Switch("dockbar.clickmin", true, null);
                clickMin.Enabled = on;
                var clickMinRow = Row(Lang.T("Klik lagi untuk meminimalkan"), Lang.T("Ikon aplikasi yang sedang di depan, seperti taskbar Windows"), clickMin);
                clickMinRow.Glyph = (char)0xE921;
                add(clickMinRow);
                var fly = Switch("dockbar.fly", true, null);
                fly.Enabled = on;
                var flyRow = Row(Lang.T("Animasi minimize"), Lang.T("Jendela mengecil masuk ke ikonnya di Dock, dan tumbuh lagi saat dibuka"), fly);
                flyRow.Glyph = (char)0xE7C4;
                add(flyRow);
                cap(Lang.T("Lainnya"));
                var badges = Switch("dockbar.badges", true, null);
                badges.Enabled = on;
                var badgeRow = Row(Lang.T("Angka notifikasi"), Lang.T("Jumlah notifikasi Windows di ikon aplikasinya"), badges);
                badgeRow.Glyph = (char)0xEA8F;
                add(badgeRow);
                var moreSw = Switch("search.more", false, v => { island.SetFlag("search.more", v); if (!v) StartCard.DropMore(); });
                moreSw.Enabled = on;
                var moreRow = Row(Lang.T("Hasil tambahan di kapsul cari"), Lang.T("Perintah offline, jendela, baris Pengaturan, Jalankan, dan clipboard"), moreSw);
                moreRow.Glyph = (char)0xE721;
                add(moreRow);
            }

            // Dock › Aplikasi dan folder
            void DockItemRows(Action<string> cap, Action<KitRow> add)
            {
                bool on = settings.GetBool("dockbar.on", false);
                var pins = island.DockPins();
                var clear = Button(Lang.T("Lepas semua"), false, delegate { island.SetDockPins(new List<string>()); Relayout(); });
                clear.Enabled = pins.Count > 0;
                var pinRow = Row(Lang.T("Aplikasi tersemat"), pins.Count == 0 ? Lang.T("Klik kanan aplikasi yang terbuka di dock, lalu Sematkan") : Lang.F("{0} aplikasi; seret ikon untuk mengurutkan, seret ke atas untuk melepas", pins.Count), clear);
                pinRow.Glyph = (char)0xE718;
                add(pinRow);
                var again = Button(Lang.T("Ambil"), false, delegate { island.ImportTaskbarPins(true); Relayout(); });
                var againRow = Row(Lang.T("Dari taskbar Windows"), Lang.T("Salin aplikasi yang tersemat di taskbar, dengan urutannya"), again);
                againRow.Glyph = (char)0xE896;
                add(againRow);
                var stacks = island.DockStacks();
                var stackBtn = Button(stacks.Count > 0 ? Lang.T("Lepas semua") : Lang.T("Pilih folder…"), false, delegate
                {
                    if (island.DockStacks().Count > 0) island.SetDockStacks(new List<FolderStack>());
                    else using (var d = new System.Windows.Forms.FolderBrowserDialog { Description = Lang.T("Folder untuk Dock"), ShowNewFolderButton = false })
                        if (d.ShowDialog() == System.Windows.Forms.DialogResult.OK) island.AddDockStack(d.SelectedPath);
                    Relayout();
                });
                stackBtn.Enabled = on;
                var stackRow = Row(Lang.T("Folder di Dock"), stacks.Count == 0 ? Lang.T("Folder yang diseret ke Dock tersemat; isinya dibaca saat diklik") : Lang.F("{0} folder; klik untuk berkas terbaru sebagai daftar atau kisi", stacks.Count), stackBtn);
                stackRow.Glyph = (char)0xE8B7;
                add(stackRow);
                cap(Lang.T("Di ujung Dock"));
                var shelfOn = Switch("dockbar.shelf", true, null);
                shelfOn.Enabled = on;
                var shelfRow = Row(Lang.T("Rak di Dock"), Lang.T("Jatuhkan berkas ke Rak, klik untuk membuka isinya"), shelfOn);
                shelfRow.Glyph = (char)0xE7B8;
                add(shelfRow);
                var dlOn = Switch("dockbar.downloads", island.TopBarOn, v => { island.SetFlag("dockbar.downloads", v); });
                dlOn.Enabled = on;
                var dlRow = Row(Lang.T("Unduhan di Dock"), Lang.T("Klik untuk sepuluh berkas terbaru; cincin tampil selama mengunduh"), dlOn);
                dlRow.Glyph = (char)0xE896;
                add(dlRow);
                var binOn = Switch("dockbar.trash", island.TopBarOn, v => { island.SetFlag("dockbar.trash", v); });
                binOn.Enabled = on;
                var binRow = Row(Lang.T("Recycle Bin di Dock"), Lang.T("Jatuhkan berkas untuk membuangnya; klik kanan untuk mengosongkan"), binOn);
                binRow.Glyph = (char)0xE74D;
                add(binRow);
            }

            // Dock › Widget
            void DockWidgetRows(Action<KitRow> add)
            {
                bool on = settings.GetBool("dockbar.on", false), replacing = settings.GetBool("dockbar.replace", false);
                string[] notes = { "Jam dan tanggal; klik membuka Ringkasan", "Sampul, judul, dan tombol putar", "Pemakaian tertinggi dan agen yang bekerja", "Saat timer berjalan", "Butuh kota di Pengaturan › Pengingat", "Hanya di laptop", "CPU dan RAM, dibaca tiap 3 detik", "Satu bar per drive; ruang kosong saat disorot", "Unduh dan unggah, grafik semenit terakhir", "Tanggal hari ini dan acara berikutnya dari jadwal; klik membuka kalender" };
                char[] glyphs = { (char)0xE823, (char)0xE8D6, (char)0xEC4A, (char)0xE916, (char)0xE753, (char)0xE83F, (char)0xE9D9, (char)0xEDA2, (char)0xE701, (char)0xE787 };
                for (int i = 0; i < DockWidgetIds.Length; i++)
                {
                    // Clock and battery sit in the tray corner while replacing
                    if (replacing && (DockWidgetIds[i] == "clock" || DockWidgetIds[i] == "battery")) continue;
                    var ws = Switch("dockbar.w." + DockWidgetIds[i], DockWidgetDefault(DockWidgetIds[i]), null);
                    ws.Enabled = on;
                    var wr = Row(Lang.T(DockWidgetNames[i]), Lang.T(notes[i]), ws);
                    wr.Glyph = glyphs[i];
                    add(wr);
                }
            }

            // Dock › Pengganti taskbar
            void DockTaskbarRows(Action<KitRow> add)
            {
                bool live = settings.GetBool("dockbar.on", false) && settings.GetBool("dockbar.replace", false);
                var search = Switch("dockbar.search", true, null);
                search.Enabled = live;
                add(Row(Lang.T("Tombol cari"), null, search));
                var view = Switch("dockbar.taskview", false, null);
                view.Enabled = live;
                add(Row(Lang.T("Tombol semua jendela"), Lang.T("Task View, sama dengan Win+Tab"), view));
                var winkey = Switch("dockbar.winkey", true, null);
                winkey.Enabled = live;
                var winkeyRow = Row(Lang.T("Tombol Windows membuka Tepi Start"), Lang.T("Juga Win+S, Win+A, Win+N, Win+X, Ctrl+Esc, dan Win+angka sesuai urutan Dock; pintasan Win lain tetap jalan"), winkey);
                winkeyRow.Glyph = (char)0xE765;
                add(winkeyRow);
                var keynav = Switch("dockbar.keynav", true, null);
                keynav.Enabled = live;
                add(Row(Lang.T("Win+T memilih aplikasi di Dock"), Lang.T("Dock mengambil keyboard sampai Esc; ketikan huruf langsung kembali ke aplikasi"), keynav));
                var trayReset = Button(Lang.T("Kembalikan"), false, delegate { island.ResetTrayPlan(); Relayout(); });
                trayReset.Enabled = live && island.TrayArranged;
                var trayRow = Row(Lang.T("Urutan ikon tray"), island.TrayArranged ? Lang.T("Diatur sendiri lewat ikon pensil di kisi tray") : Lang.T("Mengikuti Windows; diatur lewat ikon pensil di kisi tray"), trayReset);
                trayRow.Glyph = (char)0xE8CB;
                add(trayRow);
                var trayLost = Switch("dockbar.traylost", true, null);
                trayLost.Enabled = live && settings.GetBool("dockbar.tray", true);
                add(Row(Lang.T("Pengganti ikon tray yang tidak diterima"), Lang.T("Aplikasi yang berjalan tanpa jendela dan ikonnya tidak sampai ke Dock tampil di kisi tray; klik membuka aplikasinya"), trayLost));
            }

            // Dock › Bar atas
            void DockBarRows(Action<KitRow> add)
            {
                bool bar = island.TopBarOn;
                Func<KitSwitch, KitSwitch> gate = s => { s.Enabled = bar; return s; };
                var hideRow = Row(Lang.T("Sembunyikan bar atas otomatis"), Lang.T("Muncul saat kursor menyentuh tepi atas; aplikasi memakai layar penuh"), gate(Switch("bar.hide", false, v => island.SetBarHide(v))));
                hideRow.Glyph = (char)0xE8A0;
                add(hideRow);
                var menuRow = Row(Lang.T("Menu asli aplikasi"), Lang.T("Aplikasi yang punya menu klasik menampilkan menunya sendiri di bar, bukan Berkas, Edit, dan Tampilan"), gate(Switch("bar.appmenu", true, null)));
                menuRow.Glyph = (char)0xE700;
                add(menuRow);
                var diskRow = Row(Lang.T("Disk di bar atas"), null, gate(Switch("bar.disk", true, null)));
                diskRow.Glyph = (char)0xEDA2;
                add(diskRow);
                var netRow = Row(Lang.T("Kecepatan internet di bar atas"), null, gate(Switch("bar.net", true, null)));
                netRow.Glyph = (char)0xE701;
                add(netRow);
                var lyricRow = Row(Lang.T("Lirik di bar atas"), Lang.T("Baris yang sedang dinyanyikan, di kanan island. Selama itu island tidak menampilkan lirik, dan disk serta kecepatan internet di bar disembunyikan"), gate(Switch("bar.lyric", false, v => { island.SetFlag("bar.lyric", v); island.Kick(); })));
                lyricRow.Glyph = (char)0xE8D6;
                add(lyricRow);
                var desksRow = Row(Lang.T("Desktop virtual di bar atas"), Lang.T("Satu titik per desktop, yang aktif terisi; klik membuka Task View"), gate(Switch("bar.desktops", false, v => { island.SetFlag("bar.desktops", v); island.ApplyDesktops(); })));
                desksRow.Glyph = (char)0xE7C4;
                add(desksRow);
            }

            // Dock › Sudut layar
            void DockCornerRows(Action<KitRow> add)
            {
                var cornersRow = Row(Lang.T("Sudut layar membulat"), Lang.T("Pojok layar melengkung; tidak ikut screenshot"), Switch("screen.corners", false, v => island.SetFlag("screen.corners", v)));
                cornersRow.Glyph = (char)0xE7F4;
                add(cornersRow);
                HotCornerRows(add);
            }
        }
    }
}
