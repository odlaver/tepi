[English](README.en.md)

<p align="center">
  <img src="https://odlaver.github.io/tepi/assets/img/readme-banner.jpg" alt="Tepi, dynamic island untuk Windows dan Android">
</p>

<p align="center">
  <a href="https://github.com/odlaver/tepi/releases/latest/download/Tepi.exe"><b>Unduh untuk Windows</b></a>
  ·
  <a href="https://github.com/odlaver/tepi-android/releases/latest"><b>Unduh untuk Android</b></a>
  ·
  <a href="https://odlaver.github.io/tepi/">Situs</a>
  ·
  <a href="https://github.com/odlaver/tepi/releases">Semua rilis</a>
</p>

# Tepi

Tepi duduk tenang di tepi atas layar, lalu membesar saat ada yang terjadi: lagu dan liriknya, agent coding yang minta izin, tugas yang mendekati tenggat, pesan masuk, timer, sampai waktu sholat. Tampilannya Liquid Glass dengan gerak pegas. Exe-nya sekitar 2,5 MB, native C# tanpa browser engine, dalam bahasa Indonesia dan Inggris, dengan bahasa lain lewat [berkas terjemahan](docs/terjemahan.md).

Sekarang juga ada [Tepi Android](https://github.com/odlaver/tepi-android): island di sekitar kamera depan HP, yang tersambung ke laptop dengan memindai QR.

## Baru di 2.6.5

- **Liquid glass yang bening**: kaca bening dengan garis kilau tipis di tepinya. Island, Dock, kartu, jendela lirik, bar atas, dan menu klik kanan memakainya. Ada pilihan **Tingkat bening** (Pekat, Seimbang, Bening), Kilau ikut kursor, Bentuk cair, dan Ikuti Windows, serta lima latar untuk jendela lirik.
- **Clipboard lengkap**: gambar dan berkas ikut tercatat, bisa dicari dan disematkan, dan angka 1 sampai 9 langsung menempel. Kata sandi dan token tidak disimpan. **Simpan riwayat** dan **Tempel teks polos** ada sebagai pilihan.
- **Tangkapan layar**: **Rekam layar** ke MP4 atau GIF lewat ffmpeg yang terpasang, **Screenshot tertunda**, dan **Sematkan screenshot**. Nyalakan di Pengaturan › Rak dan berkas.
- **Terima berkas lewat QR**: HP di Wi-Fi yang sama memindai QR di island dan mengirim berkas lewat browser, tanpa aplikasi. Port hanya terbuka selama QR tampil.
- **Jendela dan desktop**: **Tata jendela** (separuh, sepertiga, seperempat) dari menu bar atas atau pintasan, **Akhiri tugas** di Dock, dan penanda desktop virtual di bar atas.
- **Dock lebih lengkap**: folder di Dock sebagai daftar atau kisi, atur ikon tray, grup ikon, ikon pilihan sendiri, Dock di kiri atau kanan, dan ikut posisi taskbar Windows. **Sudut aktif** menjalankan aksi saat kursor didorong ke pojok layar.
- **Kapsul cari dan profil**: kapsul mencari aplikasi, berkas, dan halaman Pengaturan. Setelah **Hasil tambahan di kapsul cari** dinyalakan di Pengaturan › Dock › Perilaku, ia juga memahami hitungan, konversi, dan perintah offline, serta mencari jendela terbuka, baris Pengaturan, jalur seperti Win+R, dan clipboard. Empat **profil** siap pakai di Pengaturan › Dasar › Profil.
- **Agent dan skrip**: Cursor dan Factory Droid (pantau saja), agent di WSL dan lewat SSH, riwayat agent 7 hari, **server MCP**, serta `--activity` dan `--item` untuk aktivitas dan butir dari skrip. Lihat [Protokol](docs/protokol.md).
- **Pengaturan lebih ringkas**: tiap halaman dimulai dari sakelar utama fiturnya, pilihan yang jarang dipakai pindah ke halaman di dalamnya, dan Dock terbagi per bagian. **Tur Pengaturan** 12 langkah mengenalkan pintasan utama.
- **Yang kecil**: mode gelap Windows otomatis, lirik dan menu aplikasi di bar atas, terjemahan lirik, jatuhkan berkas .lrc ke jendela lirik, mata ikut irama, layar santai, sudut layar membulat, hemat daya saat pakai baterai, bahasa lain lewat berkas terjemahan, serta halaman **Beban** dan **Cek kesehatan** di Pengaturan › Tentang.

Fitur yang berjalan terus di latar mati sampai dinyalakan di Pengaturan.

Sejak 2.6.4: **kapsul cari** (Win+Alt+Space), **tunjuk lalu tanya**, **lirik pilihan dan huruf latin**, **hitung mundur ujian**, dan pintasan Windows yang lebih lengkap.

Sejak 2.6.3: **tampilan bar atas** dengan island sebagai notch, **jendela lirik**, serta Unduhan dan Recycle Bin di Dock.

Sejak 2.6.2: **Dengarkan terus** tanpa menekan tombol, **perintah perangkat dan lagu** lewat suara, dan halaman **Siapkan suara dan AI**.

Sejak 2.6.1: **island di mana saja**, **Dock** yang bisa menggantikan taskbar, **Ngobrol dengan Tepi**, serta **perbaiki dan terjemahkan** teks.

Sejak 2.6: **Dikte** tanpa tangan, **Suruh Tepi** yang jalan tanpa internet, dan **Transkrip rapat** tanpa bot.

Catatan lengkapnya ada di [halaman rilis](https://github.com/odlaver/tepi/releases/latest).

## Isinya

| | |
|---|---|
| **Musik dan lirik** | Spotify, YouTube, Apple Music, dan pemutar lain. Lirik tersinkron menyapu kata demi kata, atau tampil di jendela lirik sendiri dengan terjemahan di bawah barisnya; visualizer membaca suara yang benar-benar diputar. |
| **Agent coding** | Claude Code, Codex, Antigravity, Copilot CLI, Cursor, dan Factory Droid, juga yang berjalan di WSL atau lewat SSH; tiap sesi bertanda agentnya. Status sesi, rencana kerja, kuota tiap agent, riwayat 7 hari, dan izin Claude Code dan Codex yang bisa dijawab dari island. Agent lain yang mendukung MCP bisa memakai island lewat `Tepi.exe --mcp`. [Selengkapnya](docs/agen.md) |
| **Kuliah** | Tugas dan jadwal dari [Kulia](https://kulia.live), Notion, Todoist, dan kalender iCal. [Selengkapnya](docs/integrasi.md) |
| **Pesan** | WhatsApp, Telegram, Discord, Teams, Slack, dan email dari pusat notifikasi Windows. Satu pesan, satu banner: tidak dobel dengan banner Windows atau HP. |
| **Dikte dan rapat** | Tahan Ctrl kanan, bicara, lepas: teksnya ditempel di aplikasi mana pun, dalam bahasa Indonesia yang bercampur istilah Inggris. Kamus istilah dan snippet; suaranya diubah jadi teks oleh Groq, OpenAI, server kustom, atau offline di laptop ini. Rekam panggilan tanpa bot jadi transkrip Kamu dan Lawan bicara, plus ringkasan dan to-do. Suruh Tepi memasang pengingat, timer, dan catatan dari kalimat biasa, dan meneruskan perintah lain ke layanan teks pilihanmu (Groq, OpenAI, Claude, Gemini, Ollama, dan lainnya). [Selengkapnya](docs/fitur.md) |
| **HP** | Kode OTP, notifikasi, baterai, dan kirim berkas dua arah dengan Tepi Android. HP mana pun juga bisa mengirim berkas lewat QR tanpa aplikasi. [Selengkapnya](docs/hp.md) |
| **Rak, clipboard, dan Ubah format** | Seret berkas ke island untuk disimpan sementara, atau ubah ke JPG, PDF, MP3, DOCX, dan lainnya. Riwayat clipboard berisi teks, gambar, dan berkas, bisa dicari dan disematkan. Rapikan Downloads dengan Urungkan. |
| **Kontrol** | Volume per aplikasi, kecerahan, Wi-Fi, Bluetooth, mikrofon, mode gelap, laptop tetap terjaga, dan timer. |
| **Pengingat** | Sholat (dihitung di laptop, tanpa internet), cuaca dan hujan, minum, istirahat mata, peregangan. |
| **Mini** | Sliver kecil yang tembus klik, dengan dua mata yang berkedip dan berekspresi. |
| **Dock dan bar atas** | Dock kaca di tepi bawah yang bisa menggantikan taskbar, dan tampilan bar atas dengan menu, status, dan jam, dengan island sebagai notch. Folder, grup ikon, tata jendela, dan sudut aktif ikut tersedia. Semuanya pilihan, tidak menyala sendiri saat dipasang. |
| **Lainnya** | [Teleprompter](docs/teleprompter.md), cermin kamera, catatan kilat, preview dan rekam layar, mode rapat, flashdisk, [skrip](docs/skrip.md), dan navigasi keyboard penuh. |

Daftar fitur lengkap dan cara pakainya ada di [Fitur dan cara pakai](docs/fitur.md).

## Pasang

1. Unduh [**Tepi.exe**](https://github.com/odlaver/tepi/releases/latest/download/Tepi.exe), lalu jalankan.
2. Kalau Windows SmartScreen memperingatkan, pilih **More info** lalu **Run anyway**. Exe belum ditandatangani; [cara memastikan exe-nya asli](docs/privasi-keamanan.md#tanda-tangan-kode).
3. Ikon Tepi muncul di system tray. Arahkan kursor ke island di tepi atas layar untuk membuka panel.

Syarat: Windows 10 versi 2004 ke atas atau Windows 11, 64-bit. Tepi memberi tahu sendiri saat ada versi baru: klik kanan ikon Tepi, lalu **Perbarui**.

Untuk HP: pasang APK dari [tepi-android](https://github.com/odlaver/tepi-android/releases/latest) (Android 10 ke atas), lalu ikuti [langkah menyambungkan](docs/hp.md#menyambungkan).

## Dokumentasi

| Topik | Isi |
|---|---|
| [Fitur dan cara pakai](docs/fitur.md) | Semua fitur, gestur, menu, dan navigasi keyboard |
| [Pengaturan](docs/pengaturan.md) | Isi tiap halaman Pengaturan dan semua kunci `settings.ini` |
| [Tepi Android dan HP](docs/hp.md) | Apa saja yang lewat sambungan HP, dan cara memasangkan |
| [Agent coding](docs/agen.md) | Menghubungkan agent, WSL dan SSH, menjawab izin, chat ke sesi, kuota tiap agent, server MCP |
| [Integrasi](docs/integrasi.md) | Kulia, Notion, Todoist, kalender iCal, dan notifikasi pesan |
| [Paket tema](docs/paket-tema.md) | Warna, lambang, maskot, sapaan, dan suara buatan sendiri |
| [Teleprompter](docs/teleprompter.md) | Naskah di tepi atas layar, dekat kamera |
| [Skrip](docs/skrip.md) | `Tepi.exe --notify`, `--run`, `--activity`, `--item`, dan `--mcp` dari terminal |
| [Protokol](docs/protokol.md) | Kontrak `Tepi.exe` dan alamat lokal untuk skrip dan plugin |
| [Contoh skrip](docs/contoh-skrip.md) | Build, GitHub Actions, ffmpeg, dan yt-dlp di island |
| [Terjemahan](docs/terjemahan.md) | Membuat berkas bahasa sendiri untuk Tepi |
| [Performa](docs/performa.md) | Hasil ukur CPU dan memori |
| [Privasi dan keamanan](docs/privasi-keamanan.md) | Layanan luar yang dihubungi, model keamanan, tanda tangan kode |

Paket tema juga bisa dibuat di [pembuat paket](https://odlaver.github.io/tepi/pack/) tanpa menyentuh berkas.

## Build sendiri

Tidak perlu memasang SDK. Compiler C# untuk .NET Framework 4.8 sudah ada di Windows:

```
build.cmd
```

Hasilnya `Tepi.exe` di folder yang sama. Variabel lingkungan untuk pengembangan ada di [Pengaturan](docs/pengaturan.md#pengaturan-lanjutan).

## Keamanan

Menemukan celah? Laporkan secara privat lewat tab **Security › Report a vulnerability** di repo ini, jangan lewat issue publik.

## Lisensi

[MIT](LICENSE), dibuat oleh R. Revaldo Vabiansyah ([@odlaver](https://github.com/odlaver)).
