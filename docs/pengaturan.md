# Pengaturan

[← Kembali ke README](../README.md)

Klik ikon gear di pojok kanan atas panel, atau klik kanan ikon Tepi lalu **Pengaturan**. Jendelanya punya kolom cari dan bagian di samping; setiap perubahan langsung berlaku tanpa perlu menyimpan.

Bagian di samping dikelompokkan: **Umum**, **Tampilan**, **Dynamic Island**, **Dock**, dan **Fitur**, lalu **Aksesibilitas**, **Pintasan**, dan **Tentang** di bawah label **Bantuan**. Klik satu kategori untuk melihat daftar halamannya beserta keterangan singkat, lalu klik halaman yang dicari. Judul halaman menunjukkan jalurnya, misalnya **Dynamic Island › Ringkasan**; klik nama kategori di judul itu atau tekan **Alt+←** untuk kembali ke daftar. Dock dan halaman di bawah Bantuan langsung terbuka tanpa daftar. Halaman besar punya halaman di dalamnya, misalnya **Dock › Perilaku**: barisnya bertanda panah di kanan, dan Alt+← kembali ke halaman induknya. Pilihan yang bergantung pada satu sakelar baru tampil setelah sakelar itu dinyalakan; kolom cari tetap menemukan semuanya beserta letaknya.

Saat Pengaturan pertama kali dibuka, tur 12 langkah membuka tiap kategori dan halaman penting, menandai grup yang dibahas, dan menunjukkan pintasan yang terpasang di laptop ini beserta yang belum. **Lewati** atau Esc menutupnya, dan tur bisa diulang dari **Tentang › Tur Pengaturan**.

### Umum

- **Dasar**: bahasa (Indonesia, English, dan setiap berkas terjemahan di folder `lang`, dengan tombol **Buat berkas terjemahan** di baris **Bahasa lain**; lihat [Terjemahan](terjemahan.md)), format jam (24 jam, atau 12 jam dengan am/pm; jam besar di island tanpa am/pm), mulai bersama Windows, cek versi baru, halaman **Profil** (Minimal, Kuliah, Coding, Lengkap; **Urungkan profil** mengembalikan pengaturan sebelum profil terakhir, dan setelah Lengkap ada **Pakai bar atas** sebagai pilihan terpisah), folder data, ekspor dan impor pengaturan (token agent, port, pasangan HP, dan sesi Kulia tidak pernah ikut; impor hanya menerima kunci yang dikenal Tepi; dikte, Dengarkan terus, dan lagu favorit ikut, hitungan kata tidak), serta setel ulang pengaturan dengan integrasi, agen, dan HP tetap tersambung.
- **Siapkan suara dan AI**: status mikrofon (dengan **Buka izin** kalau izin mikrofon Windows mati, atau **Nyalakan** kalau mikrofon dimatikan), mesin dikte (dengan **Unduh runtime** kalau mesin offline butuh Visual C++ runtime), layanan teks, dan pengenal ucapan Inggris untuk Dengarkan terus (**Pasang** atau **Pengaturan Windows**). Selama dikte atau layanan teks belum siap, **Pilih cara** memandu langkah demi langkah lewat Groq, Offline, Ollama, atau Lainnya (OpenAI, Claude, Gemini, OpenRouter, DeepSeek, Mistral); setelah key disimpan, hanya bagian yang belum jalan yang dipindah ke layanan itu. Halaman ini dicek ulang setiap jendela Pengaturan kembali aktif.
- **AI**: baris panduan ke Siapkan suara dan AI (**Belum siap** dan **Buka panduan** kalau ada yang kurang), layanan teks untuk ringkasan rapat, Suruh Tepi, dan perbaiki atau terjemahkan teks; key, tombol Tes, dan model tiap layanan; alamat server kustom; mesin suara (Groq, OpenAI, kustom, atau offline) beserta unduhan model offline.
- **HP**: hubungkan HP lewat kode pasangan, ganti HP, serta pilih apakah notifikasi pesan dan kode OTP dari HP ditampilkan.
- **Integrasi**: Kulia, Notion, Todoist, dan kalender iCal untuk tab Tugas dan Jadwal, dengan tautan **Buat token Notion** dan **Ambil token Todoist**; serta Spotify (Client ID dari **Dashboard Spotify**, butuh akun Premium) supaya lagu yang diminta lewat Suruh Tepi main di Spotify.

### Tampilan

- **Tema dan warna**: tema (gelap, terang, atau otomatis mengikuti mode aplikasi Windows), material (Liquid, Frost, Hitam), tingkat bening (Bening, Seimbang, Pekat) dan kilau ikut kursor untuk Liquid, bentuk cair, ikuti Windows (Hitam saat efek transparansi mati atau kontras tinggi; kaca diperbarui lebih jarang saat Penghemat baterai), mode gelap Windows otomatis (Mati, Jadwal, atau Matahari), aksen (termasuk dari sampul album: warna paling mencolok di sampul lagu yang diputar, diterangkan atau digelapkan sampai terbaca di island), dan warna sendiri (pilih latar, teks, dan aksen dari preset, ambil dari layar, atau warna bebas; warna lain diturunkan dari ketiganya seperti di pembuat paket, kontras teks ditampilkan, dan hasilnya bisa disimpan jadi paket tema).
- **Paket tema**: paket, suara sapaan paket, folder paket, dan pembuat paket.

### Dynamic Island

- **Letak dan bentuk**: sakelar **Island** (mati: hanya Dock; notifikasi dan pengingat tampil sebagai kartu di atas Dock, dan Dock ikut menyala), letak lewat sketsa layar (atas tengah, pojok kiri atas, pojok kanan atas, sisi kiri, sisi kanan; di sisi kiri dan kanan island berdiri tegak dan panelnya mekar ke samping), lalu geser, jarak dari pojok, atau tinggi sesuai letaknya; menempel di tepi layar, garis cahaya, lebar panel, layar, dan sisakan ruang di tepi atas. Panel terbuka sebentar selama diatur supaya hasilnya terlihat.
- **Perilaku**: mode (Normal, Mini, Otomatis), notifikasi saat Mini, buka panel dengan arahkan kursor atau klik beserta jedanya, dan aplikasi yang membuat island menyingkir atau menahan notifikasi saat jendelanya di depan.
- **Saat diam**: mata, mata mengikuti kursor, ikut irama (mata di Mini melompat mengikuti ketukan lagu), wajah saat diam (mata atau jam), bobot jam (Normal atau Tebal, saat jam dipilih), layar santai (jam besar, tanggal, dan lagu setelah laptop lama tidak disentuh), serta isi kiri dan kanan (kosong, jam, tanggal, baterai, cuaca, hitung mundur ujian, kecepatan internet).
- **Ringkasan**: urutan kartu (Otomatis: yang sedang berjalan naik; atau Sesuai daftar) dan kartu yang tampil beserta urutannya: kuota AI, musik, agen, timer, kuliah, pesan, rak, cuaca, baterai, clipboard, dan sholat. Klik kanan kartu di Ringkasan untuk menyembunyikannya.
- **Tab panel**: gaya tab (otomatis, ikon, titik), pindah tab dengan klik atau cukup diarahkan kursor (gulir roda mouse selalu bisa), tab yang terbuka pertama, serta tab yang tampil beserta urutannya (seret pegangan di kiri ikon, atau fokuskan lalu tekan panah atas dan bawah).

### Dock

- **Dock**: tampilan desktop (Biasa atau Bar atas), Dock (bar aplikasi dan widget di tepi bawah, mati sampai dinyalakan), dan Ganti taskbar Windows (Start, tray, Quick Settings, dan jam pindah ke dock; taskbar kembali saat dimatikan). Halaman di dalamnya:
  - **Tampilan**: bentuk (mengambang atau selebar layar), posisi (bawah, kiri, atau kanan), ukuran ikon, perbesar saat disorot, lebar Dock saat ikon membesar (tetap atau bergeser), penanda aplikasi (jelas atau klasik), ikon Start.
  - **Perilaku**: sembunyikan dock (selalu tampil, otomatis, atau saat tertutup jendela), tetap tampil di desktop kosong, sisakan ruang, pratinjau jendela, jendela dari semua desktop, klik lagi untuk meminimalkan, animasi minimize, angka notifikasi, hasil tambahan di kapsul cari.
  - **Aplikasi dan folder**: aplikasi tersemat, ambil dari taskbar Windows, folder di Dock, Rak, Unduhan, dan Recycle Bin di Dock.
  - **Widget**: jam, musik, kuota AI dan agen, timer, cuaca, baterai, CPU dan RAM, disk, kecepatan internet, kalender (tanggal hari ini dan acara berikutnya dari jadwal; klik membuka kalender; mati sampai dinyalakan).
  - **Pengganti taskbar** (selama Dock menggantikan taskbar): tombol cari dan semua jendela, tombol Windows membuka Tepi Start, Win+T, urutan ikon tray.
  - **Bar atas** (selama tampilan bar atas dipakai): sembunyi otomatis, menu asli aplikasi, disk, kecepatan internet, lirik, dan desktop virtual di bar.
  - **Sudut layar**: sudut layar membulat, sudut aktif (aksi tiap pojok layar dan jeda diamnya).

### Fitur

- **Musik**: lirik di island, jendela lirik, latar jendela lirik (Sampul album, Kaca, Liquid glass, Liquid hidup, atau Tembus), terjemahan lirik, lirik online, visualizer, dan lagu favorit (tautan YouTube yang diputar saat kamu bilang "putar lagu biasa").
- **Pesan**: notifikasi pesan dan isinya, aplikasi chat tambahan, pengirim prioritas (nama atau kata yang tetap muncul saat Senyap dan rapat). Banner pesan (Otomatis atau Tepi) dan mode berbagi layar (Otomatis, Nyala, Mati). **Tepi penerima utama** mematikan banner Windows untuk aplikasi chat, panggilan, dan Snipping Tool sekali klik (notifikasinya tetap di pusat notifikasi untuk dibaca Tepi), dan **Kembalikan banner Windows** membatalkannya.
- **Sistem**: HUD Caps Lock, Num Lock dan Scroll Lock, bahasa input; pengingat cabut charger di 80, 85, atau 90%, flashdisk; kelas yang berlangsung, progres unduhan, mode rapat.
- **Rak dan berkas**: rak berkas, simpan isi rak, kosongkan rak otomatis, ubah format; riwayat clipboard, simpan riwayat; preview screenshot, screenshot tertunda, sematkan screenshot. Halaman di dalamnya: **Rekam layar** (format, frame per detik, kursor), **Terima berkas lewat QR** (tampilkan QR, folder tujuan, batas per berkas, tetap buka), dan **Rapikan Downloads** (tawarkan saat, susunan folder, rapikan sekarang, urungkan).
- **Agen**: hubungkan atau lepas tiap agent, satu sakelar **Kuota agent** untuk kuota semua agent, suara saat agen minta izin atau selesai dan saat `--run` selesai (suara bawaan Windows, diam saat Senyap atau layar penuh), dan **Riwayat agent** 7 hari. Halaman di dalamnya: **Skrip dan MCP** (**Aktivitas dari skrip**, **Butir dari skrip**, dan **Server MCP** beserta **Salin konfigurasi**; lihat [Protokol](protokol.md)), **Server hook** (port, termasuk **Ganti port acak**, dan berapa lama izin ditahan), serta **WSL dan SSH** (hook di distro WSL dan skrip relay untuk agent lewat SSH).
- **Dikte**: nyalakan dikte, tombol yang ditahan (Ctrl kanan atau Alt kanan), bahasa ucapan, mesin dikte (diatur di halaman AI; tombol **Siapkan** muncul kalau belum siap), perintah suara (**Dengarkan terus**, **Perintah bebas setelah Tepi**, **Wajib sebut Tepi**, **Peredam gema**; Dengarkan terus baru bisa dinyalakan kalau Windows punya pengenal ucapan Inggris, lewat baris **Pasang pengenal ucapan**), halaman **Hasil dikte** (kamus dan snippet, buang kata pengisi, perintah baris baru, gaya per aplikasi, kecilkan musik), rekam rapat, ringkasan dan to-do, folder transkrip, serta hitungan kata.
- **Pengingat**: sholat (kota dan menit sebelum), cuaca dan hujan, minum (selang dan target), istirahat mata, peregangan, lama istirahat fokus, tahan notifikasi saat fokus.

### Bantuan

- **Aksesibilitas**: tampil di rekaman layar (island, Dock, dan bar atas sekaligus), umumkan ke pembaca layar, kurangi gerak, gerak (Tenang tanpa pantulan, Bawaan, atau Lincah), Senyap, Senyap ikut Jangan ganggu Windows, dan **Daya** (hemat saat pakai baterai, mode efisiensi saat terkunci).
- **Pintasan**: ganti atau kosongkan setiap pintasan, termasuk pintasan teleprompter. Klik pintasannya lalu tekan kombinasi baru (Backspace mengosongkan, Esc batal). Pintasan dibagi jadi **Pintasan utama** (kapsul cari, navigasi keyboard, Suruh Tepi, catatan kilat, mikrofon, sembunyikan island), **Teks**, dan **Lainnya**; pintasan tata jendela dan jendela berikutnya ada di halaman **Tata jendela**, pintasan teleprompter di halaman **Teleprompter**. Rekam layar dan Tempel teks polos kosong sampai dipasang. Kombinasi yang sudah dipakai aplikasi lain ditolak saat itu juga, dan saat Tepi dibuka island memberi tahu kalau ada pintasan yang direbut aplikasi lain. **Kembalikan** memasang lagi semua pintasan bawaan. Di keyboard yang punya AltGr (misalnya Jerman atau Polandia), AltGr tetap mengetik karakternya walau kombinasinya sama dengan pintasan Ctrl+Alt Tepi.
- **Tentang**: versi, cek pembaruan, **Apa yang baru**, ulangi **Tur Tepi**, **Kirim saran** (ide fitur atau laporan masalah, langsung dari Tepi tanpa login), info pembuat, serta dua halaman di bawahnya: **Beban** (CPU, memori, thread, pembagian per bagian Tepi, diukur hanya selama halaman terbuka, dan **PC menyala**: waktu sejak restart terakhir, yang tidak diatur ulang saat mematikan PC bila Mulai Cepat Windows nyala) dan **Cek kesehatan** (status hook, bar atas, taskbar, penjaga Start, server agent, mikrofon, HP, pembaruan, dan crash terakhir, dengan **Salin laporan**), lalu **Info diagnostik › Salin info diagnostik**: teks berbahasa Inggris untuk issue GitHub berisi versi, Windows, status Dock, ikon tray yang diterima, yang tampil, dan yang tidak tampil beserta alasannya. Tanpa path, nama pengguna, atau tooltip.

Island yang ikut terekam tidak bisa memakai efek kaca, karena kaca membaca layar di belakangnya dan akan ikut membaca dirinya sendiri. Selama opsi itu menyala, latarnya polos.

## Pengaturan lanjutan

Semua kunci di `%APPDATA%\Tepi\settings.ini` (ubah saat Tepi tidak berjalan):

| Kunci | Bawaan | Fungsi |
|---|---|---|
| `material` | `liquid` | `liquid`, `frost`, atau `solid` (hitam pekat). Kunci lama `glass=0` dibaca sebagai `solid` |
| `glass.clarity` | `seimbang` | Liquid: `pekat` (tampil seperti Frost, buram dan berwarna), `seimbang` (badan bening dengan blur ringan), atau `bening` (paling jernih). Peredup hanya dipasang tepat di bawah teks, sesedikit mungkin agar teks tetap terbaca |
| `glass.cursor` | `0` | Tepi kaca Liquid menyala di dekat kursor; tiap gerak kursor di atas kaca menggambar ulang island |
| `glass.followwin` | `0` | Material jadi Hitam saat efek transparansi Windows mati atau kontras tinggi menyala; saat Penghemat baterai, kaca membaca layar lebih jarang |
| `glass.morph` | `0` | Bentuk cair: gelembung samping menyatu dan lepas dari island seperti tetesan, kartu tumbuh dari tombol yang membukanya. Hanya bergerak saat transisi; mati saat Kurangi gerak aktif |
| `theme` | `gelap` | `gelap`, `terang`, atau `otomatis` (mengikuti mode aplikasi Windows) |
| `theme.auto`, `theme.auto.dark`, `theme.auto.light` | `off`, `18:00`, `06:00` | Mode gelap Windows otomatis: `off`, `jam`, atau `matahari`; jam mulai gelap dan terang untuk `jam` |
| `lyrics` | `1` | Lirik tersinkron di island |
| `lyrics.online` | `1` | Cari lirik di LRCLIB dan NetEase |
| `lyrics.latin` | `0` | Bacaan latin untuk lirik Hangul dan kana: island memakai bacaan latin, jendela lirik menaruhnya di bawah baris asli; kanji tetap |
| `lyrics.translate` | `0` | Terjemahan di bawah tiap baris jendela lirik, lewat layanan teks AI; sekali per lagu, disimpan di `lyrics\terjemahan` |
| `lyrics.win` | `0` | Jendela lirik terpisah; selama terbuka, island tidak menampilkan lirik |
| `lyrics.win.top` | `1` | Jendela lirik selalu di atas jendela lain |
| `lyrics.win.look` | `album` | Latar jendela lirik: `album`, `kaca` (wallpaper di belakangnya, blur tipis), `liquid` (tangkapan kecil yang diburamkan Tepi), `live` (diburamkan Windows tiap frame, tanpa tangkapan), atau `tembus`. Pengaturan › Musik › **Latar jendela lirik** memuat kelimanya |
| `lyrics.win.text` | `100` | Ukuran huruf jendela lirik, persen, `80` sampai `160` |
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
| `activity.on` | `0` | `Tepi.exe --activity` dan `POST /activity`: aktivitas dari skrip di island, paling banyak 5 |
| `items.on` | `0` | `Tepi.exe --item` dan `POST /item`: teks dan ikon dari skrip di bar atas atau Dock, paling banyak 3 |
| `mcp.on` | `0` | `Tepi.exe --mcp`: toast, progres, pertanyaan bertombol, timer, dan pengingat untuk agent yang mendukung MCP |
| `agent.history` | `0` | Riwayat agent 7 hari di Pengaturan › Agen, dibaca dari log sesi saat halaman dibuka |
| `agent.wsl` | kosong | Distro WSL yang hook-nya dipasang Tepi, dipisah `\|` |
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
| `bar.lyric` | `0` | Baris lirik yang sedang dinyanyikan di kanan island; selama itu island tanpa lirik, disk dan kecepatan internet bar disembunyikan. Tidak berlaku bila `bar.hide` nyala |
| `bar.appmenu` | `1` | Aplikasi bermenu klasik menampilkan menunya sendiri di bar |
| `bar.desktops` | `0` | Penanda desktop virtual di bar atas: satu titik per desktop, yang aktif terisi, atau angka seperti `2/9` kalau desktopnya lebih dari enam; klik membuka Task View. Perubahan desktop diikuti dari registry, tanpa polling |
| `screen.corners`, `screen.corners.r` | `0`, `12` | Sudut layar membulat, jari-jari dalam px (`4` sampai `32`); tidak ikut screenshot |
| `corners.on`, `corners.tl`, `corners.tr`, `corners.bl`, `corners.br`, `corners.delay` | `0`, kosong, kosong, kosong, kosong, `300` | Sudut aktif; aksi tiap pojok (`start`, `spot`, `desktop`, `mini`, atau kosong); jeda diam dalam ms (`100` sampai `1000`) |
| `dockbar.on` | `0` | Dock di tepi bawah |
| `dockbar.replace` | `0` | Dock menggantikan taskbar Windows; taskbar kembali saat dimatikan atau Tepi keluar |
| `dockbar.reserve` | `1` | Jendela yang dimaksimalkan berhenti di atas dock |
| `dockbar.magnify` | `1` | Ikon dock membesar saat disentuh kursor |
| `dockbar.mag` | `150` | Besar ikon saat disorot, persen; `100` sama dengan mati |
| `dockbar.magmode` | `tetap` | Saat ikon membesar: `tetap` (lebar Dock dan ikon lain diam) atau `geser` (ikon lain menyingkir dan Dock melebar). Ditulis sekali saat pertama jalan; pengguna yang sudah menyetel `dockbar.mag` di atas `100` mendapat `geser` |
| `dockbar.mark` | `jelas` | Penanda aplikasi di Dock: `jelas` (titik tegas, ikon yang belum dibuka redup, pemisah, label keadaan) atau `klasik` (titik kecil lama) |
| `dockbar.style` | `float` | `float`: satu kapsul mengambang di tengah; `full`: satu bar selebar layar |
| `dockbar.pos` | `bottom` | `bottom`, `left`, atau `right`. Di samping Dock hanya berisi aplikasi, tanpa widget dan pratinjau jendela; samping hanya berlaku bila Dock tidak menggantikan taskbar atau `desk=bar` |
| `dockbar.groups` | kosong | Grup ikon: `nama>jalur;jalur` dipisah garis tegak. Ikon pilihan sendiri disimpan sebagai PNG di `icons\` |
| `dockbar.keynav` | `1` | Win+T memilih aplikasi di Dock dengan keyboard; selama itu penanda tampil di atas Dock, dan ketikan huruf langsung kembali ke aplikasi |
| `prefs.tour` | `0` | `1` setelah tur Pengaturan selesai atau dilewati; tur bisa diulang dari Tentang |
| `dockbar.icon` | dari `dockbar.size` | Ukuran ikon dock dalam px, `28` sampai `64` |
| `dockbar.size` | `m` | Ukuran lama `s`, `m`, `l`; dipakai bila `dockbar.icon` kosong |
| `dockbar.hide` | `never` | `never`; `auto`: muncul saat kursor menyentuh tepi bawah; `smart`: menyingkir saat jendela menutupinya |
| `dockbar.previews` | `1` | Pratinjau jendela saat kursor di atas aplikasi yang terbuka |
| `dockbar.alldesktops` | `0` | Dock juga menampilkan aplikasi yang jendelanya ada di desktop virtual lain; `0`: hanya jendela desktop ini |
| `dockbar.clickmin` | `1` | Klik ikon aplikasi yang sedang di depan untuk meminimalkan jendelanya; `0`: pindah ke jendela berikutnya |
| `dockbar.fly` | `1` | Jendela mengecil masuk ke ikonnya saat diminimalkan lewat Dock, dan tumbuh lagi saat dibuka |
| `dockbar.badges` | `1` | Angka notifikasi Windows di ikon aplikasi |
| `dockbar.shelf` | `1` | Tombol Rak di ujung deretan aplikasi: jatuhkan berkas untuk menyimpannya, klik untuk membuka tab Rak |
| `dockbar.downloads`, `dockbar.trash` | `1` di bar atas, `0` di Biasa | Tombol Unduhan dan Recycle Bin setelah Rak |
| `dockbar.downloads.view` | `list` | Kartu Unduhan sebagai `list` (10 baris) atau `grid` (kisi 4×3) |
| `search.more` | `0` | Hasil tambahan di kapsul cari dan Tepi Start (Pengaturan › Dock › Perilaku › **Hasil tambahan di kapsul cari**, aktif kalau Dock menyala): perintah offline, jendela terbuka, baris Pengaturan, Jalankan, dan teks dari riwayat clipboard (paling banyak 3). Mati: indeks program di PATH dan baris Pengaturan tidak dibangun, dan yang sudah ada dibuang |
| `dockbar.stacks` | kosong | Folder yang disematkan ke Dock: `jalur>l` (daftar) atau `jalur>g` (kisi) dipisah `\|`, paling banyak 8; folder jaringan ditolak. Isinya dibaca hanya saat tile diklik |
| `dockbar.trayicons` | kosong | Urutan ikon tray dan pilihan bar: `id>p` selalu di bar, `id>h` disembunyikan dari bar, `id>-` urutan saja, dipisah `\|`, paling banyak 64. `id` adalah GUID ikon dalam kurung kurawal, atau jalur exe huruf kecil + `:` + uID. Kosong mengikuti Windows |
| `dockbar.search`, `dockbar.taskview` | `1`, `0` | Tombol cari dan semua jendela saat menggantikan taskbar |
| `dockbar.tray` | `1` | Ikon tray pindah ke dock saat menggantikan taskbar |
| `dockbar.w.clock`, `dockbar.w.media`, `dockbar.w.ai`, `dockbar.w.timer`, `dockbar.w.weather`, `dockbar.w.battery`, `dockbar.w.system`, `dockbar.w.disk`, `dockbar.w.net`, `dockbar.w.calendar` | `1` (`system`, `disk`, `net`, `calendar`: `0`) | Widget dock; `system` menampilkan lama PC menyala saat disorot; `calendar` tanggal hari ini dan acara berikutnya dari jadwal, klik membuka kalender; `disk` satu bar per drive tetap, paling banyak empat, ruang kosong saat disorot (dibaca tiap menit); `net` kecepatan unduh dan unggah dengan grafik semenit terakhir (tiap 2 detik) |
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
| `eyes.beat` | `0` | Mata di Mini melompat kecil mengikuti ketukan lagu |
| `island.on` | `1` | `0`: hanya Dock. Pil, panel, dan mata island berhenti, dan notifikasi serta pengingat tampil sebagai kartu di atas Dock. Hanya berlaku bila `dockbar.on=1`; mematikannya ikut menyalakan Dock, dan mematikan Dock mengembalikan `island.on` ke `1` |
| `idle.clock.weight` | `normal` | Bobot jam island saat diam bila `idle.face=clock`: `normal` atau `bold` |
| `idle.screen`, `idle.screen.min` | `0`, `5` | Layar santai setelah sekian menit tanpa input: jam besar, tanggal, lagu dan barisnya. Tidak muncul selama video, rapat, mikrofon atau kamera dipakai, atau aplikasi layar penuh |
| `agent.quota` | `1` | Pasang status line Tepi untuk kuota Claude saat Claude Code dihubungkan; diatur bersama `agent.quota.agents` oleh sakelar **Kuota agent** |
| `agent.quota.agents` | `1` | Kuota Codex, Antigravity, dan Copilot di tab Agen, termasuk status line Tepi di Antigravity CLI; diatur bersama `agent.quota` |
| `prompter.wpm` | `140` | Kecepatan teleprompter, kata per menit |
| `prompter.size` | `19` | Ukuran huruf teleprompter, px |
| `prompter.mirror` | `0` | Teleprompter dicerminkan |
| `prompter.width`, `prompter.height`, `prompter.bg` | `560`, `150`, `55` | Ukuran teleprompter dalam px (diubah dengan menyeret tepinya) dan kepekatan latar dalam persen |
| `lang` | `id` | `id`, `en`, atau kode berkas di folder `lang` (misalnya `es`); kode yang berkasnya hilang atau kosong memakai bahasa Inggris |
| `clock.24` | `1` | `1` jam 24 (14.30), `0` jam 12 (2.30 pm) |
| `capture.show` | `0` | Island, Dock, dan bar atas ikut terekam saat screenshot dan rekam layar (tanpa efek kaca) |
| `a11y.announce` | `1` | Bacakan toast ke pembaca layar yang sedang aktif |
| `notif.banner` | `auto` | `auto`: Tepi muncul hanya untuk aplikasi yang banner Windows-nya mati; `tepi`: selalu |
| `share.mode` | `auto` | Mode berbagi layar: `auto`, `on`, atau `off` |
| `idle.left`, `idle.right` | kosong | Isi samping island diam: `clock`, `date`, `battery`, `weather`, `countdown` (ujian terdekat dalam 60 hari, misalnya `UTS · 5 hari`), `net` (kecepatan unduh atau unggah, dibaca tiap 2 detik) |
| `tidy` | `0` | Rapikan Downloads |
| `tidy.layout` | `type` | `type` (per jenis) atau `year` (tahun, lalu jenis) |
| `tidy.nudge` | `15` | Jumlah berkas lepas sebelum Tepi bertanya; `0` tidak pernah |
| `clipboard` | `0` | Riwayat clipboard: teks, gambar, dan berkas; kata sandi dan token dilewati |
| `clip.save` | `0` | Simpan riwayat clipboard terenkripsi (DPAPI) di `clips\` folder data; dihapus saat dimatikan |
| `downloads` | `1` | Progres unduhan |
| `class.island` | `1` | Kelas yang sedang berjalan tampil di island |
| `shelf` | `1` | Rak berkas |
| `shelf.keep`, `shelf.expire` | `0`, `0` | Simpan jalur rak di `shelf.txt`; kosongkan otomatis setelah `24` atau `72` jam |
| `convert` | `1` | Kotak **Ubah format** saat berkas diseret ke island |
| `shots` | `1` | Preview screenshot |
| `screenrec`, `screenrec.format`, `screenrec.fps`, `screenrec.cursor` | `0`, `mp4`, `15`, `1` | Rekam layar lewat ffmpeg yang terpasang; format `mp4` atau `gif`; frame per detik `10`, `15`, `20`, atau `30`; kursor ikut terekam |
| `shots.delay`, `shots.pin` | `0`, `0` | Screenshot tertunda di menu tray; tombol sematkan di preview screenshot |
| `terima`, `terima.dir`, `terima.max`, `terima.keep` | `0`, kosong, `500`, `0` | Terima berkas lewat QR; folder tujuan (kosong: `Downloads\Tepi`); batas per berkas dalam MB (`100`, `500`, `1000`, atau `2000`); tetap buka setelah HP selesai mengirim |
| `drives` | `1` | Flashdisk dicolok dan dikeluarkan |
| `meeting` | `1` | Mode rapat |
| `keys.caps`, `keys.num`, `keys.lang` | `1`, `0`, `1` | HUD Caps Lock, HUD Num Lock dan Scroll Lock, HUD bahasa input |
| `battery.unplug` | `0` | Ingatkan cabut charger di `80`, `85`, atau `90` persen; `0` mati |
| `note.to` | `rak` | Tujuan catatan kilat: `rak`, `todoist`, atau `notion` |
| `dnd` | `0` | Senyap: hanya izin, tenggat, sholat, dan timer yang muncul |
| `dnd.follow` | `0` | Senyap ikut menyala selama Jangan ganggu Windows aktif |
| `motion.reduce` | `auto` | `auto` mengikuti efek animasi Windows, `1` selalu tenang, `0` selalu penuh |
| `motion.feel` | `bawaan` | `tenang` (lebih lambat, tanpa pantulan), `bawaan`, atau `lincah` (lebih cepat, pantulan lebih besar). `motion.reduce` tetap menang |
| `power.follow` | `1` | Saat laptop memakai baterai atau Penghemat Baterai menyala: visualizer 12 kali per detik, piringan musik dan mata bergerak lebih jarang |
| `power.eco` | `0` | Selama layar terkunci atau mati, Windows menjalankan Tepi dengan daya rendah; gerak pertama setelah buka kunci bisa tersendat |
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
| `key.search` | `Win+Alt+Space` | Kapsul cari di sepertiga atas layar: aplikasi, berkas, halaman Pengaturan, dan web; butuh Dock. Perintah offline, jendela terbuka, baris Pengaturan, jalur seperti Win+R, dan clipboard hanya muncul kalau `search.more` menyala |
| `whatsnew.seen` | versi terpasang | Versi terakhir yang ringkasannya sudah tampil; kosongkan untuk melihatnya lagi saat Pengaturan dibuka |
| `tour.done` | `0` | Tur pengguna baru sudah selesai atau ditutup |
| `profile.offered` | `0` | `1` setelah kartu pilihan profil pernah tampil sesudah tur pertama |
| `key.rapat`, `key.dictate.paste` | `Ctrl+Alt+T`, kosong | Mulai atau hentikan rekaman rapat; tempel dikte terakhir |
| `key.paste.plain` | kosong | Tempel isi clipboard sebagai teks polos |
| `key.screenrec` | kosong | Rekam layar; tekan lagi untuk berhenti |
| `key.tile.left`, `.right`, `.top`, `.bottom`, `.third1`, `.third2`, `.third3`, `.tl`, `.tr`, `.bl`, `.br`, `.center`, `.full` | kosong | Tata jendela di depan: separuh, sepertiga, seperempat, tengah layar, penuh tanpa maksimalkan |
| `key.win.next` | kosong | Jendela berikutnya dari aplikasi di depan |

Variabel lingkungan untuk pengembangan:

- `TEPI_FPS=1` mencatat fps, biaya tiap bagian frame, dan frame yang lambat ke `tepi.log`.
- `TEPI_DUMP=<folder>` menyimpan frame yang dirender, karena efek kaca tidak terlihat di screenshot.
- `TEPI_SCALE=<angka>` memaksa skala tampilan.
- `TEPI_HOME=<folder>` memasang dan melepas hook di folder home lain, untuk menguji tanpa menyentuh konfigurasi agent yang asli.
- `TEPI_DIR=<folder>` menjalankan salinan uji dengan data sendiri, berdampingan dengan Tepi yang sedang dipakai. Salinan uji tidak menulis registry autostart, tidak mengecek pembaruan, dan memasang hook di `<folder>\home`.
- `TEPI_SIM=noeng,micdeny,novc,wblock` membuat Tepi bersikap seolah pengenal ucapan Inggris belum ada, izin mikrofon ditolak, Visual C++ runtime belum terpasang, atau whisper.cpp diblokir, untuk menguji pesan dan halaman Siapkan suara dan AI. Boleh dipakai sebagian, misalnya `TEPI_SIM=novc`.
- `TEPI_OPEN=<id>` membuka halaman Pengaturan itu saat Tepi mulai, misalnya `TEPI_OPEN=siap`. Hanya berlaku di salinan uji `TEPI_DIR`.
- `build.cmd <keluaran.exe>` membangun ke lokasi lain, supaya exe yang sedang berjalan tidak tersentuh.
