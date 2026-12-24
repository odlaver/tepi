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
                cap(Lang.T("Dock"));
                var dock = Row(Lang.T("Dock"), Lang.T("Aplikasi, widget, dan jam di tepi bawah layar"), Switch("dockbar.on", false, v => { island.SetFlag("dockbar.on", v); Relayout(); }));
                dock.Glyph = (char)0xE8A9;
                add(dock);
                if (!on && !listing)
                {
                    add(Turunan("Ganti taskbar Windows", "Ukuran ikon", "Sembunyikan dock", "Aplikasi dan folder", "Widget", "Tampilan", "Perilaku", "Pengganti taskbar"));
                    return;
                }
                var replace = Switch("dockbar.replace", false, v => { island.SetFlag("dockbar.replace", v); Relayout(); });
                replace.Enabled = on;
                var replaceRow = Row(Lang.T("Ganti taskbar Windows"), Lang.T("Start, tray, dan jam pindah ke dock; taskbar kembali saat dimatikan"), replace);
                replaceRow.Glyph = (char)0xE75B;
                add(replaceRow);
                var sizeSlider = Slider(28, 64, 2, island.DockIconPx(), v => v + " px", v => island.SetDockChoice("dockbar.icon", v.ToString()));
                sizeSlider.Enabled = on;
                add(Row(Lang.T("Ukuran ikon"), null, sizeSlider));
                string hide = settings.Get("dockbar.hide", "never");
                var hidePick = Popup(new[] { Lang.T("Selalu tampil"), Lang.T("Otomatis"), Lang.T("Saat tertutup") }, hide == "auto" ? 1 : hide == "smart" ? 2 : 0, i =>
                {
                    island.SetDockChoice("dockbar.hide", i == 1 ? "auto" : i == 2 ? "smart" : "never");
                    Relayout();
                });
                hidePick.Enabled = on;
                add(Row(Lang.T("Sembunyikan dock"), Lang.T("Muncul lagi saat kursor menyentuh tepi bawah"), hidePick));
                cap(Lang.T("Isi Dock"));
                add(SubRow("dock-items"));
                add(SubRow("dock-widgets"));
                cap(Lang.T("Lainnya"));
                add(SubRow("dock-look"));
                add(SubRow("dock-behave"));
                add(SubRow("dock-taskbar"));
            }

            // Dock › Tampilan
            void DockLookRows(Action<string> cap, Action<KitRow> add)
            {
                bool on = settings.GetBool("dockbar.on", false), replacing = settings.GetBool("dockbar.replace", false);
                cap(Lang.T("Bentuk"));
                string style = settings.Get("dockbar.style", "float");
                var styleSeg = Seg(new[] { Lang.T("Mengambang"), Lang.T("Selebar layar") }, style == "full" ? 1 : 0, i => island.SetDockChoice("dockbar.style", i == 1 ? "full" : "float"));
                styleSeg.Enabled = on;
                add(Row(Lang.T("Bentuk"), null, styleSeg));
                // A side dock needs the tray and clock somewhere else
                bool sideOk = !replacing || island.TopBarOn;
                string pos = settings.Get("dockbar.pos", "bottom");
                var posSeg = Seg(new[] { Lang.T("Bawah"), Lang.T("Kiri"), Lang.T("Kanan") }, pos == "left" ? 1 : pos == "right" ? 2 : 0, i => island.SetDockChoice("dockbar.pos", i == 1 ? "left" : i == 2 ? "right" : "bottom"));
                posSeg.Enabled = on && sideOk;
                add(Row(Lang.T("Posisi"), sideOk ? Lang.T("Di kiri atau kanan, Dock hanya berisi aplikasi") : Lang.T("Kiri dan kanan tersedia saat Dock tidak menggantikan taskbar, atau saat tampilan bar atas dipakai"), posSeg));
                var markSeg = Seg(new[] { Lang.T("Jelas"), Lang.T("Klasik") }, settings.Get("dockbar.mark", "jelas") == "klasik" ? 1 : 0, i => island.SetDockChoice("dockbar.mark", i == 1 ? "klasik" : "jelas"));
                markSeg.Enabled = on;
                add(Row(Lang.T("Tanda aplikasi terbuka"), Lang.T("Jelas: satu titik per jendela, sampai tiga"), markSeg));
                bool ownStart = System.IO.File.Exists(StartIconPath);
                var startBtn = Button(ownStart ? Lang.T("Kembalikan") : Lang.T("Pilih gambar…"), false, delegate
                {
                    if (System.IO.File.Exists(StartIconPath)) { try { System.IO.File.Delete(StartIconPath); } catch (Exception) { } }
                    else
                    {
                        string f = AskIconFile(this);
                        if (f == null || !SaveCustomIcon(f, StartIconPath)) return;
                    }
                    var d = island.dockWin;
                    if (d != null) d.StartIconChanged();
                    Relayout();
                });
                startBtn.Enabled = on;
                add(Row(Lang.T("Ikon Start"), ownStart ? Lang.T("Gambar pilihanmu") : Lang.T("Logo Windows. Ikon tiap aplikasi diganti lewat klik kanan ikonnya."), startBtn));
                cap(Lang.T("Pembesaran"));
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
                var modeSeg = Seg(new[] { Lang.T("Dock tetap"), Lang.T("Dock melebar") }, still ? 0 : 1, i => island.SetDockChoice("dockbar.magmode", i == 1 ? "geser" : "tetap"));
                modeSeg.Enabled = on;
                add(Row(Lang.T("Saat ikon membesar"), Lang.T("Dock tetap diam, atau melebar mengikuti ikon"), modeSeg));
            }

            // Dock › Perilaku
            void DockBehaveRows(Action<string> cap, Action<KitRow> add)
            {
                bool on = settings.GetBool("dockbar.on", false), replacing = settings.GetBool("dockbar.replace", false);
                string hide = settings.Get("dockbar.hide", "never");
                cap(Lang.T("Tampil"));
                if (hide == "auto" || listing)
                {
                    var onDesk = Switch("dockbar.desktop", true, null);
                    onDesk.Enabled = on && hide == "auto";
                    add(Row(Lang.T("Tetap tampil di desktop kosong"), Lang.T("Saat sembunyi otomatis dan tidak ada jendela di depan"), onDesk));
                }
                var reserve = Switch("dockbar.reserve", true, null);
                reserve.Enabled = on && !replacing && hide == "never";
                add(Row(Lang.T("Sisakan ruang untuk dock"), replacing ? Lang.T("Selalu, selama menggantikan taskbar") : Lang.T("Jendela yang dimaksimalkan berhenti di atas dock"), reserve));
                var badges = Switch("dockbar.badges", true, null);
                badges.Enabled = on;
                var badgeRow = Row(Lang.T("Angka notifikasi"), Lang.T("Jumlah notifikasi Windows di ikon aplikasinya"), badges);
                badgeRow.Glyph = (char)0xEA8F;
                add(badgeRow);
                cap(Lang.T("Jendela"));
                var previews = Switch("dockbar.previews", true, null);
                previews.Enabled = on;
                var previewRow = Row(Lang.T("Pratinjau jendela"), Lang.T("Isi jendela langsung, saat kursor di atas aplikasi yang terbuka"), previews);
                previewRow.Glyph = (char)0xE7C4;
                add(previewRow);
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
                cap(Lang.T("Lanjutan"));
                var groupExe = Switch("dockbar.groupexe", true, null);
                groupExe.Enabled = on;
                var groupExeRow = Row(Lang.T("Gabungkan jendela satu aplikasi"), Lang.T("Semua jendela dari aplikasi yang sama jadi satu ikon, termasuk profil Chrome atau Edge yang berbeda"), groupExe);
                groupExeRow.Glyph = (char)0xE7C4;
                add(groupExeRow);
                var neat = Switch("dockbar.neaticons", true, null);
                neat.Enabled = on;
                var neatRow = Row(Lang.T("Rapikan ikon"), Lang.T("Ikon kotak diberi sudut bulat dan ikon kecil diperbesar supaya seragam. Berlaku setelah Tepi dibuka ulang"), neat);
                neatRow.Glyph = (char)0xE91B;
                add(neatRow);
                var allDesks = Switch("dockbar.alldesktops", false, null);
                allDesks.Enabled = on;
                var allDesksRow = Row(Lang.T("Jendela dari semua desktop"), Lang.T("Klik hanya memilih jendela di desktop ini. Jendela di desktop lain lewat pratinjau atau klik kanan"), allDesks);
                allDesksRow.Glyph = (char)0xE7C4;
                add(allDesksRow);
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
                cap(Lang.T("Aplikasi"));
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
                        if (FocusHome.Ask(d, this) == System.Windows.Forms.DialogResult.OK) island.AddDockStack(d.SelectedPath);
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
                string[] notes = { "Jam dan tanggal; klik membuka Ringkasan", "Sampul, judul, dan tombol putar", "Pemakaian tertinggi dan agen yang bekerja", "Saat timer berjalan", "Butuh kota di Pengaturan › Lokasi dan pengingat", "Hanya di laptop", "CPU dan RAM, dibaca tiap 3 detik", "Satu bar per drive; ruang kosong saat disorot", "Unduh dan unggah, grafik semenit terakhir", "Tanggal hari ini dan acara berikutnya dari jadwal; klik membuka kalender" };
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
            void DockTaskbarRows(Action<string> cap, Action<KitRow> add)
            {
                bool live = settings.GetBool("dockbar.on", false) && settings.GetBool("dockbar.replace", false);
                cap(Lang.T("Tombol"));
                var search = Switch("dockbar.search", true, null);
                search.Enabled = live;
                add(Row(Lang.T("Tombol cari"), null, search));
                var view = Switch("dockbar.taskview", false, null);
                view.Enabled = live;
                add(Row(Lang.T("Tombol semua jendela"), Lang.T("Task View, sama dengan Win+Tab"), view));
                cap(Lang.T("Keyboard"));
                var winkey = Switch("dockbar.winkey", true, null);
                winkey.Enabled = live;
                var winkeyRow = Row(Lang.T("Tombol Windows membuka Tepi Start"), Lang.T("Win+S, Win+A, Win+N, dan Win+angka ikut Dock"), winkey);
                winkeyRow.Glyph = (char)0xE765;
                add(winkeyRow);
                cap(Lang.T("Tray"));
                var trayReset = Button(Lang.T("Kembalikan"), false, delegate { island.ResetTrayPlan(); Relayout(); });
                trayReset.Enabled = live && island.TrayArranged;
                var trayRow = Row(Lang.T("Urutan ikon tray"), island.TrayArranged ? Lang.T("Diatur sendiri lewat ikon pensil di kisi tray") : Lang.T("Mengikuti Windows; diatur lewat ikon pensil di kisi tray"), trayReset);
                trayRow.Glyph = (char)0xE8CB;
                add(trayRow);
                var trayLost = Switch("dockbar.traylost", true, null);
                trayLost.Enabled = live && settings.GetBool("dockbar.tray", true);
                add(Row(Lang.T("Pengganti ikon tray yang tidak diterima"), Lang.T("Aplikasi tanpa jendela yang ikonnya tidak sampai ke Dock tampil di kisi tray"), trayLost));
                cap(Lang.T("Lanjutan"));
                var keynav = Switch("dockbar.keynav", true, null);
                keynav.Enabled = live;
                add(Row(Lang.T("Win+T memilih aplikasi di Dock"), Lang.T("Dock mengambil keyboard sampai Esc; ketikan huruf langsung kembali ke aplikasi"), keynav));
            }

            // Bar atas dan sudut
            void BarRows(Action<string> cap, Action<KitRow> add)
            {
                bool bar = island.TopBarOn;
                Func<KitSwitch, KitSwitch> gate = s => { s.Enabled = bar; return s; };
                cap(Lang.T("Bar atas"));
                // The whole desktop look in one switch
                var desk = new KitSwitch { Checked = bar, Size = new System.Drawing.Size((int)(46 * Ui), (int)(26 * Ui)) };
                desk.CheckedChanged += delegate { if (building) return; island.SetDesk(desk.Checked); Relayout(); };
                var deskRow = Row(Lang.T("Bar atas"), Lang.T("Menu, status, dan jam di tepi atas; island jadi notch di tengahnya"), desk);
                deskRow.Glyph = (char)0xE7F4;
                add(deskRow);
                if (bar || listing)
                {
                    var hideRow = Row(Lang.T("Sembunyikan bar atas otomatis"), Lang.T("Muncul saat kursor menyentuh tepi atas; aplikasi memakai layar penuh"), gate(Switch("bar.hide", false, v => island.SetBarHide(v))));
                    hideRow.Glyph = (char)0xE8A0;
                    add(hideRow);
                    cap(Lang.T("Isi bar"));
                    var diskRow = Row(Lang.T("Disk di bar atas"), null, gate(Switch("bar.disk", true, null)));
                    diskRow.Glyph = (char)0xEDA2;
                    add(diskRow);
                    var netRow = Row(Lang.T("Kecepatan internet di bar atas"), null, gate(Switch("bar.net", true, null)));
                    netRow.Glyph = (char)0xE701;
                    add(netRow);
                    var desksRow = Row(Lang.T("Desktop virtual di bar atas"), Lang.T("Satu titik per desktop, yang aktif terisi; klik membuka Task View"), gate(Switch("bar.desktops", false, v => { island.SetFlag("bar.desktops", v); island.ApplyDesktops(); })));
                    desksRow.Glyph = (char)0xE7C4;
                    add(desksRow);
                }
                else add(Turunan("Sembunyikan bar atas otomatis", "Disk di bar atas", "Kecepatan internet di bar atas", "Desktop virtual di bar atas", "Menu asli aplikasi"));
                cap(Lang.T("Sudut layar"));
                var cornersRow = Row(Lang.T("Sudut layar membulat"), Lang.T("Pojok layar melengkung; tidak ikut screenshot"), Switch("screen.corners", false, v => island.SetFlag("screen.corners", v)));
                cornersRow.Glyph = (char)0xE7F4;
                add(cornersRow);
                var late = new List<KitRow>();
                HotCornerRows(add, late.Add);
                if (bar || listing)
                {
                    var menuRow = Row(Lang.T("Menu asli aplikasi"), Lang.T("Menu milik aplikasi, bila aplikasinya punya"), gate(Switch("bar.appmenu", true, null)));
                    menuRow.Glyph = (char)0xE700;
                    late.Add(menuRow);
                }
                if (late.Count == 0) return;
                cap(Lang.T("Lanjutan"));
                foreach (var r in late) add(r);
            }
        }
    }
}
