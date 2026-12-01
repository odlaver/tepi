# Pengaturan

[← Kembali ke README](../README.md)

Klik ikon gear di pojok kanan atas panel, atau klik kanan ikon Tepi lalu **Pengaturan**. Jendelanya punya kolom cari dan bagian di samping; setiap perubahan langsung berlaku tanpa perlu menyimpan.

Bagian di samping dikelompokkan: **Umum**, **Tampilan**, **Dynamic Island**, **Dock**, dan **Fitur**, lalu **Aksesibilitas**, **Pintasan**, dan **Tentang** di bawah label **Bantuan**. Klik satu kategori untuk melihat daftar halamannya beserta keterangan singkat, lalu klik halaman yang dicari. Judul halaman menunjukkan jalurnya, misalnya **Dynamic Island › Ringkasan**; klik nama kategori di judul itu atau tekan **Alt+←** untuk kembali ke daftar. Dock dan halaman di bawah Bantuan langsung terbuka tanpa daftar.

### Umum

- **Dasar**: bahasa, format jam (24 jam, atau 12 jam dengan am/pm; jam besar di island tanpa am/pm), mulai bersama Windows, cek versi baru, folder data, ekspor dan impor pengaturan (token agent, port, pasangan HP, dan sesi Kulia tidak pernah ikut; impor hanya menerima kunci yang dikenal Tepi; dikte, Dengarkan terus, dan lagu favorit ikut, hitungan kata tidak), serta setel ulang pengaturan dengan integrasi, agen, dan HP tetap tersambung.
- **Siapkan suara dan AI**: status mikrofon (dengan **Buka izin** kalau izin mikrofon Windows mati, atau **Nyalakan** kalau mikrofon dimatikan), mesin dikte (dengan **Unduh runtime** kalau mesin offline butuh Visual C++ runtime), layanan teks, dan pengenal ucapan Inggris untuk Dengarkan terus (**Pasang** atau **Pengaturan Windows**). Selama dikte atau layanan teks belum siap, **Pilih cara** memandu langkah demi langkah lewat Groq, Offline, Ollama, atau Lainnya (OpenAI, Claude, Gemini, OpenRouter, DeepSeek, Mistral); setelah key disimpan, hanya bagian yang belum jalan yang dipindah ke layanan itu. Halaman ini dicek ulang setiap jendela Pengaturan kembali aktif.
- **AI**: baris panduan ke Siapkan suara dan AI (**Belum siap** dan **Buka panduan** kalau ada yang kurang), layanan teks untuk ringkasan rapat, Suruh Tepi, dan perbaiki atau terjemahkan teks; key, tombol Tes, dan model tiap layanan; alamat server kustom; mesin suara (Groq, OpenAI, kustom, atau offline) beserta unduhan model offline.
- **HP**: hubungkan HP lewat kode pasangan, ganti HP, serta pilih apakah notifikasi pesan dan kode OTP dari HP ditampilkan.
- **Integrasi**: Kulia, Notion, Todoist, dan kalender iCal untuk tab Tugas dan Jadwal, dengan tautan **Buat token Notion** dan **Ambil token Todoist**; serta Spotify (Client ID dari **Dashboard Spotify**, butuh akun Premium) supaya lagu yang diminta lewat Suruh Tepi main di Spotify.

### Tampilan

- **Tema dan warna**: tema (gelap, terang, atau otomatis mengikuti mode aplikasi Windows), material (Liquid, Frost, Hitam), aksen (termasuk dari sampul album: warna paling mencolok di sampul lagu yang diputar, diterangkan atau digelapkan sampai terbaca di island), dan warna sendiri (pilih latar, teks, dan aksen dari preset, ambil dari layar, atau warna bebas; warna lain diturunkan dari ketiganya seperti di pembuat paket, kontras teks ditampilkan, dan hasilnya bisa disimpan jadi paket tema).
- **Paket tema**: paket, suara sapaan paket, folder paket, dan pembuat paket.

### Dynamic Island

- **Letak dan bentuk**: letak lewat sketsa layar (atas tengah, pojok kiri atas, pojok kanan atas, sisi kiri, sisi kanan; di sisi kiri dan kanan island berdiri tegak dan panelnya mekar ke samping), lalu geser, jarak dari pojok, atau tinggi sesuai letaknya; menempel di tepi layar, garis cahaya, lebar panel, layar, dan sisakan ruang di tepi atas. Panel terbuka sebentar selama diatur supaya hasilnya terlihat.
- **Perilaku**: mode (Normal, Mini, Otomatis), notifikasi saat Mini, buka panel dengan arahkan kursor atau klik beserta jedanya, dan aplikasi yang membuat island menyingkir atau menahan notifikasi saat jendelanya di depan.
- **Saat diam**: mata, mata mengikuti kursor, wajah saat diam (mata atau jam), serta isi kiri dan kanan (kosong, jam, tanggal, baterai, cuaca).
- **Ringkasan**: urutan kartu (Otomatis: yang sedang berjalan naik; atau Sesuai daftar) dan kartu yang tampil beserta urutannya: kuota AI, musik, agen, timer, kuliah, pesan, rak, cuaca, baterai, clipboard, dan sholat. Klik kanan kartu di Ringkasan untuk menyembunyikannya.
- **Tab panel**: gaya tab (otomatis, ikon, titik), pindah tab dengan klik atau cukup diarahkan kursor (gulir roda mouse selalu bisa), tab yang terbuka pertama, serta tab yang tampil beserta urutannya (seret pegangan di kiri ikon, atau fokuskan lalu tekan panah atas dan bawah).

### Dock

- **Dock**: tampilan desktop (Biasa atau Bar atas, dengan disk dan kecepatan internet di bar), lalu bar aplikasi dan widget di tepi bawah, mati sampai dinyalakan. Ganti taskbar Windows (Start, tray, Quick Settings, dan jam pindah ke dock; taskbar kembali saat dimatikan), bentuk (mengambang atau selebar layar), ukuran ikon, perbesar saat disorot, sembunyikan dock (selalu tampil, otomatis, atau saat tertutup jendela), tetap tampil di desktop kosong, tampil di rekaman layar, sisakan ruang, pratinjau jendela, angka notifikasi, tombol cari dan semua jendela, tombol Windows membuka Tepi Start, widget (jam, musik, kuota AI dan agen, timer, cuaca, baterai, CPU dan RAM), dan aplikasi tersemat.

### Fitur

- **Musik**: lirik di island, jendela lirik, lirik online, visualizer, dan lagu favorit (tautan YouTube yang diputar saat kamu bilang "putar lagu biasa").
- **Pesan**: notifikasi pesan dan isinya, aplikasi chat tambahan, pengirim prioritas (nama atau kata yang tetap muncul saat Senyap dan rapat). Banner pesan (Otomatis atau Tepi) dan mode berbagi layar (Otomatis, Nyala, Mati). **Tepi penerima utama** mematikan banner Windows untuk aplikasi chat, panggilan, dan Snipping Tool sekali klik (notifikasinya tetap di pusat notifikasi untuk dibaca Tepi), dan **Kembalikan banner Windows** membatalkannya.
- **Sistem**: HUD Caps Lock, Num Lock dan Scroll Lock, bahasa input; pengingat cabut charger di 80, 85, atau 90%, flashdisk; kelas yang berlangsung, progres unduhan, mode rapat.
- **Rak dan berkas**: rak berkas, simpan isi rak, kosongkan rak otomatis; ubah format, riwayat clipboard, preview screenshot.
- **Agen**: hubungkan atau lepas tiap agent, satu sakelar **Kuota agent** untuk kuota semua agent, suara saat agen minta izin atau selesai dan saat `--run` selesai (suara bawaan Windows, diam saat Senyap atau layar penuh), port server hook (termasuk **Ganti port acak**), dan berapa lama izin ditahan.
- **Dikte**: nyalakan dikte, tombol yang ditahan (Ctrl kanan atau Alt kanan), bahasa ucapan, mesin dikte (diatur di halaman AI; tombol **Siapkan** muncul kalau belum siap), perintah suara (**Dengarkan terus**, **Perintah bebas setelah Tepi**, **Wajib sebut Tepi**, **Peredam gema**; Dengarkan terus baru bisa dinyalakan kalau Windows punya pengenal ucapan Inggris, lewat baris **Pasang pengenal ucapan**), kamus dan snippet, buang kata pengisi, perintah baris baru, gaya per aplikasi, kecilkan musik, rekam rapat, ringkasan dan to-do, folder transkrip, serta hitungan kata.
- **Pengingat**: sholat (kota dan menit sebelum), cuaca dan hujan, minum (selang dan target), istirahat mata, peregangan, lama istirahat fokus, tahan notifikasi saat fokus.

### Bantuan

- **Aksesibilitas**: tampil di rekaman layar, umumkan ke pembaca layar, kurangi gerak, gerak (Tenang tanpa pantulan, Bawaan, atau Lincah), Senyap, dan Senyap ikut Jangan ganggu Windows.
- **Pintasan**: ganti atau kosongkan setiap pintasan, termasuk pintasan teleprompter. Klik pintasannya lalu tekan kombinasi baru (Backspace mengosongkan, Esc batal). Kombinasi yang sudah dipakai aplikasi lain ditolak saat itu juga, dan saat Tepi dibuka island memberi tahu kalau ada pintasan yang direbut aplikasi lain. **Kembalikan** memasang lagi semua pintasan bawaan. Di keyboard yang punya AltGr (misalnya Jerman atau Polandia), AltGr tetap mengetik karakternya walau kombinasinya sama dengan pintasan Ctrl+Alt Tepi.
- **Tentang**: versi, cek pembaruan, **Apa yang baru**, ulangi **Tur Tepi**, **Kirim saran** (ide fitur atau laporan masalah, langsung dari Tepi tanpa login), dan info pembuat.

Island yang ikut terekam tidak bisa memakai efek kaca, karena kaca membaca layar di belakangnya dan akan ikut membaca dirinya sendiri. Selama opsi itu menyala, latarnya polos.

## Pengaturan lanjutan

Semua kunci di `%APPDATA%\Tepi\settings.ini` (ubah saat Tepi tidak berjalan):

| Kunci | Bawaan | Fungsi |
|---|---|---|
| `material` | `liquid` | `liquid`, `frost`, atau `solid` (hitam pekat). Kunci lama `glass=0` dibaca sebagai `solid` |
| `theme` | `gelap` | `gelap`, `terang`, atau `otomatis` (mengikuti mode aplikasi Windows) |
| `lyrics` | `1` | Lirik tersinkron di island |
| `lyrics.online` | `1` | Cari lirik di LRCLIB dan NetEase |
| `lyrics.latin` | `0` | Bacaan latin untuk lirik Hangul dan kana: island memakai bacaan latin, jendela lirik menaruhnya di bawah baris asli; kanji tetap |
| `lyrics.win` | `0` | Jendela lirik terpisah; selama terbuka, island tidak menampilkan lirik |
| `lyrics.win.top` | `1` | Jendela lirik selalu di atas jendela lain |
| `lyrics.win.look` | `album` | Latar jendela lirik: `album`, `kaca` (wallpaper di belakangnya, blur tipis), atau `tembus` |
| `lyrics.win.text` | `100` | Ukuran huruf jendela lirik, persen (80–160) |
| `lyrics.win.at` | kosong | Posisi dan ukuran jendela lirik dalam piksel: `x,y,lebar,tinggi` |
| `visualizer` | `1` | Visualizer musik |
| `music.view` | `auto` | `auto`, `lyrics`, atau `album` |
| `notif` | `1` | Notifikasi pesan |
| `notif.content` | `1` | Tampilkan isi pesan |
| `notif.apps` | kosong | Aplikasi chat tambahan, dipisah koma, dicocokkan dengan nama aplikasi |
| `notif.vip` | kosong | Nama pengirim atau kata, dipisah koma; pesan yang memuatnya tetap muncul saat Senyap |
| `agent.port` | acak | Port server hook; instalasi lama memakai `47821` |
| `agent.wait` | `110` | Detik menahan permintaan izin |
| `sound.agent` | `0` | Suara saat agen minta izin atau selesai, dan saat `--run` selesai |
| `update.check` | `1` | Cek versi baru sekali sehari |
| `accent` | kosong | Warna aksen, misalnya `#4C8DFF`; kosong untuk monokrom; `album` mengambil warna dari sampul lagu yang diputar |
| `monitor` | kosong | Monitor tempat island tampil; kosong untuk monitor utama |
| `focus.break` | `5` | Menit istirahat setelah fokus |
| `dock` | `1` | Menempel di tepi layar; `0` untuk mengambang |
| `position` | `0` | Geser island, `-40` (kiri) sampai `40` (kanan), persen dari ruang kosong |
| `place` | `top` | Letak island: `top`, `top-left`, `top-right`, `left`, `right` |
| `place.inset` | `16` | Jarak dari pojok untuk `top-left` dan `top-right`, px |
| `place.y` | `22` | Tinggi island di sisi kiri atau kanan, persen dari atas layar |
| `home.cards` | `quota,media,agents,timer,class,messages,shelf` | Kartu Ringkasan dan urutannya; tambahan: `weather`, `battery`, `clips`, `pray` |
| `home.sort` | `auto` | `auto`: yang sedang berjalan naik; `list`: sesuai `home.cards` |
| `desk` | `biasa` | `biasa` atau `bar` (bar atas + Dock bersih); setelan Dock dan letak island sebelumnya disimpan di `desk.prev` dan dikembalikan saat kembali ke `biasa` |
| `bar.disk`, `bar.net` | `1`, `1` | Disk dan kecepatan internet di bar atas |
| `bar.hide` | `0` | Bar atas tersembunyi dan muncul dari tepi atas; tanpa memesan ruang layar |
| `dockbar.on` | `0` | Dock di tepi bawah |
| `dockbar.replace` | `0` | Dock menggantikan taskbar Windows; taskbar kembali saat dimatikan atau Tepi keluar |
| `dockbar.reserve` | `1` | Jendela yang dimaksimalkan berhenti di atas dock |
| `dockbar.magnify` | `1` | Ikon dock membesar saat disentuh kursor |
| `dockbar.mag` | `150` | Besar ikon saat disorot, persen; `100` sama dengan mati |
| `dockbar.style` | `float` | `float`: satu kapsul mengambang di tengah; `full`: satu bar selebar layar |
| `dockbar.keynav` | `1` | Win+T memilih aplikasi di Dock dengan keyboard; selama itu penanda tampil di atas Dock, dan ketikan huruf langsung kembali ke aplikasi |
| `prefs.tour` | `0` | `1` setelah tur Pengaturan selesai atau dilewati; tur bisa diulang dari Tentang |
| `dockbar.icon` | dari `dockbar.size` | Ukuran ikon dock dalam px, `28` sampai `64` |
| `dockbar.size` | `m` | Ukuran lama `s`, `m`, `l`; dipakai bila `dockbar.icon` kosong |
| `dockbar.hide` | `never` | `never`; `auto`: muncul saat kursor menyentuh tepi bawah; `smart`: menyingkir saat jendela menutupinya |
| `dockbar.previews` | `1` | Pratinjau jendela saat kursor di atas aplikasi yang terbuka |
| `dockbar.clickmin` | `1` | Klik ikon aplikasi yang sedang di depan untuk meminimalkan jendelanya; `0`: pindah ke jendela berikutnya |
| `dockbar.fly` | `1` | Jendela mengecil masuk ke ikonnya saat diminimalkan lewat Dock, dan tumbuh lagi saat dibuka |
| `dockbar.badges` | `1` | Angka notifikasi Windows di ikon aplikasi |
| `dockbar.shelf` | `1` | Tombol Rak di ujung deretan aplikasi: jatuhkan berkas untuk menyimpannya, klik untuk membuka tab Rak |
| `dockbar.downloads`, `dockbar.trash` | `1` di bar atas, `0` di Biasa | Tombol Unduhan dan Recycle Bin setelah Rak |
| `dockbar.search`, `dockbar.taskview` | `1`, `0` | Tombol cari dan semua jendela saat menggantikan taskbar |
| `dockbar.tray` | `1` | Ikon tray pindah ke dock saat menggantikan taskbar |
| `dockbar.capture` | `0` | Dock ikut screenshot dan screen share; kacanya diganti latar polos |
| `dockbar.w.clock`, `dockbar.w.media`, `dockbar.w.ai`, `dockbar.w.timer`, `dockbar.w.weather`, `dockbar.w.battery`, `dockbar.w.system`, `dockbar.w.disk`, `dockbar.w.net` | `1` (`system`, `disk`, `net`: `0`) | Widget dock; `disk` satu bar per drive tetap, paling banyak empat, ruang kosong saat disorot (dibaca tiap menit); `net` kecepatan unduh dan unggah dengan grafik semenit terakhir (tiap 2 detik) |
| `dockbar.pins` | dari taskbar | Aplikasi tersemat dipisah `\|`: shortcut, exe, atau `shell:AppsFolder\<id>`; diisi dari taskbar Windows saat dock pertama kali nyala |
| `notif.muted` | kosong | Aplikasi yang banner Windows-nya dimatikan oleh Tepi penerima utama |
| `panel.width` | `560` | Lebar panel, `440` sampai `640`; dari sekitar `570` Ringkasan memakai tiga kolom |
| `panel.tabs` | semua | Tab yang tampil dan urutannya: `home`, `music`, `agents`, `class`, `messages`, `shelf`, `control`, `remind`, `convert`, `phone`. Kunci lama `tabs` dipindahkan sekali |
| `panel.first` | kosong | Tab yang terbuka pertama, misalnya `music`; kosong untuk tab pertama di urutan |
| `panel.open`, `panel.delay` | `hover`, `330` | Panel terbuka saat kursor diam di island (`hover`) atau saat diklik (`click`); jeda hover dalam ms, `150` sampai `800` |
| `island.except` | kosong | Aturan per aplikasi, dipisah koma: `exe:hide:Nama` menyembunyikan island, `exe:quiet:Nama` menahan notifikasi biasa selama jendela aplikasi itu di depan |
| `tabs.style` | `auto` | `auto` (titik bila lebih dari tujuh tab), `icons`, atau `dots` |
| `tabs.trigger` | `click` | `hover`: tab terbuka saat kursor diam sebentar di atasnya |
| `mini` | `auto` | `normal`, `mini`, atau `auto` (Mini saat tepi atas tertutup atau setelah diam semenit) |
| `mini.notif` | `1` | Notifikasi pesan tetap muncul saat Mini |
| `island.eyes`, `island.follow` | `1`, `1` | Mata di sliver Mini, dan mata mengikuti kursor |
| `agent.quota` | `1` | Pasang status line Tepi untuk kuota Claude saat Claude Code dihubungkan; diatur bersama `agent.quota.agents` oleh sakelar **Kuota agent** |
| `agent.quota.agents` | `1` | Kuota Codex, Antigravity, dan Copilot di tab Agen, termasuk status line Tepi di Antigravity CLI; diatur bersama `agent.quota` |
| `prompter.wpm` | `140` | Kecepatan teleprompter, kata per menit |
| `prompter.size` | `19` | Ukuran huruf teleprompter, px |
| `prompter.mirror` | `0` | Teleprompter dicerminkan |
| `prompter.width`, `prompter.height`, `prompter.bg` | `560`, `150`, `55` | Ukuran teleprompter dalam px (diubah dengan menyeret tepinya) dan kepekatan latar dalam persen |
| `lang` | `id` | `id` atau `en` |
| `clock.24` | `1` | `1` jam 24 (14.30), `0` jam 12 (2.30 pm) |
| `capture.show` | `0` | Island ikut terekam saat screenshot dan rekam layar (tanpa efek kaca) |
| `a11y.announce` | `1` | Bacakan toast ke pembaca layar yang sedang aktif |
| `notif.banner` | `auto` | `auto`: Tepi muncul hanya untuk aplikasi yang banner Windows-nya mati; `tepi`: selalu |
| `share.mode` | `auto` | Mode berbagi layar: `auto`, `on`, atau `off` |
| `idle.left`, `idle.right` | kosong | Isi samping island diam: `clock`, `date`, `battery`, `weather`, `countdown` (ujian terdekat dalam 60 hari, misalnya `UTS · 5 hari`) |
| `tidy` | `0` | Rapikan Downloads |
| `tidy.layout` | `type` | `type` (per jenis) atau `year` (tahun, lalu jenis) |
| `tidy.nudge` | `15` | Jumlah berkas lepas sebelum Tepi bertanya; `0` tidak pernah |
| `clipboard` | `0` | Riwayat clipboard |
| `downloads` | `1` | Progres unduhan |
| `class.island` | `1` | Kelas yang sedang berjalan tampil di island |
| `shelf` | `1` | Rak berkas |
| `shelf.keep`, `shelf.expire` | `0`, `0` | Simpan jalur rak di `shelf.txt`; kosongkan otomatis setelah `24` atau `72` jam |
| `convert` | `1` | Kotak **Ubah format** saat berkas diseret ke island |
| `shots` | `1` | Preview screenshot |
| `drives` | `1` | Flashdisk dicolok dan dikeluarkan |
| `meeting` | `1` | Mode rapat |
| `keys.caps`, `keys.num`, `keys.lang` | `1`, `0`, `1` | HUD Caps Lock, HUD Num Lock dan Scroll Lock, HUD bahasa input |
| `battery.unplug` | `0` | Ingatkan cabut charger di `80`, `85`, atau `90` persen; `0` mati |
| `note.to` | `rak` | Tujuan catatan kilat: `rak`, `todoist`, atau `notion` |
| `dnd` | `0` | Senyap: hanya izin, tenggat, sholat, dan timer yang muncul |
| `dnd.follow` | `0` | Senyap ikut menyala selama Jangan ganggu Windows aktif |
| `motion.reduce` | `auto` | `auto` mengikuti efek animasi Windows, `1` selalu tenang, `0` selalu penuh |
| `motion.feel` | `bawaan` | `tenang` (lebih lambat, tanpa pantulan), `bawaan`, atau `lincah` (lebih cepat, pantulan lebih besar). `motion.reduce` tetap menang |
| `pray`, `pray.city`, `pray.before` | `0`, kosong, `10` | Pengingat sholat, kota, menit sebelum |
| `drink`, `drink.every`, `drink.goal` | `0`, `60`, `8` | Pengingat minum, selang menit, target gelas |
| `eyes` | `0` | Istirahat mata 20-20-20 |
| `stretch`, `stretch.every` | `0`, `60` | Peregangan dan selangnya |
| `theme.pack` | kosong | Nama folder paket tema di `%APPDATA%\Tepi\themes` |
| `theme.voice` | `1` | Suara sapaan paket tema |
| `look.custom`, `look.bg`, `look.text`, `look.accent` | `0`, kosong | Warna sendiri dalam `#RRGGBB`, ditimpakan di atas paket tema |
| `weather` | `0` | Cuaca dan peringatan hujan, memakai kota `pray.city` |
| `phone`, `phone.notifs`, `phone.otp` | `0`, `1`, `1` | Sambungan HP, notifikasi pesan dari HP, kode OTP dari HP |
| `phone.port` | acak | Port sambungan HP, dipilih saat pertama dinyalakan |
| `key.hide`, `key.nav`, `key.mini`, `key.mic`, `key.note`, `key.mirror`, `key.picker` | `Ctrl+Alt+H`, `I`, `K`, `M`, `N`, `C`, kosong | Pintasan global, misalnya `Ctrl+Shift+F10` atau `Win+Alt+H`; `none` mematikannya |
| `key.prompter.pause`, `.restart`, `.back`, `.ahead`, `.faster`, `.slower`, `.setup`, `.stop` | `Ctrl+Alt+Space`, `R`, `Left`, `Right`, `=`, `-`, `P`, `X` | Pintasan teleprompter, hanya terpakai selama naskah berjalan |
| `kulia.url`, `kulia.key` | server kulia.live | Arahkan ke instance Kulia lain |
| `dictate` | `0` | Dikte. Hook keyboard hanya terpasang selama ini menyala |
| `dictate.key` | `rctrl` | Tombol yang ditahan: `rctrl` (Ctrl kanan) atau `ralt` (Alt kanan) |
| `dictate.engine` | `groq` | Dibaca hanya kalau `ai.stt` belum ada; `lokal` berarti whisper.cpp |
| `ai.stt` | `groq` | Mesin suara: `groq`, `openai`, `custom`, atau `lokal` |
| `ai.text` | `groq` | Layanan teks: `groq`, `openai`, `anthropic`, `gemini`, `openrouter`, `deepseek`, `mistral`, `ollama`, `lmstudio`, atau `custom` |
| `ai.<layanan>.model` | kosong | Model layanan teks; kosong berarti model pertama yang tersedia dari daftar Tepi |
| `ai.custom.url` | kosong | Alamat server kustom, `https://` atau `http://localhost` |
| `ai.custom.stt` | `whisper-1` | Model suara server kustom |
| `dictate.lang` | `id` | `id`, `en`, atau `auto`. Bawaan mengikuti bahasa Tepi |
| `dictate.model` | `seimbang` | Model offline: `cepat` (base), `seimbang` (small), `akurat` (large-v3-turbo) |
| `dictate.fillers`, `dictate.commands`, `dictate.style`, `dictate.duck` | `1` | Buang kata pengisi, perintah baris baru, gaya per aplikasi, kecilkan musik |
| `rapat.summary` | `1` | Ringkasan dan to-do di transkrip rapat, lewat layanan teks |
| `listen` | `0` | Dengarkan terus, dengan pengenal ucapan Inggris dari Windows |
| `listen.free` | `0` | Perintah bebas setelah Tepi; potongan suaranya ditranskrip mesin suara |
| `listen.wake` | `1` | Wajib sebut Tepi untuk musik dan volume; perintah lain selalu butuh kata Tepi |
| `listen.aec` | `1` | Peredam gema, supaya musik dari speaker tidak menutupi suaramu |
| `listen.debug` | `0` | Catat lebih rinci apa yang didengar Dengarkan terus ke `tepi.log`, termasuk teks transkrip perintah bebas |
| `fav.music` | kosong | Tautan YouTube untuk "putar lagu biasa" |
| `edge.light` | `1` | Garis cahaya progres dan kilau pesan di tepi island |
| `reserve.top` | `0` | Sisakan ruang di tepi atas; jendela yang dimaksimalkan mulai di bawah island |
| `focus.hold` | `1` | Tahan notifikasi biasa selama sesi fokus, lalu rangkum |
| `key.suruh` | kosong | Pintasan untuk membuka jendela obrolan Suruh Tepi |
| `key.ask` | kosong | Tunjuk lalu tanya: kotaki area layar. QR berisi tautan langsung terbuka; teks dan isi QR lain masuk ke Suruh Tepi, langsung dijelaskan AI, dan tetap jadi bahan pertanyaan selama 15 menit. Ada juga di menu tray |
| `key.search` | `Win+Alt+Space` | Kapsul cari di sepertiga atas layar, memakai pencarian Tepi Start; butuh Dock |
| `whatsnew.seen` | versi terpasang | Versi terakhir yang ringkasannya sudah tampil; kosongkan untuk melihatnya lagi saat Pengaturan dibuka |
| `tour.done` | `0` | Tur pengguna baru sudah selesai atau ditutup |
| `key.rapat`, `key.dictate.paste` | `Ctrl+Alt+T`, kosong | Mulai atau hentikan rekaman rapat; tempel dikte terakhir |

Variabel lingkungan untuk pengembangan:

- `TEPI_FPS=1` mencatat fps, biaya tiap bagian frame, dan frame yang lambat ke `tepi.log`.
- `TEPI_DUMP=<folder>` menyimpan frame yang dirender, karena efek kaca tidak terlihat di screenshot.
- `TEPI_SCALE=<angka>` memaksa skala tampilan.
- `TEPI_HOME=<folder>` memasang dan melepas hook di folder home lain, untuk menguji tanpa menyentuh konfigurasi agent yang asli.
- `TEPI_DIR=<folder>` menjalankan salinan uji dengan data sendiri, berdampingan dengan Tepi yang sedang dipakai. Salinan uji tidak menulis registry autostart, tidak mengecek pembaruan, dan memasang hook di `<folder>\home`.
- `TEPI_SIM=noeng,micdeny,novc,wblock` membuat Tepi bersikap seolah pengenal ucapan Inggris belum ada, izin mikrofon ditolak, Visual C++ runtime belum terpasang, atau whisper.cpp diblokir, untuk menguji pesan dan halaman Siapkan suara dan AI. Boleh dipakai sebagian, misalnya `TEPI_SIM=novc`.
- `TEPI_OPEN=<id>` membuka halaman Pengaturan itu saat Tepi mulai, misalnya `TEPI_OPEN=siap`. Hanya berlaku di salinan uji `TEPI_DIR`.
- `build.cmd <keluaran.exe>` membangun ke lokasi lain, supaya exe yang sedang berjalan tidak tersentuh.
