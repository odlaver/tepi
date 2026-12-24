# Agen coding

[← Kembali ke README](../README.md)

Tepi memantau Claude Code, Codex, Antigravity, Copilot CLI, Cursor, dan Factory Droid: status sesi, rencana kerja, ringkasan saat selesai, dan kuota Claude, Codex, Antigravity, serta Copilot. Permintaan izin dari Claude Code dan Codex bisa dijawab langsung dari island.

## Menghubungkan agen

1. Klik kanan ikon Tepi, pilih **Hubungkan agen**, lalu pilih agennya. Agen yang tidak ada di komputer ditandai *tidak ditemukan*.
2. Buka sesi baru di agen itu. Sesi yang sudah terbuka sebelumnya tidak ikut terpantau.

Klik nama yang sama sekali lagi untuk melepasnya. Sebelum mengubah berkas, Tepi menyimpan salinannya dengan akhiran `.bak-tepi`. Hook dan pengaturan lain di berkas itu tidak disentuh.

| Agen | Yang bisa dilakukan Tepi | Berkas yang diubah | Catatan |
|---|---|---|---|
| Claude Code | Pantau, izinkan, tolak | `settings.json` di setiap profil (`%USERPROFILE%\.claude` dan `%USERPROFILE%\.claude-*`) | |
| Codex | Pantau, izinkan, tolak | `%USERPROFILE%\.codex\hooks.json` (atau `%CODEX_HOME%`) | Codex menjalankan hook baru setelah dipercayai: buka `/hooks` di Codex sekali. |
| Antigravity | Pantau | `%USERPROFILE%\.gemini\config\hooks.json` | Berlaku untuk app, CLI, dan IDE. Izin tetap dijawab di Antigravity dan mengikuti aturannya sendiri. Hook dari versi lama ditulis ulang otomatis saat Tepi dibuka; setelah itu tutup Antigravity sampai benar-benar keluar lalu buka lagi, karena hook baru terbaca saat Antigravity dibuka. |
| Copilot CLI | Pantau | `%USERPROFILE%\.copilot\settings.json` (atau `%COPILOT_HOME%`) | Izin tetap dijawab di Copilot. Hook lain di berkas itu tidak disentuh. |
| Cursor | Pantau | `%USERPROFILE%\.cursor\hooks.json` | Hook dibaca aplikasi desktop Cursor. Izin tetap dijawab di Cursor: hook izin Cursor memblokir aksi kalau keluarannya kosong, jadi Tepi tidak memasangnya. Yang dipasang hanya hook sesi, prompt, perintah shell, dan edit berkas. |
| Factory Droid | Pantau | `%USERPROFILE%\.factory\hooks.json` | Droid tidak punya event izin, jadi permintaan izin tampil di island sebagai "Menunggu izin di terminal" dan dijawab di terminal. |

Cara kerjanya:

- Claude Code mengirim event ke `http://127.0.0.1:<port>/hook`. Instalasi baru memakai port acak; instalasi lama tetap di 47821 sampai kamu menekan **Ganti port acak** di Pengaturan › Agen coding › Sambungan agen. Agen lain menjalankan `Tepi.exe --relay <agent>`, yang membaca port dari `settings.ini` dan meneruskan event ke alamat yang sama. Semua request memakai token acak yang dibuat saat Tepi pertama kali jalan. Request tanpa token yang benar, atau yang datang dari browser, ditolak.
- Tab **Agen** menampilkan durasi setiap sesi, jumlah berkas yang diubah, dan jumlah perintah yang dijalankan. Tiap sesi bertanda **Claude**, **Codex**, **Antigravity**, **Copilot**, **Cursor**, atau **Droid**, juga di island saat agen bekerja dan di toast **Selesai**. Sesi Claude dari profil kedua ikut menyebut nama profilnya.
- Codex dan Antigravity tidak mengabarkan saat sesinya ditutup, jadi sesinya hilang sendiri dari daftar setelah diam 30 menit. Sesi Claude Code hilang 3 menit setelah ditutup.
- Klik sesi di tab **Agen** untuk membuka jendela terminal sesi itu; klik toast **Selesai** membuka sesi itu di tab Agen dulu. Kalau beberapa sesi ada di tab berbeda dalam satu jendela Windows Terminal, yang dibuka jendelanya.
- Saat agen minta izin, island berbalik warna (putih di tema Gelap) dan menahan permintaan itu sampai kamu memilih. Kalau tidak dijawab dalam 110 detik, atau kamu memilih **Terminal**, keputusan kembali ke prompt biasa di terminal.
- Kalau Tepi sedang tidak jalan, agen tetap bekerja seperti biasa tanpa pesan galat.
- Hook menyimpan lokasi `Tepi.exe`. Kalau exe dipindah, lepas lalu hubungkan lagi dari menu.
- Hook `Stop` dan `SessionEnd` Claude Code memakai `curl` lewat Git Bash, yang memang dibutuhkan Claude Code di Windows.

## Agen di WSL

Pengaturan › Agen coding › WSL dan SSH › **Agen di WSL** › **Cari distro**, lalu **Pasang di WSL** di distro yang diinginkan. Tepi memasang hook untuk Claude Code, Codex, dan Factory Droid yang foldernya ada di home Linux (`~/.claude`, `~/.codex`, `~/.factory`). Hook memanggil `Tepi.exe --relay` lewat interop WSL, jadi tidak butuh jaringan atau token di sisi Linux. Izin Claude Code dan Codex di WSL bisa dijawab dari island seperti biasa.

- Interop WSL harus menyala (`[interop] enabled` di `/etc/wsl.conf` tidak `false`).
- Folder mount dari `[automount] root` dihormati; bawaannya `/mnt/`.
- Kalau `Tepi.exe` dipindah, tekan **Lepas** lalu **Pasang di WSL** lagi.
- Klik sesi WSL di tab **Agen** belum tentu bisa membawa terminalnya ke depan.

## Agen lewat SSH

Untuk agen di server Linux. Pengaturan › Agen coding › WSL dan SSH › **Agen lewat SSH** › **Buat skrip** membuka folder `ssh` di folder data Tepi:

- `.tepi\tepi-relay.sh`: skrip `sh` kecil yang mengirim event ke Tepi lewat `curl`. Kalau Tepi tidak terjangkau, skrip diam dan agen jalan seperti biasa.
- `.tepi\tepi-header`: token Tepi. Skrip memberikannya ke curl dari berkas, jadi token tidak muncul di daftar proses server.
- `hooks\`: berkas hook Claude Code, Codex, dan Factory Droid yang memanggil skrip itu, untuk digabung ke berkas yang sama di server.
- `cara-pakai.txt`: perintahnya. Salin `.tepi` ke home server dengan `scp -r`, beri `chmod 600` pada `tepi-header`, gabungkan hook, lalu sambungkan dengan `ssh -R <port>:127.0.0.1:<port> user@server`. Port bisa diganti di server lewat variabel `TEPI_PORT`.

Server butuh `sh` dan `curl` 7.55 atau lebih baru. Siapa pun yang bisa membaca `tepi-header` di server bisa mengirim event ke Tepi selama `ssh -R` tersambung, jadi biarkan berkas itu hanya bisa dibaca akunmu. Kalau port Tepi berganti (misalnya lewat **Ganti port acak**), buat skrip lagi.

## Riwayat

Pengaturan › Agen coding › **Riwayat agen**, mati sampai dinyalakan. Saat nyala, halaman Agen coding menampilkan 7 hari terakhir dari log sesi yang sudah ada di laptop: sesi per hari untuk Claude Code, Codex, dan Copilot CLI, lama kerja per hari, jumlah berkas yang diubah beserta lima nama yang paling sering, dan kuota puncak per hari dari log Codex dan Copilot. Log dibaca di latar saat halaman dibuka, paling banyak 300 berkas, 96 MB, dan 6 detik; hasilnya tidak disimpan di disk. Yang dicatat hanya angka dan nama berkas, isi prompt dan kode tidak diambil. Kuota Claude tidak tercatat di log sesinya, jadi tidak ikut di grafik.

## Kuota

Tiap baris kuota di tab **Agen** diawali nama AI-nya: Claude, Codex, Antigravity, atau Copilot. Peringatan muncul sekali per jendela di 80% dan 95% untuk semua agen; yang 95% tetap muncul walau Senyap atau Mini.

### Claude Code

Tepi membaca kuota Claude Code dari status line resminya, tanpa menyentuh token login. Saat Claude Code dihubungkan, Tepi memasang `"<Tepi.exe>" --statusline` sebagai status line di setiap profil. Kalau sudah ada status line lain, status line itu tetap jalan dan keluarannya tetap ditampilkan. Saat dilepas, nilai lamanya dikembalikan persis.

- Tab **Agen** menampilkan pemakaian jendela 5 jam dan 7 hari beserta jam resetnya. Ringkasan ikut menampilkannya saat pemakaian 70% ke atas.
- Peringatan muncul sekali per jendela di 80% dan 95%. Yang 95% tetap muncul walau Senyap atau Mini.
- Data baru ada untuk langganan Pro atau Max, setelah balasan pertama di sesi baru.
- Kalau Claude Code sudah dihubungkan sebelum versi 2.0, nyalakan **Pengaturan › Agen coding › Kuota agen**.

### Codex, Antigravity, Copilot

Diatur bersama kuota Claude lewat satu sakelar, **Pengaturan › Agen coding › Kuota agen**, yang menyala sejak awal. Agennya perlu dihubungkan dulu.

| Agen | Sumber | Yang tampil |
|---|---|---|
| Codex | `rate_limits` di log sesi terbaru, `%USERPROFILE%\.codex\sessions` | Jendela kuota Codex, misalnya 5 jam, 7 hari, atau 30 hari |
| Antigravity | Status line Antigravity CLI: Tepi memasang `<Tepi.exe> --statusline` di `%USERPROFILE%\.gemini\antigravity-cli\settings.json` dan mengembalikan nilai lamanya saat dilepas | Kuota mingguan Gemini dan model lain |
| Copilot | `quotaSnapshots` di log sesi terbaru, `%USERPROFILE%\.copilot\session-state` | Premium request bulanan |

Kuota Codex dan Copilot dibaca saat Tepi dibuka dan setiap kali agennya selesai menjawab. Kuota Antigravity diperbarui setiap status line-nya jalan, jadi muncul setelah sesi Antigravity CLI dibuka.

## Menjawab izin

- **Izinkan** dan **Tolak** menjawab permintaan itu saja.
- **Selalu** mengizinkan permintaan itu, lalu mengizinkan otomatis permintaan yang persis sama di sesi yang sama. "Persis sama" dicocokkan lewat sidik SHA-256 atas seluruh isi permintaan, termasuk opsi seperti jalan di latar atau tanpa sandbox. Ingatan ini hilang saat sesi selesai.
- **Terminal** mengembalikan keputusan ke prompt di terminal dan membawa jendela terminalnya ke depan.
- Diff atau perintah yang lebih dari 10 baris bisa digulir di dalam kartu. **Izinkan** dan **Selalu** baru terbuka setelah digulir sampai akhir. Yang lebih dari 300 baris, atau teks perintah yang terlalu panjang untuk island, tetap dijawab di terminal.
- Opsi perintah yang mengubah cara jalannya (misalnya jalan di latar, batas waktu, tanpa sandbox) tampil di samping nama alat.
- Karakter tak terlihat dan pembalik arah teks (bidi, zero-width) tampil sebagai kode seperti `<U+202E>`, supaya isi perintah tidak bisa disamarkan.

### Pertanyaan dan rencana (Claude Code)

Saat Claude Code bertanya lewat `AskUserQuestion` atau minta persetujuan rencana lewat `ExitPlanMode`, kartu island dan HP menampilkan pertanyaan aslinya, bukan Izinkan/Tolak.

- **Pertanyaan**: tiap pertanyaan tampil dengan judul singkatnya. Pilih satu tampil sebagai tombol bulat, pilih beberapa sebagai kotak centang. **Lainnya…** membuka isian teks; untuk pilih satu, teks itu menggantikan pilihan. Lebih dari satu pertanyaan: **Lanjut** dan panah ‹ › berpindah halaman, **Kirim** terbuka setelah semua terjawab. **Tolak** menolak pertanyaannya, **Jawab di terminal** mengembalikannya ke prompt terminal.
- **Rencana**: rencana bisa digulir sampai 900 baris. **Setujui rencana** baru terbuka setelah digulir sampai akhir. **Lanjut rencanakan** membuka isian masukan (boleh kosong) yang dikirim ke Claude sebagai alasan penolakan.
- Jawaban dikirim lewat `updatedInput` dengan `answers` berisi teks pertanyaan → label pilihan. Pilihan ganda digabung dengan `, `; teks **Lainnya** dipakai apa adanya.
- Tepi menahan hook `PreToolUse` hanya untuk dua alat ini (hook lain dijawab saat itu juga). Selama ditahan, prompt terminal belum muncul; tidak dijawab dalam `agent.wait` detik (bawaan 110) atau **Jawab di terminal** mengembalikannya ke terminal. Kalau Claude Code memakai `PermissionRequest` untuk alat ini, kartu yang sama muncul di sana. `agent.ask.pre` = `false` mematikan penahanan di `PreToolUse`, jadi kartu hanya muncul lewat `PermissionRequest`.
- Hook lama (sebelum fitur ini) memakai batas waktu 5 detik untuk `PreToolUse`. Lepas lalu hubungkan lagi Claude Code di Pengaturan supaya batasnya jadi 130 detik.

## Chat ke agen

Di tab **Agen**, arahkan kursor ke sebuah sesi lalu klik **Chat**. Jendelanya menampilkan status sesi, rencana kerja, dan kuota Claude. Tulis prompt, tekan Enter (Shift+Enter untuk baris baru). Prompt yang pernah dikirim ada di **Riwayat** per proyek, dan prompt yang sering dipakai bisa disimpan sebagai **Templat** di `%APPDATA%\Tepi\templat-chat.txt`. Tepi membawa terminal sesi itu ke depan, lalu mengetik prompt dan menekan Enter. Kalau terminalnya tidak bisa dibawa ke depan, tidak ada yang diketik.

Kalau beberapa sesi berjalan di tab berbeda dalam satu jendela Windows Terminal, prompt masuk ke tab yang sedang aktif. Kotak chat mengingatkan hal ini. Tekan panah atas dan bawah di kotak chat untuk memanggil prompt yang pernah dikirim (hanya di memori, hilang saat Tepi ditutup).

## Server MCP

Agen yang mendukung MCP bisa memakai island lewat `Tepi.exe --mcp`, tanpa hook khusus: toast, aktivitas dengan progres, pertanyaan dengan sampai tiga tombol yang jawabannya kembali ke agen, timer, dan pengingat. Nyalakan **Pengaturan › Agen coding › Skrip dan MCP › Server MCP** (mati sampai dinyalakan), lalu tekan **Salin konfigurasi** dan tempel isinya ke pengaturan MCP agen itu. Tiap agen yang tersambung menjalankan satu proses `Tepi.exe --mcp`, sekitar 28 MB selama sesinya. Server ini hanya menampilkan teks polos dan tidak membuka atau menjalankan apa pun dari isinya. Alat, versi protokol, dan batasnya ada di [Protokol](protokol.md#--mcp).
