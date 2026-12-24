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

## Menyambungkan

1. Di HP: pasang APK Tepi Android dari [tepi-android/releases](https://github.com/odlaver/tepi-android/releases). Di laptop, tautannya ada di **Pengaturan › HP dan akun › HP › Aplikasi di HP**.
2. Di laptop: **Pengaturan › HP dan akun › HP**, nyalakan **Hubungkan HP**, lalu klik **Buat kode**.
3. Di HP: buka Tepi > **Laptop** > **Pindai QR**, arahkan kamera ke kode QR di laptop, lalu ketuk **Sambungkan**. Bisa juga dipindai dari aplikasi kamera HP. Tanpa kamera, ketik alamat dan kode 12 karakter yang muncul di laptop.
4. Windows Firewall akan bertanya sekali; izinkan untuk jaringan privat.

Kode berlaku 5 menit dan hangus setelah lima kali salah. Tab HP muncul sendiri setelah sambungan dinyalakan. Selama kode QR tampil, jendela Pengaturan tidak ikut terekam saat screen share.

## Dari luar Wi-Fi (relay)

Tanpa relay, HP dan laptop harus di Wi-Fi yang sama. Supaya tetap tersambung dari data seluler atau jaringan lain, jalankan relay di server milikmu sendiri (Docker, satu subdomain HTTPS), lalu isi alamatnya di **Pengaturan › HP dan akun › HP › Alamat relay** dan nyalakan **Sambung dari mana saja (relay)**. Tidak ada relay publik bawaan. Panduan lengkap: [relay/README.md](../relay/README.md).

Relay hanya meneruskan isi yang sudah tersegel dengan kunci pasangan laptop dan HP; pemilik server tidak bisa membaca atau memalsukannya. Di Wi-Fi yang sama, HP tetap memakai jalur langsung.

## Keamanan

Sambungan HP mati sampai dinyalakan, berjalan langsung di jaringan yang sama (atau lewat relay milikmu sendiri bila dinyalakan), dan Tepi tidak pernah menjalankan apa pun yang datang dari HP. Rinciannya ada di [Privasi dan keamanan](privasi-keamanan.md).
