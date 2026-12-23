# Kulia, Notion, Todoist, kalender, Spotify, dan pesan

[← Kembali ke README](../README.md)

## Kulia

1. Buka tab **Kuliah** (atau klik kanan ikon Tepi, lalu **Kulia > Masuk ke Kulia**).
2. Browser membuka [kulia.live](https://kulia.live). Masuk di sana kalau belum.
3. Tekan **Hubungkan Tepi**. Tab browser boleh ditutup sesudahnya.

Selesai. Tugas aktif dan jadwal kelasmu langsung tampil, lalu diperbarui tiap 10 menit. Kalau belum punya akun, daftar dulu di kulia.live.

Sesi login disimpan terenkripsi dengan DPAPI Windows dan hanya bisa dibuka oleh akun Windows-mu. Untuk keluar: klik kanan ikon Tepi, lalu **Kulia > Keluar dari Kulia**.

## Integrasi

Buka **Pengaturan › HP dan akun**. Tiap layanan yang belum tersambung punya tombol **Lihat langkah** yang membuka panduannya satu per satu, lengkap dengan tombol ke halaman yang dimaksud.

- **Notion**: buat integrasi internal di [notion.so/my-integrations](https://www.notion.so/my-integrations) (tombol **Buat token Notion** di Tepi membukanya), salin tokennya, lalu bagikan database tugasmu ke integrasi itu (di Notion: **••• > Connections**). Pilih database, kolom tanggal, dan kolom selesai. Tugas bisa ditandai selesai dari Tepi kalau integrasinya diberi izin mengubah isi.
- **Todoist**: tempel token API dari **Pengaturan > Integrasi > Developer** di Todoist (**Ambil token Todoist** di Tepi membuka halaman itu). Tugas aktif yang punya tenggat ikut tampil dan bisa ditutup dari Tepi.
- **Kalender**: tempel tautan iCal (`https` atau `webcal`). Paling banyak 12 kalender. Cara mengambil tautannya:
  - **Google Calendar**: buka [Setelan](https://calendar.google.com/calendar/r/settings) lewat browser (aplikasi HP tidak punya menunya), pilih kalendermu di **Setelan untuk kalender saya**, lalu buka **Integrasikan kalender** dan salin **Alamat rahasia dalam format iCal**. Bukan alamat publik.
  - **Outlook**: buka **Kalender bersama** ([akun pribadi](https://outlook.live.com/calendar/0/options/calendar/SharedCalendars) atau [akun kantor/kampus](https://outlook.office.com/calendar/options/calendar/SharedCalendars)), di **Terbitkan kalender** pilih kalendernya dan **Dapat melihat semua detail**, tekan **Terbitkan**, lalu salin tautan ICS.
  - **iCloud**: buka [iCloud Kalender](https://www.icloud.com/calendar/), klik ikon bagikan di samping nama kalender, centang kalender publik, lalu salin tautan `webcal://`.
  - **Moodle kampus**: **Kalender > Impor atau ekspor kalender > Ekspor > Dapatkan URL kalender**.
  - Aplikasi lain: cari menu bernama iCal, ICS, webcal, atau langganan di pengaturan kalendernya.

Data diperbarui tiap 15 menit, atau lebih jarang kalau kalendernya meminta begitu (paling lama 6 jam), dan saat tab Kuliah dibuka. Token dan tautan kalender disimpan terenkripsi dengan DPAPI Windows dan tidak pernah ditulis ke log.

## Spotify

Tanpa pengaturan apa pun, "putar Evaluasi dari Hindia" memutar hasil teratas di YouTube Music lewat browser bawaanmu. Sambungkan Spotify kalau ingin lagunya main di aplikasi Spotify. Butuh Spotify **Premium**: Spotify hanya mengizinkan aplikasi lain memutar lagu untuk akun Premium, dan pemilik app developer juga wajib Premium. Tanpa Premium, "putar Evaluasi di Spotify" hanya membuka hasil pencarian Spotify.

1. Buka [developer.spotify.com/dashboard](https://developer.spotify.com/dashboard) dengan akun Spotify-mu, lalu **Create app**.
2. Isi nama dan deskripsi bebas. Di **Redirect URIs**, isi `http://127.0.0.1:43897/callback` persis seperti itu (pakai `http` dan `127.0.0.1`, bukan `localhost`), lalu klik **Add**. Centang **Web API**, lalu simpan.
3. Salin **Client ID** dari halaman app itu.
4. Di Tepi, buka **Pengaturan › HP dan akun › Spotify**, tempel Client ID, lalu **Masuk**. Browser terbuka; setujui izinnya.

App developer Spotify dibatasi 5 pengguna, jadi tiap orang sebaiknya membuat app sendiri. Tepi meminta izin mengatur pemutaran, melihat perangkat yang sedang memutar, dan membaca jenis akunmu. Kalau aplikasi Spotify di laptop belum terbuka, Tepi membukanya lalu memutar di sana. Login disimpan terenkripsi dengan DPAPI Windows; **Lepas** menghapusnya.

## Notifikasi pesan

- Saat pertama jalan, izinkan Tepi membaca notifikasi. Kalau terlewat: **Pengaturan Windows > Privasi & keamanan > Notifikasi**.
- Tepi hanya membaca notifikasi yang ditampilkan Windows. Chat yang kamu mute di WhatsApp tidak memunculkan notifikasi, jadi tidak ikut tampil.
- Bawaannya, selama Windows masih menampilkan banner sebuah aplikasi, pesannya hanya dihitung di tab Pesan. Supaya pesan muncul di island, klik **Jadikan utama** di **Pengaturan › Notifikasi › Cegah notifikasi ganda**, yang mematikan banner Windows untuk chat, panggilan, dan screenshot, atau matikan **Tampilkan banner notifikasi** per aplikasi di **Pengaturan Windows > Sistem > Notifikasi**.
- Pesan (paling banyak 40) tetap ada di Tepi sampai kamu membuka aplikasinya dari Tepi atau menghapusnya, termasuk dari aplikasi yang tidak menyimpan notifikasi di pusat notifikasi. Pesan seperti ini hilang kalau Tepi ditutup.
- Supaya pesan WhatsApp ikut hilang saat sudah dibaca di HP atau WhatsApp Web, nyalakan **Pengaturan > Sistem > Notifikasi > WhatsApp > Tampilkan notifikasi di pusat notifikasi**. Tanpa itu, Windows membuang notifikasinya sebelum WhatsApp sempat menariknya.
- Pesan yang dikirim ulang aplikasi dengan isi yang persis sama hanya muncul sekali.
- Kalau pesan WhatsApp tidak pernah muncul sama sekali, cek **Pengaturan > Sistem > Notifikasi > WhatsApp** dan pastikan notifikasinya menyala.
- Isi pesan tidak disimpan ke disk dan tidak dikirim ke mana pun.
