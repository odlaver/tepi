using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    // Rows of each Settings page
    partial class Island
    {
        partial class PrefsWindow
        {
            // Sections; search only fills the list
            void Build(string id, List<KitRow> rows, bool show)
            {
                listing = !show;
                var group = new List<KitRow>();
                string head = null;
                KitLipat fold = null;
                Action flush = delegate
                {
                    if (fold != null) CloseLanjutan(fold, group);
                    fold = null;
                    if (show) Group(group);
                    group = new List<KitRow>();
                };
                // Caption waits for its first row
                Action<string> cap = c => { flush(); head = c; };
                Action<KitRow> add = r =>
                {
                    if (!(r is KitTurunan)) rows.Add(r);
                    // Advanced rows start folded
                    if (show && head != null && head == Lang.T("Lanjutan"))
                    {
                        if (fold == null) group.Add(fold = NewLanjutan(id));
                        fold.Body.Add(r);
                        return;
                    }
                    if (show && head != null) { Caption(head); head = null; }
                    group.Add(r);
                };
                switch (id)
                {
                    case "mulai": MulaiRows(cap, add); break;
                    case "profil":
                        cap(Lang.T("Susunan"));
                        // Search finds the page by name
                        if (!show) add(SubRow("profil"));
                        ProfileRows(add, cap);
                        break;
                    case "look": LookRows(cap, add); break;
                    case "packs": PackRows(cap, add); break;
                    case "island": IslandRows(cap, add); break;
                    case "idle": IdleRows(cap, add); break;
                    case "home": HomeRows(cap, add); break;
                    case "tabs": TabRows(cap, add); break;
                    case "system": ActivityRows(cap, add); break;
                    case "island-app": ExceptRows(cap, add); break;
                    case "dock": DockRows(cap, add); break;
                    case "dock-look": DockLookRows(cap, add); break;
                    case "dock-behave": DockBehaveRows(cap, add); break;
                    case "dock-items": DockItemRows(cap, add); break;
                    case "dock-widgets": cap(Lang.T("Widget")); DockWidgetRows(add); break;
                    case "dock-taskbar": DockTaskbarRows(cap, add); break;
                    case "bar": BarRows(cap, add); break;
                    case "music": MusicRows(cap, add); break;
                    case "messages": MessageRows(cap, add); break;
                    case "notif-app": NotifAppRows(cap, add); break;
                    case "remind": RemindRows(cap, add); break;
                    case "remind-sehat": BreakRows(cap, add); break;
                    case "files": FileRows(cap, add); break;
                    case "files-rec": cap(Lang.T("Rekam")); ScreenRecRows(add); break;
                    case "files-terima": cap(Lang.T("Terima")); TerimaRows(cap, add); break;
                    case "files-tidy": TidyRows(cap, add); break;
                    case "dikte": DictateRows(add, cap); break;
                    case "dikte-hasil": cap(Lang.T("Hasil")); DictateResultRows(add); break;
                    case "dikte-perintah": VoiceRows(cap, add); break;
                    case "siap": SiapRows(add, cap); break;
                    case "ai": AiRows(add, cap); break;
                    case "akun": AccountRows(cap, add); break;
                    case "phone": PhoneRows(cap, add); break;
                    case "akun-kulia": case "akun-notion": case "akun-todoist": case "akun-ical": case "akun-spotify":
                        SourceRows(id, add, cap, show);
                        break;
                    case "agents": AgentRows(cap, add); break;
                    case "agents-skrip": ScriptRows(cap, add); break;
                    case "agents-hook": HookRows(cap, add); break;
                    case "agents-remote": cap(Lang.T("WSL dan SSH")); AgentRemoteRows(add); break;
                    case "general": GeneralRows(cap, add); break;
                    case "general-data": DataRows(cap, add); break;
                    case "keys": KeyRowsPage(cap, add); break;
                    case "keys-win":
                        cap(Lang.T("Tata jendela"));
                        foreach (var d in Hotkeys) if (IsWindowHotkey(d.Id)) add(HotkeyRow(d));
                        break;
                    case "keys-prompter":
                        cap(Lang.T("Teleprompter"));
                        foreach (var d in Hotkeys) if (d.Prompter) add(HotkeyRow(d));
                        break;
                    case "access": AccessRows(cap, add); break;
                    case "bantuan": HelpRows(cap, add); break;
                    case "tur": TourRows(cap, add); break;
                    case "about": AboutRows(cap, add); break;
                    case "beban": LoadRows(add, cap); break;
                    case "sehat": HealthRows(add, cap); break;
                }
                flush();
            }

            void LookRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Tema"));
                add(ThemeRow());
                AutoDarkRows(r =>
                {
                    if (r.Title == Lang.T("Mode gelap Windows otomatis")) Retitle(r, "Jadwal gelap Windows", null);
                    add(r);
                });
                cap(Lang.T("Kaca"));
                string mat = island.MaterialChoice;
                add(Row(Lang.T("Gaya kaca"), island.winPlainGlass ? Lang.T("Windows meminta tanpa transparansi, Hitam pekat dipakai") : Lang.T("Hitam pekat paling hemat daya"),
                    Seg(new[] { Lang.T("Cair"), Lang.T("Buram"), Lang.T("Hitam pekat") }, mat == "frost" ? 1 : mat == "solid" ? 2 : 0, i =>
                    {
                        island.SetChoice("material", i == 1 ? "frost" : i == 2 ? "solid" : "liquid");
                        BeginInvoke(new Action(Relayout));
                    })));
                // Clarity stays; the rest is Advanced
                var more = new List<KitRow>();
                GlassRows(r =>
                {
                    if (r.Title != Lang.T("Tingkat bening")) { more.Add(r); return; }
                    Retitle(r, "Kejernihan kaca", "Bening menambah pelat tipis di bawah teks");
                    add(r);
                }, mat);
                MorphRows(more.Add);
                cap(Lang.T("Warna"));
                var names = new List<string>();
                int at = 0;
                string accent = settings.Get("accent", "");
                for (int i = 0; i < Accents.Length; i++) { names.Add(Lang.T(Accents[i][0])); if (Accents[i][1] == accent) at = i; }
                bool custom = island.CustomOn;
                var accentPick = Popup(names.ToArray(), at, i => island.SetAccentHex(Accents[i][1]));
                accentPick.Enabled = !custom;
                add(Row(Lang.T("Warna aksen"), custom ? Lang.T("Warna sendiri sedang dipakai") : settings.Get("theme.pack", "").Length > 0 ? Lang.T("Paket tema bisa menimpanya") : null, accentPick));
                add(Row(Lang.T("Pakai warna sendiri"), Lang.T("Menimpa warna paket tema, gambarnya tetap"), Switch("look.custom", false, on =>
                {
                    island.SetCustom(on);
                    BeginInvoke(new Action(Relayout));
                })));
                if (custom)
                {
                    add(ColorRow("bg", Lang.T("Latar"), Lang.T("Klik untuk memilih atau ambil dari layar")));
                    add(ColorRow("text", Lang.T("Teks"), ContrastNote()));
                    add(ColorRow("accent", Lang.T("Aksen"), Lang.T("Klik untuk memilih atau ambil dari layar")));
                    KitRow saved = null;
                    saved = Row(Lang.T("Simpan jadi paket"), Lang.T("Ke folder themes, lalu bisa ditambah gambar"), Button(Lang.T("Simpan"), false, delegate
                    {
                        try { saved.Detail = Lang.F("Tersimpan sebagai {0}", island.SaveCustomPack()); }
                        catch (Exception ex) { saved.Detail = Lang.T("Gagal menyimpan"); Log.Write("save pack: " + ex.Message); }
                        saved.Invalidate();
                    }));
                    add(saved);
                }
                add(SubRow("packs"));
                cap(Lang.T("Lanjutan"));
                foreach (var r in more)
                {
                    if (r.Title == Lang.T("Kilau ikut kursor")) Retitle(r, "Kilau ikut kursor", "Tepi kaca menyala di dekat kursor. Sedikit menambah kerja CPU");
                    else if (r.Title == Lang.T("Ikuti Windows")) Retitle(r, "Ikuti transparansi Windows", "Hitam pekat saat transparansi Windows mati");
                    else if (r.Title == Lang.T("Bentuk cair")) Retitle(r, "Bentuk cair", "Gelembung samping menyatu dan lepas seperti tetesan");
                    add(r);
                }
            }

            void PackRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Paket"));
                var packs = new List<string> { Lang.T("Tanpa") };
                packs.AddRange(ThemePacks());
                int packAt = Math.Max(0, packs.IndexOf(settings.Get("theme.pack", "")));
                add(Row(Lang.T("Paket"), Lang.T("Ekstrak ZIP ke folder themes; theme.ini langsung di folder paket"), Popup(packs.ToArray(), packAt, i =>
                {
                    settings.Set("theme.pack", i == 0 ? "" : packs[i]);
                    settings.Save();
                    island.ApplyPack();
                    Relayout();
                })));
                add(Row(Lang.T("Daftar paket belum diperbarui?"), Lang.T("Pindai ulang folder themes setelah menambahkan paket"), Button(Lang.T("Muat ulang"), false, delegate { Relayout(); })));
                add(Row(Lang.T("Suara sapaan paket tema"), null, Switch("theme.voice", true, null)));
                add(Row(Lang.T("Pembuat paket"), Lang.T("Gambar, sapaan, dan suara, di situs Tepi"), Button(Lang.T("Buka"), false, delegate { OpenUrl("https://odlaver.github.io/tepi/pack/"); })));
                cap(Lang.T("Lanjutan"));
                add(Row(Lang.T("Folder paket"), null, Button(Lang.T("Buka"), false, delegate
                {
                    string dir = System.IO.Path.Combine(Settings.Dir, "themes");
                    try { System.IO.Directory.CreateDirectory(dir); Process.Start("explorer.exe", "\"" + dir + "\""); } catch (Exception) { }
                })));
            }

            void IslandRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Utama"));
                add(Row(Lang.T("Island"), settings.GetBool("island.on", true) ? Lang.T("Mati: hanya Dock. Notifikasi dan pengingat tampil di atas Dock")
                    : Lang.T("Hanya muncul untuk izin agen, dikte, teleprompter, cermin, dan ubah format"), Switch("island.on", true, on => { island.SetIslandOn(on); Relayout(); })));
                add(PlaceRow());
                int place = island.placeMode;
                if (place == PlaceTop)
                    add(Row(Lang.T("Geser posisi"), null, Slider(-40, 40, 5, settings.GetInt("position", 0), v => v == 0 ? Lang.T("tengah") : (v < 0 ? Lang.T("kiri") : Lang.T("kanan")) + " " + Math.Abs(v) + "%",
                        v => { island.SetLayout("position", v); Preview(); })));
                else if (place == PlaceTopLeft || place == PlaceTopRight)
                    add(Row(Lang.T("Jarak dari pojok"), null, Slider(0, 240, 4, (int)island.placeInset, v => v + " px", v => island.SetPlaceValue("place.inset", v))));
                else
                    add(Row(Lang.T("Tinggi"), Lang.T("Dari tepi atas layar"), Slider(0, 100, 2, (int)Math.Round(island.placeY * 100), v => v + "%", v => island.SetPlaceValue("place.y", v))));
                var screens = Screen.AllScreens;
                var labels = new string[screens.Length];
                string chosen = settings.Get("monitor", "");
                int screenAt = 0;
                for (int i = 0; i < screens.Length; i++)
                {
                    labels[i] = Lang.F("Layar {0}", i + 1) + (screens[i].Primary ? " · " + Lang.T("utama") : "");
                    if (chosen.Length > 0 ? screens[i].DeviceName == chosen : screens[i].Primary) screenAt = i;
                }
                var mon = Popup(labels, screenAt, i => island.UseMonitor(screens[i].Primary ? "" : screens[i].DeviceName));
                mon.Enabled = screens.Length > 1;
                add(Row(Lang.T("Monitor"), null, mon));

                cap(Lang.T("Membuka panel"));
                string mode = settings.Get("mini", "auto");
                add(Row(Lang.T("Mode mini"), Lang.T("Otomatis: mini saat tertutup atau diam"),
                    Seg(new[] { Lang.T("Normal"), Lang.T("Mini"), Lang.T("Otomatis") }, mode == "normal" ? 0 : mode == "mini" ? 1 : 2, i => island.SetMiniMode(i == 0 ? "normal" : i == 1 ? "mini" : "auto"))));
                add(Row(Lang.T("Notifikasi saat mini"), null, Switch("mini.notif", true, null)));
                bool byClick = settings.Get("panel.open", "hover") == "click";
                var delay = Slider(150, 800, 50, settings.GetInt("panel.delay", 330), v => v + " ms", v => { settings.Set("panel.delay", v); settings.Save(); });
                delay.Enabled = !byClick;
                add(PanelOpenRow());
                if (!byClick || listing) add(Row(Lang.T("Jeda sebelum panel terbuka"), null, delay));
                else delay.Dispose();

                cap(Lang.T("Bentuk"));
                add(Row(Lang.T("Menempel di tepi layar"), Lang.T("Bentuk notch yang menyatu dengan tepi"), Switch("dock", true, null)));
                add(Row(Lang.T("Garis cahaya"), Lang.T("Progres timer, unduhan, dan cas; kilau saat pesan masuk"), Switch("edge.light", true, null)));
                add(Row(Lang.T("Lebar panel"), null, Slider(440, 640, 8, (int)island.PanelW, v => v + " px", v => { island.SetLayout("panel.width", v); Preview(); })));

                cap(Lang.T("Isi island"));
                add(SubRow("idle"));
                add(SubRow("home"));
                add(SubRow("tabs"));
                add(SubRow("system"));
                add(SubRow("island-app"));

                cap(Lang.T("Lanjutan"));
                var reserve = Switch("reserve.top", false, on => { settings.Set("reserve.top", on); settings.Save(); island.ApplyReserve(); });
                bool sideNow = place == PlaceLeft || place == PlaceRight;
                reserve.Enabled = !sideNow;
                add(Row(Lang.T("Sisakan ruang di tepi atas"), sideNow ? Lang.T("Hanya untuk letak di atas") : Lang.T("Jendela yang dimaksimalkan mulai di bawah island"), reserve));
            }

            void ExceptRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Aplikasi"));
                var rules = island.ExceptRules();
                foreach (var rule in rules)
                {
                    var r = rule;
                    var modes = new[] { Lang.T("Sembunyikan island"), Lang.T("Tanpa notifikasi"), Lang.T("Hapus dari daftar") };
                    var appRow = Row(r.Name, r.Exe, Popup(modes, r.Mode == ExceptQuiet ? 1 : 0, i =>
                    {
                        if (i == 2) rules.Remove(r);
                        else r.Mode = i == 1 ? ExceptQuiet : ExceptHide;
                        island.SaveExceptRules(rules);
                        if (i == 2) BeginInvoke(new Action(Relayout));
                    }));
                    appRow.Glyph = '\uE71D';
                    add(appRow);
                }
                KitButton pick = null;
                pick = Button(Lang.T("Pilih aplikasi"), false, delegate
                {
                    var m = new ContextMenuStrip();
                    foreach (var app in island.OpenApps())
                    {
                        var a = app;
                        bool listed = rules.Exists(x => x.Exe == a.Exe);
                        m.Items.Add(new ToolStripMenuItem(a.Name, null, delegate
                        {
                            rules.Add(a);
                            island.SaveExceptRules(rules);
                            BeginInvoke(new Action(Relayout));
                        }) { Enabled = !listed, ToolTipText = a.Exe });
                    }
                    if (m.Items.Count == 0) m.Items.Add(new ToolStripMenuItem(Lang.T("Tidak ada jendela aplikasi yang terbuka")) { Enabled = false });
                    MenuLook.Apply(m, true);
                    m.Closed += delegate { BeginInvoke(new Action(m.Dispose)); };
                    m.Show(pick, new Point(0, pick.Height));
                });
                add(Row(Lang.T("Tambah aplikasi"), Lang.T("Island menyingkir atau diam saat aplikasinya di depan"), pick));
            }

            void IdleRows(Action<string> cap, Action<KitRow> add)
            {
                // Only means something while eyes show
                bool eyesOn = settings.GetBool("island.eyes", true);
                cap(Lang.T("Saat diam"));
                add(Row(Lang.T("Mata"), null, Switch("island.eyes", true, on => { island.SetFlag("island.eyes", on); BeginInvoke(new Action(Relayout)); })));
                if (eyesOn || listing)
                {
                    var face = Seg(new[] { Lang.T("Mata"), Lang.T("Jam") }, settings.Get("idle.face", "eyes") == "clock" ? 1 : 0, i => { island.SetChoice("idle.face", i == 1 ? "clock" : "eyes"); BeginInvoke(new Action(Relayout)); });
                    face.Enabled = eyesOn;
                    add(Row(Lang.T("Tampilan saat diam"), face.Enabled ? Lang.T("Isi island ketika tidak ada aktivitas") : Lang.T("Nyalakan Mata dulu"), face));
                }
                add(ClockFontRow());
                if (!eyesOn && !listing) add(Turunan("Tampilan saat diam", "Ikuti kursor", "Ikut irama"));
                if (eyesOn || listing)
                {
                    cap(Lang.T("Mata"));
                    var follow = Switch("island.follow", true, null);
                    follow.Enabled = eyesOn;
                    add(Row(Lang.T("Ikuti kursor"), follow.Enabled ? Lang.T("Mata melirik ke arah kursor") : Lang.T("Nyalakan Mata dulu"), follow));
                    var beat = Switch("eyes.beat", false, on => { island.SetFlag("eyes.beat", on); island.Kick(); });
                    beat.Enabled = eyesOn;
                    add(Row(Lang.T("Ikut irama"), beat.Enabled ? Lang.T("Mata di Mini melompat kecil mengikuti ketukan lagu") : Lang.T("Nyalakan Mata dulu"), beat));
                }
                cap(Lang.T("Layar santai"));
                add(Row(Lang.T("Layar santai"), Lang.T("Jam besar saat laptop lama tidak disentuh"), Switch("idle.screen", false, on => { island.SetFlag("idle.screen", on); BeginInvoke(new Action(Relayout)); })));
                bool idleOn = settings.GetBool("idle.screen", false);
                if (idleOn || listing)
                {
                    int idleMin = settings.GetInt("idle.screen.min", 5);
                    var idleAfter = Seg(new[] { "2 " + Lang.T("menit"), "5 " + Lang.T("menit"), "10 " + Lang.T("menit") }, idleMin <= 2 ? 0 : idleMin >= 10 ? 2 : 1, i => island.SetChoice("idle.screen.min", (i == 0 ? 2 : i == 1 ? 5 : 10).ToString()));
                    idleAfter.Enabled = idleOn;
                    add(Row(Lang.T("Muncul setelah"), null, idleAfter));
                }
                else add(Turunan("Muncul setelah"));
                cap(Lang.T("Isi samping"));
                var slotNames = Array.ConvertAll(SlotNames, n => Lang.T(n));
                foreach (var slot in new[] { new[] { "idle.left", "Isi kiri" }, new[] { "idle.right", "Isi kanan" } })
                {
                    string sk = slot[0];
                    add(Row(Lang.T(slot[1]), Lang.T("Di samping mata atau jam saat island diam"), Popup(slotNames, Math.Max(0, Array.IndexOf(SlotIds, settings.Get(sk, ""))), i => { island.SetChoice(sk, SlotIds[i]); BeginInvoke(new Action(Relayout)); })));
                }
                DateRows(cap, add);

            }

            void HomeRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Urutan"));
                add(Row(Lang.T("Urutan kartu"), Lang.T("Otomatis: yang sedang berjalan naik ke atas"),
                    Seg(new[] { Lang.T("Otomatis"), Lang.T("Sesuai daftar") }, island.HomeAuto ? 0 : 1, i => { island.SetChoice("home.sort", i == 1 ? "list" : "auto"); Preview(PageHome); })));
                cap(Lang.T("Kartu yang tampil"));
                // Shown in order, hidden after
                var cards = new List<HomeCard>(island.homeCards);
                foreach (HomeCard c in Enum.GetValues(typeof(HomeCard))) if (!cards.Contains(c)) cards.Add(c);
                foreach (var c in cards) add(CardRow(c));
            }

            void TabRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Gaya"));
                string style = settings.Get("tabs.style", "auto");
                add(Row(Lang.T("Gaya tab"), Lang.T("Otomatis: titik bila tab banyak"),
                    Seg(new[] { Lang.T("Otomatis"), Lang.T("Ikon"), Lang.T("Titik") }, style == "icons" ? 1 : style == "dots" ? 2 : 0, i => island.SetChoice("tabs.style", i == 1 ? "icons" : i == 2 ? "dots" : "auto"))));
                bool tabHoverOn = settings.Get("tabs.trigger", "click") == "hover";
                add(Row(Lang.T("Pindah tab"), Lang.T("Gulir roda mouse selalu bisa"),
                    Seg(new[] { Lang.T("Klik"), Lang.T("Arahkan kursor") }, tabHoverOn ? 1 : 0, i => island.SetChoice("tabs.trigger", i == 1 ? "hover" : "click"))));
                var openNames = new List<string> { Lang.T("Tab pertama") };
                foreach (var n in PageNames) openNames.Add(Lang.T(n));
                int openAt = Array.IndexOf(PageIds, settings.Get("panel.first", "")) + 1;
                add(Row(Lang.T("Dibuka di"), null, Popup(openNames.ToArray(), Math.Max(0, openAt), i => island.SetLayout("panel.first", i > 0 ? PageIds[i - 1] : ""))));
                cap(Lang.T("Tab yang tampil"));
                // Shown in panel order, hidden after
                var order = new List<int>(island.tabs);
                for (int pg = 0; pg < PageNames.Length; pg++) if (!order.Contains(pg)) order.Add(pg);
                foreach (int pg in order) add(TabRow(pg));
            }

            void ActivityRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Keyboard"));
                add(Row("Caps Lock", Lang.T("HUD saat ditekan, penanda selama nyala"), Switch("keys.caps", true, null)));
                add(Row("Num Lock, Scroll Lock", Lang.T("HUD saat ditekan"), Switch("keys.num", false, null)));
                add(Row(Lang.T("Bahasa input"), Lang.T("HUD saat layout keyboard berganti"), Switch("keys.lang", true, null)));
                cap(Lang.T("Aktivitas"));
                add(Row(Lang.T("Flashdisk"), Lang.T("Saat dicolok, dengan tombol Buka dan Keluarkan"), Switch("drives", true, null)));
                add(Row(Lang.T("Kelas yang berlangsung"), null, Switch("class.island", true, null)));
                add(Row(Lang.T("Progres unduhan"), null, Switch("downloads", true, null)));
            }

            void MusicRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Island"));
                add(Row(Lang.T("Sembunyikan pemutar media"), Lang.T("Mata dan jam tetap tampil di island"), Switch("island.media.hide", false, null)));
                cap(Lang.T("Lirik"));
                add(Row(Lang.T("Lirik di island"), null, Switch("lyrics", true, null)));
                var barLyric = Switch("bar.lyric", false, v => { island.SetFlag("bar.lyric", v); island.Kick(); });
                barLyric.Enabled = island.TopBarOn;
                var barRow = Row(Lang.T("Lirik di bar atas"), barLyric.Enabled ? Lang.T("Menggantikan lirik di island selama nyala") : Lang.T("Nyalakan Bar atas dulu"), barLyric);
                barRow.Glyph = '\uE8D6';
                add(barRow);
                add(Row(Lang.T("Jendela lirik"), Lang.T("Di jendela sendiri, bisa digeser dan diubah ukurannya"), ParentSwitch("lyrics.win", false)));
                if (settings.GetBool("lyrics.win", false) || listing)
                {
                    string lk = island.LyricLook;
                    string[] looks = { "album", "kaca", "live", "tembus" };
                    add(Row(Lang.T("Latar jendela lirik"), null, Popup(new[] { Lang.T("Sampul album"), Lang.T("Kaca"), Lang.T("Liquid glass"), Lang.T("Tembus") }, Math.Max(0, Array.IndexOf(looks, lk)), i => island.SetLyricLook(looks[i]))));
                    add(Row(Lang.T("Terjemahan lirik"), Lang.T("Lewat layanan AI pilihanmu, sekali per lagu"), Switch("lyrics.translate", false, null)));
                }
                else add(Turunan("Latar jendela lirik", "Terjemahan lirik"));
                add(Row(Lang.T("Huruf latin"), Lang.T("Bacaan latin untuk lirik Korea dan Jepang; kanji tetap"), Switch("lyrics.latin", false, null)));
                add(Row(Lang.T("Cari lirik online"), Lang.T("Judul, artis, dan durasi ke LRCLIB, cadangannya NetEase"), Switch("lyrics.online", true, null)));
                cap(Lang.T("Gelombang"));
                add(Row(Lang.T("Gelombang suara"), null, Switch("visualizer", true, null)));
            }

            void MessageRows(Action<string> cap, Action<KitRow> add)
            {
                bool notifOn = settings.GetBool("notif", true);
                cap(Lang.T("Pesan"));
                add(Row(Lang.T("Notifikasi pesan"), null, Switch("notif", true, on => { island.SetFlag("notif", on); Relayout(); })));
                // Message options only while messages show
                if (notifOn || listing)
                {
                    var body = Switch("notif.content", true, null);
                    body.Enabled = notifOn;
                    add(Row(Lang.T("Tampilkan isi pesan"), body.Enabled ? null : Lang.T("Ikut notifikasi pesan"), body));
                    string tint = settings.Get("notif.tint", "penuh");
                    add(Row(Lang.T("Warna aplikasi"), Lang.T("Lingkaran pengirim memakai warna aplikasinya"),
                        Seg(new[] { Lang.T("Penuh"), Lang.T("Lembut"), Lang.T("Mati") }, tint == "lembut" ? 1 : tint == "mati" ? 2 : 0, i => island.SetChoice("notif.tint", i == 1 ? "lembut" : i == 2 ? "mati" : "penuh"))));
                    string share = settings.Get("share.mode", "auto");
                    add(Row(Lang.T("Mode berbagi layar"), Lang.T("Isi pesan disamarkan saat berbagi layar"),
                        Seg(new[] { Lang.T("Otomatis"), Lang.T("Nyala"), Lang.T("Mati") }, share == "on" ? 1 : share == "off" ? 2 : 0, i => island.SetChoice("share.mode", i == 1 ? "on" : i == 2 ? "off" : "auto"))));
                }
                else add(Turunan("Tampilkan isi pesan", "Warna aplikasi", "Mode berbagi layar", "Banner pesan", "Cegah notifikasi ganda", "Aplikasi dan pengirim"));
                cap(Lang.T("Kapan ditahan"));
                add(Row(Lang.T("Mode rapat"), Lang.T("Mic dipakai lebih dari 20 detik: notifikasi biasa ditahan"), Switch("meeting", true, null)));
                add(Row(Lang.T("Tahan notifikasi saat fokus"), Lang.T("Dirangkum saat fokus selesai; pengirim prioritas tetap muncul"), Switch("focus.hold", true, null)));
                add(Row(Lang.T("Senyap"), Lang.T("Hanya izin, tenggat, sholat, timer, kode OTP, dan panggilan yang muncul"), Switch("dnd", false, null)));
                add(Row(Lang.T("Senyap ikut Windows"), Lang.T("Ikut menyala saat Jangan ganggu Windows aktif"), Switch("dnd.follow", false, null)));
                if (!notifOn && !listing) return;
                cap(Lang.T("Notifikasi ganda"));
                bool tepiBanner = settings.Get("notif.banner", "auto") == "tepi";
                add(Row(Lang.T("Banner pesan"), tepiBanner ? Lang.T("Tepi selalu muncul; banner Windows perlu dimatikan") : Lang.T("Tepi muncul hanya bila banner Windows aplikasinya mati"),
                    Seg(new[] { Lang.T("Otomatis"), "Tepi" }, tepiBanner ? 1 : 0, i => { settings.Set("notif.banner", i == 1 ? "tepi" : "auto"); settings.Save(); Relayout(); })));
                // Tepi first: banners off, or back
                int muted = settings.Get("notif.muted", "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).Length;
                if (muted == 0)
                    add(Row(Lang.T("Cegah notifikasi ganda"), Lang.T("Matikan banner Windows untuk chat, panggilan, dan screenshot"),
                        Button(Lang.T("Jadikan utama"), true, delegate
                        {
                            int n = island.MakeTepiPrimary();
                            island.ShowOk('\uE73E', n > 0 ? Lang.F("Banner Windows dimatikan untuk {0} aplikasi", n) : Lang.T("Banner Windows sudah mati"), Lang.T("Semua notifikasi lewat Tepi"), true);
                            Relayout();
                        })));
                else
                    add(Row(Lang.T("Cegah notifikasi ganda"), Lang.F("Banner Windows dimatikan untuk {0} aplikasi", muted),
                        Button(Lang.T("Kembalikan banner Windows"), false, delegate { island.RestoreWindowsBanners(); Relayout(); })));
                var doubled = island.DoubledApps();
                if (tepiBanner && doubled.Count > 0)
                    add(Row(Lang.T("Banner Windows masih nyala"), string.Join(", ", doubled.ToArray()), Button(Lang.T("Buka pengaturan Windows"), false, delegate { try { ShellApp.Open("ms-settings:notifications"); } catch (Exception ex) { Log.Write("ms-settings: " + ex.Message); } })));
                cap(null);
                add(SubRow("notif-app"));
            }

            void NotifAppRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Aplikasi dan pengirim"));
                add(ListRow(Lang.T("Aplikasi chat tambahan"), Lang.T("Nama aplikasi dipisah koma, Enter menyimpan"), "notif.apps", "Element, Zalo"));
                add(ListRow(Lang.T("Pengirim prioritas"), Lang.T("Tetap muncul saat Senyap, Enter menyimpan"), "notif.vip", Lang.T("Ibu, dosen")));
            }

            void RemindRows(Action<string> cap, Action<KitRow> add)
            {
                PrayRows(cap, add);
                IbadahRows(add, cap);
                cap(Lang.T("Timer fokus"));
                add(Row(Lang.T("Istirahat fokus"), null, Slider(1, 30, 1, settings.GetInt("focus.break", 5), v => v + Lang.T(" menit"), v => { settings.Set("focus.break", v); settings.Save(); })));
                cap(null);
                add(SubRow("remind-sehat"));
            }

            void BreakRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Kesehatan"));
                add(Row(Lang.T("Minum air"), null, ParentSwitch("drink", false)));
                if (settings.GetBool("drink", false) || listing)
                {
                    add(Row(Lang.T("Selang minum"), null, Slider(30, 120, 15, settings.GetInt("drink.every", 60), v => v + Lang.T(" menit"), v => { settings.Set("drink.every", v); settings.Save(); })));
                    add(Row(Lang.T("Target harian"), null, Slider(4, 12, 1, island.DrinkGoal, v => v + Lang.T(" gelas"), v => { settings.Set("drink.goal", v); settings.Save(); })));
                    add(Row(Lang.T("Suara minum"), null, SoundSetting("sound.drink", Lang.T("Bawaan"))));
                }
                else add(Turunan("Selang minum", "Target harian", "Suara minum"));
                add(Row(Lang.T("Istirahat mata 20-20-20"), Lang.T("Tiap 20 menit di layar, pandang jauh 20 detik"), ParentSwitch("eyes", false)));
                if (settings.GetBool("eyes", false) || listing)
                    add(Row(Lang.T("Suara istirahat mata"), null, SoundSetting("sound.eyes", Lang.T("Bawaan"))));
                else add(Turunan("Suara istirahat mata"));
                add(Row(Lang.T("Peregangan"), null, ParentSwitch("stretch", false)));
                if (settings.GetBool("stretch", false) || listing)
                {
                    add(Row(Lang.T("Selang peregangan"), null, Slider(30, 120, 15, settings.GetInt("stretch.every", 60), v => v + Lang.T(" menit"), v => { settings.Set("stretch.every", v); settings.Save(); })));
                    add(Row(Lang.T("Suara peregangan"), null, SoundSetting("sound.stretch", Lang.T("Bawaan"))));
                }
                else add(Turunan("Selang peregangan", "Suara peregangan"));
            }

            void FileRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Rak"));
                add(Row(Lang.T("Rak berkas"), Lang.T("Jalur berkas saja, hanya di memori"), ParentSwitch("shelf", true)));
                bool shelfOn = settings.GetBool("shelf", true);
                if (shelfOn || listing)
                {
                    var keepSw = Switch("shelf.keep", false, on => { settings.Set("shelf.keep", on); settings.Save(); island.SaveShelf(); });
                    keepSw.Enabled = shelfOn;
                    add(Row(Lang.T("Simpan isi rak"), Lang.T("Jalur berkas tetap ada setelah Tepi dibuka lagi"), keepSw));
                    int[] expireAt = { 0, 24, 72 };
                    var expire = Popup(new[] { Lang.T("Tidak"), Lang.T("Setelah 1 hari"), Lang.T("Setelah 3 hari") },
                        Math.Max(0, Array.IndexOf(expireAt, settings.GetInt("shelf.expire", 0))), i => { settings.Set("shelf.expire", expireAt[i]); settings.Save(); });
                    expire.Enabled = shelfOn;
                    add(Row(Lang.T("Kosongkan rak otomatis"), null, expire));
                }
                else add(Turunan("Simpan isi rak", "Kosongkan rak otomatis"));
                add(Row(Lang.T("Ubah format"), Lang.T("Kotak di samping Rak saat berkas diseret ke island"), Switch("convert", true, null)));
                cap(Lang.T("Clipboard"));
                add(Row(Lang.T("Riwayat clipboard"), Lang.T("Teks, gambar, dan berkas; kata sandi dan token dilewati"), ParentSwitch("clipboard", false)));
                bool clipOn = settings.GetBool("clipboard", false);
                if (clipOn || listing)
                {
                    var clipKeep = Switch("clip.save", false, on => island.SetClipSave(on));
                    clipKeep.Enabled = clipOn;
                    add(Row(Lang.T("Simpan riwayat"), Lang.T("Terenkripsi, tetap ada setelah Tepi dibuka lagi"), clipKeep));
                }
                else add(Turunan("Simpan riwayat"));
                CaptureRows(cap, add);
                cap(Lang.T("Lainnya"));
                add(SubRow("files-terima"));
                add(KirimRow());
                add(SubRow("files-tidy"));
            }

            void TidyRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Rapikan"));
                add(Row(Lang.T("Rapikan Downloads"), Lang.T("Berkas lepas dipindah ke folder per jenis; bisa diurungkan 1 jam"), Switch("tidy", false, on => { island.SetFlag("tidy", on); Relayout(); })));
                bool tidyOn = settings.GetBool("tidy", false);
                if (tidyOn || listing)
                {
                    int[] nudgeAt = { 0, 5, 15, 30 };
                    var nudge = Popup(new[] { Lang.T("Tidak pernah"), Lang.F("{0} berkas", 5), Lang.F("{0} berkas", 15), Lang.F("{0} berkas", 30) },
                        Math.Max(0, Array.IndexOf(nudgeAt, settings.GetInt("tidy.nudge", 15))), i => { settings.Set("tidy.nudge", nudgeAt[i]); settings.Save(); });
                    nudge.Enabled = tidyOn;
                    add(Row(Lang.T("Tawarkan saat"), Lang.T("Jumlah berkas lepas sebelum Tepi bertanya"), nudge));
                }
                else add(Turunan("Tawarkan saat"));
                add(Row(Lang.T("Susunan folder"), Lang.T("Folder lama tidak diubah"), Seg(new[] { Lang.T("Per jenis"), Lang.T("Tahun, lalu jenis") }, settings.Get("tidy.layout", "type") == "year" ? 1 : 0, i => { settings.Set("tidy.layout", i == 1 ? "year" : "type"); settings.Save(); })));
                add(Row(Lang.T("Rapikan sekarang"), Lang.T("Berkas yang masih diunduh atau dipakai dilewati"), Button(Lang.T("Rapikan"), false, delegate { island.RunTidy(); })));
                int undoLeft = island.TidyUndoLeft();
                if (undoLeft > 0) add(Row(Lang.T("Urungkan rapikan terakhir"), Lang.F("Masih bisa {0} menit lagi", undoLeft), Button(Lang.T("Urungkan"), false, delegate { island.UndoTidy(); Relayout(); })));
            }

            void AccountRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("HP"));
                add(SubRow("phone"));
                cap(Lang.T("Tugas dan jadwal"));
                add(SubRow("akun-kulia"));
                add(SubRow("akun-notion"));
                add(SubRow("akun-todoist"));
                add(SubRow("akun-ical"));
                cap(Lang.T("Musik"));
                add(SubRow("akun-spotify"));
            }

            void PhoneRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("HP"));
                var phoneSw = Switch("phone", false, on =>
                {
                    // Saved so it starts with Tepi
                    settings.Set("phone", on);
                    settings.Save();
                    if (on) island.StartPhone(); else island.StopPhone();
                    BeginInvoke(new Action(Relayout));
                });
                if (island.phone != null) phoneSw.Checked = true;
                add(Row(Lang.T("Hubungkan HP"), Lang.T("Tepi di Android, lewat Wi-Fi yang sama"), phoneSw));
                if (island.phone == null || !island.phone.IsPaired)
                    add(Row(Lang.T("Aplikasi di HP"), Lang.T("Tepi untuk Android 8 ke atas, gratis"), Button(Lang.T("Unduh"), false, delegate { OpenUrl("https://github.com/odlaver/tepi-android/releases/latest"); })));
                if (island.phone != null)
                {
                    if (island.phone.Error != null) add(Row(island.phone.Error, null, null));
                    string pc = PhoneLink.Address() + ":" + island.phone.Port;
                    string pair = island.phone.Code;
                    add(Row(pair != null ? pair : island.phone.IsPaired ? Lang.F("Tersambung ke {0}", island.phone.Device) : Lang.T("Belum ada HP"),
                        pair != null ? Lang.F("Alamat {0} · berlaku 5 menit", pc) : Lang.F("Alamat {0}", pc),
                        Button(island.phone.IsPaired ? Lang.T("Ganti HP") : Lang.T("Buat kode"), false, delegate { island.phone.Forget(); island.phone.NewCode(); Relayout(); })));
                    if (pair != null)
                    {
                        var link = island.phone;
                        var qr = new KitQr(PhoneLink.PairLink(link.Port, pair, island.phoneRelay != null ? island.phoneRelay.Base : null)) { Size = new Size((int)(168 * Ui), (int)(168 * Ui)), AccessibleName = Lang.T("Kode QR pasangan") };
                        // Paired, expired, or replaced: rebuild
                        qr.StillValid = () => link.Code == pair;
                        qr.Expired += () => BeginInvoke(new Action(Relayout));
                        var qrRow = Row(Lang.T("Pindai dari HP"), Lang.T("Di HP: buka Tepi › Laptop › Pindai QR"), qr);
                        qrRow.Height = (int)(188 * Ui);
                        add(qrRow);
                    }
                }
                // Meaningless until a phone is linked
                bool linked = island.phone != null;
                if (!linked && !listing) { add(Turunan("Notifikasi HP", "Kode OTP", "Clipboard dari HP", "Tawarkan kirim ke HP saat menyalin", "Tunggu balasan dari HP saat agen selesai", "Antrean perintah dari HP", "Sambung dari mana saja (relay)")); return; }
                cap(Lang.T("Dari HP"));
                var fromNotifs = Switch("phone.notifs", true, null);
                var fromOtp = Switch("phone.otp", true, null);
                var fromClip = Switch("phone.clip", true, null);
                var offerClip = Switch("phone.clip.offer", true, null);
                fromNotifs.Enabled = fromOtp.Enabled = fromClip.Enabled = offerClip.Enabled = linked;
                add(Row(Lang.T("Notifikasi HP"), linked ? Lang.T("Pesan dari HP ikut masuk ke Pesan. Filter aplikasi diatur di HP") : Lang.T("Nyalakan Hubungkan HP dulu"), fromNotifs));
                add(Row(Lang.T("Kode OTP"), linked ? Lang.T("Di island; hilang dari clipboard 1 menit kemudian") : Lang.T("Nyalakan Hubungkan HP dulu"), fromOtp));
                add(Row(Lang.T("Clipboard dari HP"), linked ? Lang.T("Teks yang kamu kirim atau bagikan dari HP masuk ke clipboard laptop") : Lang.T("Nyalakan Hubungkan HP dulu"), fromClip));
                add(Row(Lang.T("Tawarkan kirim ke HP saat menyalin"), linked ? Lang.T("Setelah kamu menyalin teks, island bertanya 4 detik; klik untuk kirim. Kata sandi dan token tidak ditawarkan") : Lang.T("Nyalakan Hubungkan HP dulu"), offerClip));
                AgentReplyRows(cap, add, linked);
                RelayRows(cap, add, linked);
            }

            // Opt-in: Claude Code's Stop waits for a reply typed on the phone
            void AgentReplyRows(Action<string> cap, Action<KitRow> add, bool linked)
            {
                cap(Lang.T("Agen dan HP"));
                var replySw = Switch("agent.reply", false, on => { island.SetReply(on); BeginInvoke(new Action(Relayout)); });
                replySw.Enabled = linked;
                var row = Row(Lang.T("Tunggu balasan dari HP saat agen selesai"), linked ? Lang.T("Claude Code menunggu balasanmu dari HP, lalu lanjut dengan isinya. Terminal tampak sibuk selama menunggu. Lepas lalu hubungkan lagi Claude Code sekali") : Lang.T("Nyalakan Hubungkan HP dulu"), replySw);
                row.Glyph = '\uE8BD';
                add(row);
                if (settings.GetBool("agent.reply", false) || listing)
                    add(Row(Lang.T("Batas tunggu balasan"), Lang.T("Lewat batas ini, agen berhenti seperti biasa"),
                        Slider(AgentReply.WaitMin, AgentReply.WaitMax, 60, AgentReply.Wait(settings.GetInt("agent.reply.wait", AgentReply.WaitDefault)), v => (v / 60) + Lang.T(" mnt"), v => island.SetReplyWait(v))));
                else add(Turunan("Batas tunggu balasan"));
                // Phone commands into a running Claude Code session, at its next Stop; on by default
                var queueSw = Switch("agent.queue", true, on => island.SetQueue(on));
                queueSw.Enabled = linked;
                var qrow = Row(Lang.T("Antrean perintah dari HP"), linked ? Lang.T("Dari HP kamu bisa kirim perintah ke sesi Claude Code yang sedang jalan. Dikirim saat agen selesai giliran (atau langsung bila sedang menunggu balasan), maksimal 5 antre, hilang setelah 30 menit. Tidak pernah diketik ke terminal") : Lang.T("Nyalakan Hubungkan HP dulu"), queueSw);
                qrow.Glyph = '\uE756';
                add(qrow);
            }

            KitRow relayRow;

            // Phone off the home Wi-Fi: through the relay server
            void RelayRows(Action<string> cap, Action<KitRow> add, bool linked)
            {
                cap(Lang.T("Di luar Wi-Fi"));
                var relaySw = Switch("phone.relay.on", false, on =>
                {
                    settings.Set("phone.relay.on", on);
                    settings.Save();
                    island.ApplyRelay();
                    BeginInvoke(new Action(Relayout));
                });
                relaySw.Enabled = linked;
                var swRow = Row(Lang.T("Sambung dari mana saja (relay)"), linked ? Lang.T("Tanpa Wi-Fi yang sama, lewat server relay; isi tetap terenkripsi") : Lang.T("Nyalakan Hubungkan HP dulu"), relaySw);
                swRow.Glyph = '\uE774';
                add(swRow);
                if (!settings.GetBool("phone.relay.on", false) && !listing) { add(Turunan("Alamat relay", "Status relay")); return; }
                var f = new KitField(Ui, false, PhoneRelay.Example, 200);
                f.Box.Text = settings.Get("phone.relay", PhoneRelay.DefaultUrl);
                var row = Row(Lang.T("Alamat relay"), Lang.T("Server relay milikmu sendiri, lihat relay/README.md. Enter menyimpan; HP pindai QR lagi"), f);
                row.Glyph = '\uE71B';
                Action save = delegate
                {
                    string v = f.Box.Text.Trim().TrimEnd('/');
                    if (v.Length > 0 && !PhoneRelay.UrlOk(v)) { Say(row, Lang.T("Pakai https, atau http untuk localhost")); return; }
                    if (v == settings.Get("phone.relay", PhoneRelay.DefaultUrl)) return;
                    settings.Set("phone.relay", v);
                    settings.Save();
                    island.ApplyRelay();
                    Say(row, Lang.T("Tersimpan"));
                    RelayStatus();
                };
                f.Submit = save;
                f.Box.LostFocus += delegate { save(); };
                add(row);
                relayRow = Row(Lang.T("Status relay"), RelayText(), null);
                relayRow.Glyph = '\uE701';
                add(relayRow);
            }

            string RelayText()
            {
                var r = island.phoneRelay;
                if (r == null) return Lang.T("Mati");
                return r.Connected ? Lang.T("Tersambung") : Lang.T("Terputus, mencoba lagi");
            }

            // Link went up or down
            internal void RelayStatus() { Say(relayRow, RelayText()); }

            void AgentRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Agen"));
                island.HooksInstalled();
                add(Row("Claude Code", island.hookProfiles == 0 ? Lang.T("tidak ditemukan") : island.hooksOn ? Lang.F("terhubung · {0} profil", island.hookProfiles) : Lang.T("belum terhubung"),
                    AgentButton(island.hookProfiles > 0, island.hooksOn, delegate { island.ToggleHooks(); Relayout(); })));
                foreach (var agentId in AgentSetup.Ids)
                {
                    string aid = agentId;
                    bool present = AgentSetup.Present(aid), on = false;
                    try { on = present && AgentSetup.Installed(aid); } catch (Exception) { }
                    var agentRow = Row(AgentSetup.Label(aid), !present ? Lang.T("tidak ditemukan") : on ? Lang.T("terhubung") : Lang.T("belum terhubung"),
                        AgentButton(present, on, delegate { island.ToggleAgent(aid); Relayout(); }));
                    agentRow.Glyph = '\uE756';
                    add(agentRow);
                }
                cap(Lang.T("Saat agen bekerja"));
                // One switch: every agent's quota
                var quota = new KitSwitch { Checked = island.QuotaOn, Size = new Size((int)(46 * Ui), (int)(26 * Ui)) };
                quota.CheckedChanged += delegate { if (building) return; island.SetQuota(quota.Checked); Relayout(); };
                add(Row(Lang.T("Kuota agen"), island.QuotaNote(), quota));
                add(Row(Lang.T("Suara agen"), Lang.T("Saat agen minta izin atau selesai, dan saat --run selesai"), Switch("sound.agent", false, null)));
                // Read-only, local: transcripts touched in the last 30 minutes, tail only
                var discover = Row(Lang.T("Temukan sesi Claude yang sudah berjalan"), Lang.T("Saat Tepi mulai, sesi Claude Code yang aktif 30 menit terakhir muncul sebagai diam. Hanya dibaca di laptop ini, tidak dikirim"),
                    Switch("agent.discover", true, on => island.SetDiscover(on)));
                discover.Glyph = '\uE721';
                add(discover);
                // Phone protocol 5: the session page on the phone reads the conversation, on request only
                var chatRow = Row(Lang.T("Tampilkan percakapan di HP"), Lang.T("Halaman sesi di HP menampilkan pesanmu, balasan Claude, dan nama alat yang dipakai, dibaca dari transkrip saat halaman itu dibuka. Hanya ke HP yang terhubung, terenkripsi"),
                    Switch("agent.chat", true, on => island.SetChat(on)));
                chatRow.Glyph = '\uE8BD';
                add(chatRow);
                AgentHistoryRows(add);
                cap(Lang.T("Lanjutan"));
                add(SubRow("agents-skrip"));
                add(SubRow("agents-hook"));
                add(SubRow("agents-remote"));
            }

            void ScriptRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Skrip"));
                var actRow = Row(Lang.T("Aktivitas dari skrip"), Lang.T("Tepi.exe --activity: judul, progres, dan tombol di island"), Switch("activity.on", false, on => island.SetScriptActs(on)));
                actRow.Glyph = '\uE756';
                add(actRow);
                var itemRow = Row(Lang.T("Butir dari skrip"), Lang.T("Tepi.exe --item: paling banyak 3 butir di bar atas atau Dock"), Switch("items.on", false, on => island.SetScriptItems(on)));
                itemRow.Glyph = '\uE8EC';
                add(itemRow);
                cap(Lang.T("MCP"));
                var mcpRow = Row(Lang.T("Server MCP"), Lang.T("Aplikasi AI di laptop ini bisa memakai Tepi"), Switch("mcp.on", false, on => { island.SetMcp(on); Relayout(); }));
                mcpRow.Glyph = '\uE943';
                add(mcpRow);
                if (settings.GetBool("mcp.on", false) || listing)
                {
                    var mcpCopy = Row(Lang.T("Konfigurasi MCP"), Lang.T("Perintah Tepi.exe --mcp dalam format JSON"), Button(Lang.T("Salin konfigurasi"), false, delegate { island.CopyMcpConfig(); }));
                    mcpCopy.Glyph = '\uE8C8';
                    add(mcpCopy);
                }
                else add(Turunan("Konfigurasi MCP"));
            }

            void HookRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Server"));
                int port = island.hub != null ? island.hub.Port : settings.GetInt("agent.port", 47821);
                add(Row(Lang.F("Port {0}", port), port == 47821 ? Lang.T("Port bawaan lama; port acak lebih sulit ditebak") : Lang.T("Hanya bisa dijangkau dari laptop ini"),
                    Button(Lang.T("Ganti port acak"), false, delegate { island.MoveToRandomPort(); Relayout(); })));
                add(Row(Lang.T("Menahan izin"), Lang.T("Lewat batas ini, izin dijawab di terminal"), Slider(30, 300, 10, settings.GetInt("agent.wait", 110), v => v + Lang.T(" dtk"), v => { settings.Set("agent.wait", v); settings.Save(); })));
            }

            void GeneralRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Bahasa dan jam"));
                LanguageRows(add);
                add(Row(Lang.T("Format jam"), null, Seg(new[] { "14.30", "2.30 pm" }, Fmt.H24 ? 0 : 1, i => island.SetClock24(i == 0))));
                cap(Lang.T("Tepi berjalan"));
                add(Row(Lang.T("Mulai bersama Windows"), null, StartupSwitch()));
                add(Row(Lang.T("Cek versi baru"), Lang.T("Sekali sehari ke GitHub; unduhan hanya saat diminta"), Switch("update.check", true, on => { settings.Set("update.check", on); settings.Save(); })));
                add(UpdateRow());
                cap(Lang.T("Baterai"));
                int[] unplugAt = { 0, 80, 85, 90 };
                add(Row(Lang.T("Ingatkan cabut charger"), Lang.T("Menjaga umur baterai"), Popup(new[] { Lang.T("Mati"), "80%", "85%", "90%" }, Math.Max(0, Array.IndexOf(unplugAt, settings.GetInt("battery.unplug", 0))), i => { settings.Set("battery.unplug", unplugAt[i]); settings.Save(); })));
                add(Row(Lang.T("Hemat saat pakai baterai"), Lang.T("Gerakan kecil dikurangi saat pakai baterai"), Switch("power.follow", true, on => island.SetFlag("power.follow", on))));
                cap(Lang.T("Data"));
                add(SubRow("general-data"));
                cap(Lang.T("Lanjutan"));
                add(Row(Lang.T("Mode efisiensi saat terkunci"), Lang.T("Memakai daya rendah saat layar terkunci"), Switch("power.eco", false, on => island.SetFlag("power.eco", on))));
            }

            void DataRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Data"));
                KitRow io = null;
                io = Row(Lang.T("Ekspor pengaturan"), Lang.T("Tanpa token, port, dan pasangan HP"), Button(Lang.T("Simpan…"), false, delegate
                {
                    using (var d = new SaveFileDialog { FileName = "tepi-pengaturan.ini", Filter = "INI|*.ini", RestoreDirectory = true })
                    {
                        if (FocusHome.Ask(d, this) != DialogResult.OK) return;
                        try { io.Detail = Lang.F("{0} pengaturan disimpan", island.ExportSettings(d.FileName)); }
                        catch (Exception ex) { io.Detail = Lang.T("Gagal menyimpan"); Log.Write("export: " + ex.Message); }
                        io.Invalidate();
                    }
                }));
                add(io);
                KitRow inRow = null;
                inRow = Row(Lang.T("Impor pengaturan"), Lang.T("Tepi dibuka ulang sesudahnya"), Button(Lang.T("Buka…"), false, delegate
                {
                    using (var d = new OpenFileDialog { Filter = "INI|*.ini|*.*|*.*", RestoreDirectory = true })
                    {
                        if (FocusHome.Ask(d, this) != DialogResult.OK) return;
                        int n = 0;
                        try { n = island.ImportSettings(d.FileName); }
                        catch (Exception ex) { Log.Write("import: " + ex.Message); }
                        if (n == 0) { inRow.Detail = Lang.T("Tidak ada pengaturan Tepi di berkas itu"); inRow.Invalidate(); return; }
                        island.RestartTepi();
                    }
                }));
                add(inRow);
                // Second click within 4 s confirms
                KitButton resetBtn = null;
                KitRow resetRow = null;
                string resetNote = Lang.T("Integrasi, agen, dan HP tetap tersambung");
                var armed = new System.Windows.Forms.Timer { Interval = 4000 };
                armed.Tick += delegate { armed.Stop(); resetBtn.Text = Lang.T("Setel ulang"); resetRow.Detail = resetNote; resetBtn.Invalidate(); resetRow.Invalidate(); };
                resetBtn = Button(Lang.T("Setel ulang"), false, delegate
                {
                    if (!armed.Enabled)
                    {
                        armed.Start();
                        resetBtn.Text = Lang.T("Klik lagi");
                        resetRow.Detail = Lang.T("Klik sekali lagi dalam 4 detik untuk menyetel ulang");
                        resetBtn.Invalidate();
                        resetRow.Invalidate();
                        return;
                    }
                    armed.Stop();
                    island.ResetSettings();
                    island.RestartTepi();
                });
                resetBtn.Disposed += delegate { armed.Dispose(); };
                resetRow = Row(Lang.T("Setel ulang pengaturan"), resetNote, resetBtn);
                resetRow.Glyph = '\uE7A7';
                add(resetRow);
                cap(Lang.T("Lanjutan"));
                LanguageFileRows(add);
                add(Row(Lang.T("Folder data"), Settings.Dir, Button(Lang.T("Buka"), false, delegate { try { Process.Start("explorer.exe", "\"" + Settings.Dir + "\""); } catch (Exception) { } })));
            }

            void KeyRowsPage(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Utama"));
                foreach (int hk in KeysMain) add(HotkeyRow(HotkeyById(hk)));
                cap(Lang.T("Teks"));
                foreach (int hk in KeysText) add(HotkeyRow(HotkeyById(hk)));
                cap(Lang.T("Lainnya"));
                foreach (var d in Hotkeys)
                    if (!d.Prompter && !IsWindowHotkey(d.Id) && Array.IndexOf(KeysMain, d.Id) < 0 && Array.IndexOf(KeysText, d.Id) < 0) add(HotkeyRow(d));
                add(BoundRow("keys-win", false));
                add(BoundRow("keys-prompter", true));
                cap(null);
                add(Row(Lang.T("Pintasan bawaan"), null, Button(Lang.T("Kembalikan"), false, delegate { island.ResetHotkeys(); Relayout(); })));
            }

            // Opener that counts set shortcuts
            KitRow BoundRow(string id, bool prompter)
            {
                var row = SubRow(id);
                row.Detail = BoundCount(prompter) + " · " + row.Detail;
                row.AccessibleDescription = row.Detail;
                return row;
            }

            void AccessRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Gerak"));
                string motion = settings.Get("motion.reduce", "auto");
                add(Row(Lang.T("Kurangi gerak"), Lang.T("Tanpa pantulan dan efek terbang"),
                    Seg(new[] { Lang.T("Otomatis"), Lang.T("Nyala"), Lang.T("Mati") }, motion == "1" ? 1 : motion == "0" ? 2 : 0, i => island.SetChoice("motion.reduce", i == 1 ? "1" : i == 2 ? "0" : "auto"))));
                string feel = settings.Get("motion.feel", "bawaan");
                add(Row(Lang.T("Gaya gerak"), Lang.T("Kecepatan dan pantulan island"),
                    Seg(new[] { Lang.T("Tenang"), Lang.T("Bawaan"), Lang.T("Lincah") }, feel == "tenang" ? 0 : feel == "lincah" ? 2 : 1, i => island.SetChoice("motion.feel", i == 0 ? "tenang" : i == 2 ? "lincah" : "bawaan"))));
                cap(Lang.T("Pembaca layar"));
                add(Row(Lang.T("Umumkan ke pembaca layar"), null, Switch("a11y.announce", true, null)));
            }

            void HelpRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Panduan dan tur"));
                add(SubRow("panduan"));
                add(SubRow("tur"));
                cap(Lang.T("Kalau ada masalah"));
                add(SubRow("beban"));
                add(SubRow("sehat"));
                // Hidden until the form is wired
                if (Feedback.Ready) add(Row(Lang.T("Kirim saran"), Lang.T("Ide fitur atau masalah, langsung ke pembuat Tepi"), Button(Lang.T("Tulis…"), false, delegate { using (var f = new FeedbackWindow()) f.ShowDialog(this); })));
                cap(null);
                add(SubRow("about"));
                cap(Lang.T("Lanjutan"));
                var diag = Row(Lang.T("Info diagnostik"), Lang.T("Dock dan tray, bahasa Inggris. Tanpa path atau nama"), Button(Lang.T("Salin info diagnostik"), false, delegate
                {
                    try { Clipboard.SetText(island.TrayDiagText()); }
                    catch (Exception ex) { Log.Write("salin diagnostik: " + ex.Message); }
                }));
                diag.Glyph = '\uE8C8';
                add(diag);
            }

            void AboutRows(Action<string> cap, Action<KitRow> add)
            {
                cap("Tepi");
                add(VersionRow(Button("GitHub", false, delegate { OpenUrl("https://github.com/odlaver/tepi"); })));
                var notes = WhatsNew.For(AppVersion);
                if (notes != null) add(Row(Lang.T("Apa yang baru"), Lang.F("Ringkasan Tepi {0}", AppVersion), Button(Lang.T("Lihat"), false, delegate { island.ShowWhatsNew(this, new List<WhatsNew.Note> { notes }); })));
                // Links as listed on the Tepi site
                cap(Lang.T("Pembuat"));
                add(Row(Lang.T("Layanan luar"), Lang.T("Lirik, cuaca, integrasi, dan AI; semua bisa dimatikan"), Button(Lang.T("Rincian"), false, delegate { BeginInvoke(new Action(delegate { ShowGuide("privasi-layanan"); })); })));
                add(Row(Lang.T("Traktir Tepi kopi"), Lang.T("QRIS, dari bank atau e-wallet mana pun"), Button(Lang.T("Traktir"), false, delegate { ShowSupport(true); })));
                var maker = Row("R. Revaldo Vabiansyah", Lang.T("Membuat dan merawat Tepi"), null);
                maker.Glyph = '\uE77B';
                add(maker);
                add(Row("GitHub", "@odlaver · " + Lang.T("kode Tepi dan proyek lainnya"), Button(Lang.T("Buka profil"), false, delegate { OpenUrl("https://github.com/odlaver"); })));
                add(Row("Instagram", "@odlavr", Button(Lang.T("Buka profil"), false, delegate { OpenUrl("https://www.instagram.com/odlavr"); })));
                add(Row("LinkedIn", "revalaja", Button(Lang.T("Buka profil"), false, delegate { OpenUrl("https://www.linkedin.com/in/revalaja"); })));
            }
        }
    }
}
