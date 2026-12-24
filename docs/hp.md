# Tepi Android dan sambungan HP

[← Kembali ke README](../README.md)

Tepi Android adalah dynamic island di sekitar kamera depan, untuk HP yang tidak punya island bawaan: lagu dan lirik, pesan dengan balas cepat, panggilan, unduhan, navigasi Maps, timer, waktu sholat, Agenda dari Kulia, Todoist, Notion, atau iCal, dan Mode bank. Kode sumber dan APK-nya ada di [odlaver/tepi-android](https://github.com/odlaver/tepi-android).

Setelah tersambung ke Tepi di laptop:

- Kode OTP dari SMS, email, aplikasi bank, dan aplikasi lain muncul di island dengan hanya dua angka terakhir terlihat. **Salin** menyalin kode utuh, lalu kode itu dihapus dari clipboard semenit kemudian.
- Notifikasi pesan dari HP masuk ke Pesan di laptop. Aplikasi mana yang ikut diatur di HP: Tepi > **Laptop** > **Pilih aplikasi** (misalnya Telegram dimatikan karena Telegram Desktop sudah ada di laptop). Kode OTP tidak terpengaruh dan tetap ikut sakelar **Kode OTP**.
- Pertanyaan Claude Code (pilihan, kotak centang, jawaban lain) dan persetujuan rencana bisa dijawab dari HP dengan pilihan aslinya. Menyetujui rencana meminta sidik jari atau kunci layar.
- Berkas dari HP (menu Bagikan › **Kirim ke laptop**, tombol **Kirim file** di tab Rak, atau tombol kirim di samping isi Rak) masuk ke `Downloads\Tepi` dan Rak. Berkas di laptop dikirim ke HP lewat **Kirim berkas** di tab HP atau klik kanan berkas di Rak.
- Permintaan izin agen bisa dijawab dari HP selama HP dan laptop di Wi-Fi yang sama. Kalau isinya (perintah, tautan, atau isian alat) tidak muat di kartu HP, ketuk **Baca semua**, lalu **Izinkan** di halaman itu. Permintaan yang lebih dari 1.500 karakter hanya bisa ditolak dari HP dan diizinkan di laptop. Tepi Android sebelum 2.6.1 belum punya **Baca semua**, jadi dari sana hanya permintaan yang muat di kartu, paling banyak 120 karakter, yang bisa diizinkan. Untuk perubahan berkas, yang tampil di HP adalah lokasi berkas dan jumlah barisnya; isi perubahannya hanya terlihat di laptop.
- Tab HP menampilkan nama HP, status, dan baterainya.
- Saat agen di laptop selesai (20 detik ke atas), HP menampilkan kartu dan notifikasi berisi agen, proyek, ringkasan, dan lamanya. Diatur di HP: Tepi > **Laptop** > **Saat agen selesai**.
- Opsional, mati sampai dinyalakan di laptop: **Tunggu balasan dari HP saat agen selesai**. Claude Code menunggu balasanmu dari HP (paling lama 10 menit), lalu lanjut dengan isinya. Mengirim balasan meminta sidik jari atau kunci layar. Lihat [Membalas agen dari HP](agen.md#membalas-agen-dari-hp).
- **Kirim perintah** ke sesi Claude Code yang sedang jalan, kapan saja: island › tab **Agen** (ketuk sesi) atau Tepi › **Laptop** › **Sesi agen**. Dikirim setelah sidik jari atau kunci layar; agen menerimanya saat selesai giliran (atau langsung kalau sedang menunggu balasan). Paling banyak 5 antre per sesi, hilang setelah 30 menit, bisa dibatalkan. Di laptop: **Antrean perintah dari HP** (bawaannya nyala). Butuh Tepi laptop dengan protokol HP 4. Lihat [Perintah dari HP](agen.md#perintah-dari-hp-antrean).
- Halaman sesi di HP berbentuk chat (protokol HP 5): pesanmu, balasan Claude, dan satu baris per alat (misalnya `Bash · git status`, perintah dipotong 60 karakter), terbaru di bawah, diperbarui tiap 2 detik selama halaman terbuka. Perintah antre tampil abu-abu dengan **menunggu** dan tombol batal, lalu **terkirim ✓** setelah masuk ke agen. Baris status di bawah judul: **Bekerja**, **Menunggu balasan HP** dengan hitung mundur (perintah langsung masuk), atau **Agen diam** (perintah masuk setelah terminal dipakai lagi; nyalakan **Tunggu balasan dari HP** supaya langsung). Percakapan dibaca dari transkrip Claude Code di laptop, hanya bagian akhirnya, hanya saat diminta HP; pikiran model dan keluaran alat tidak pernah dikirim. Bisa dimatikan di laptop: **Pengaturan › Agen › Tampilkan percakapan di HP**. Sesi Codex, Gemini, dan lainnya hanya menampilkan antrean dan status.
- **Izinkan sejenis 10 menit** di kartu izin HP: mengizinkan permintaan sejenis di sesi itu selama 10 menit, setelah sidik jari atau kunci layar. Lihat [Menjawab izin](agen.md#menjawab-izin).
- Clipboard, hanya saat diminta, tidak pernah sinkron sendiri, teks saja, paling banyak 64 KB:
  - Laptop ke HP, cara cepat: salin teks seperti biasa (Ctrl+C). Selama HP tersambung, island menampilkan **Kirim ke HP?** dengan cuplikan teksnya selama 4 detik; klik untuk mengirim, abaikan kalau tidak perlu. Salinan beruntun hanya ditawarkan yang terakhir. Tidak ditawarkan untuk: salinan dari pengelola kata sandi (yang menandai salinannya agar tidak direkam), teks yang mirip kata sandi atau token (misalnya `sk-…`, `ghp_…`, `AKIA…`, `eyJ…`, atau satu kata acak 16 sampai 128 karakter), teks kosong atau lebih dari 64 KB, teks yang sama dengan tawaran sebelumnya, teks yang baru datang dari HP atau disalin oleh Tepi sendiri, dan saat layar penuh, game, presentasi, Senyap, atau rapat. Bisa dimatikan di laptop: **Tawarkan kirim ke HP saat menyalin**.
  - Laptop ke HP, manual: klik kanan ikon Tepi › **Kirim clipboard ke HP**, atau **Clipboard** di tab HP. HP langsung menyalinnya dan menampilkan kartu; kalau island tidak tampil (layar mati), notifikasi **Clipboard dari laptop** menyalinnya lagi saat diketuk. Menunggu paling lama 2 menit sampai HP tersambung.
  - HP ke laptop: Android 10 ke atas tidak mengizinkan aplikasi di belakang membaca clipboard, jadi HP tidak bisa menawarkan sendiri setelah menyalin. Yang paling cepat:
    - Tombol **Kirim salinan ke laptop** di Home island (buka island, ketuk sekali). Tampil selama laptop tersambung; bisa dimatikan di HP: Tepi > **Laptop** > **Tombol kirim salinan di Home**.
    - Ubin Pengaturan Cepat **Kirim clipboard**: tarik panel notifikasi, ketuk ubinnya. Tambahkan dulu lewat ikon pensil di Pengaturan Cepat. Ubinnya abu-abu kalau belum ada laptop.
    - Tombol dan ubin ini menolak teks yang ditandai sensitif oleh aplikasinya (Android 13 ke atas), teks yang mirip kata sandi atau token, dan teks yang baru datang dari laptop.
    - Cara lama tetap ada: Tepi > **Laptop** > **Kirim clipboard ke laptop**, atau menu island **Kirim clipboard ke laptop** (tanpa penyaring kata sandi).
    - Tepi membuka halaman transparan sesaat untuk membaca clipboard. Laptop langsung menyalinnya dan menampilkan toast. Bisa dimatikan di laptop: **Clipboard dari HP**.
- Menu Bagikan › **Kirim ke laptop** juga menerima teks dan tautan: isinya masuk ke clipboard laptop dengan toast, tautan tidak dibuka.

## Menyambungkan

1. Di HP: pasang APK Tepi Android dari [tepi-android/releases](https://github.com/odlaver/tepi-android/releases). Di laptop, tautannya ada di **Pengaturan › HP dan akun › HP › Aplikasi di HP**.
2. Di laptop: **Pengaturan › HP dan akun › HP**, nyalakan **Hubungkan HP**, lalu klik **Buat kode**.
3. Di HP: buka Tepi > **Laptop** > **Pindai QR**, arahkan kamera ke kode QR di laptop, lalu ketuk **Sambungkan**. Bisa juga dipindai dari aplikasi kamera HP. Tanpa kamera, ketik alamat dan kode 12 karakter yang muncul di laptop.
4. Windows Firewall akan bertanya sekali; izinkan untuk jaringan privat.

Kode berlaku 5 menit dan hangus setelah lima kali salah. Tab HP muncul sendiri setelah sambungan dinyalakan. Selama kode QR tampil, jendela Pengaturan tidak ikut terekam saat screen share.

## Dari luar Wi-Fi (relay)

Tanpa relay, HP dan laptop harus di Wi-Fi yang sama. Supaya tetap tersambung dari data seluler atau jaringan lain, jalankan relay di server milikmu sendiri (Docker, satu subdomain HTTPS), lalu isi alamatnya di **Pengaturan › HP dan akun › HP › Alamat relay** dan nyalakan **Sambung dari mana saja (relay)**. Tidak ada relay publik bawaan. Panduan lengkap: [relay/README.md](../relay/README.md).

Relay hanya meneruskan isi yang sudah tersegel dengan kunci pasangan laptop dan HP; pemilik server tidak bisa membaca atau memalsukannya. Di Wi-Fi yang sama, HP tetap memakai jalur langsung.

## Protokol HP

Semua permintaan dan balasan tersegel (AES-256-CBC + HMAC) dengan kunci pasangan. `pv` di status naik saat ada kolom baru; HP lama mengabaikan kolom yang tidak dikenalnya.

- **4**: `sessions[]` punya `id` (handle), `agent`, `commands`, `queue[{id,text,at}]`; status punya `queueOn`. `/phone/decide` menerima `{"queue":{"session":id,"text":"…"}}` dan `{"queue_cancel":itemId}`.
- **5**:
  - `sessions[].wait`: `"held"` (Stop sedang ditahan menunggu HP, sampai `waitUntil` dalam ms), `"idle"` (selesai atau diam, tidak ada yang menahan; perintah masuk saat terminal dipakai lagi), atau tidak ada saat bekerja.
  - `queue[].state`: `"queued"` atau `"sent"` (dengan `sentAt`); yang terkirim tetap terdaftar 30 menit.
  - Status punya `replyOn` dan `chatOn`.
  - `/phone/decide {"chat":{"session":id,"after":seq}}` dibalas `{"ok":true,"chat":{"session":id,"items":[{"seq","role","text","at"}],"more":false}}`. `role` berisi `user`, `assistant`, `tool`, atau `phone` (balasan Stop hook dari HP). `seq` = posisi byte baris di transkrip ditambah nomor blok, jadi HP cukup meminta `after` = `seq` terakhir. Paling banyak 40 item; teks dipotong 4.000 karakter. `"off":true` kalau dimatikan, `"reset":true` kalau transkripnya berganti.

## Keamanan

Sambungan HP mati sampai dinyalakan, berjalan langsung di jaringan yang sama (atau lewat relay milikmu sendiri bila dinyalakan), dan Tepi tidak pernah menjalankan apa pun yang datang dari HP. Rinciannya ada di [Privasi dan keamanan](privasi-keamanan.md).
