# Pemutar musik Windows

Tepi membaca metadata dan mengirim kontrol lewat sesi **System Media Transport Controls (SMTC)** Windows. Pemutar yang tidak menerbitkan sesi SMTC tidak bisa dibaca Tepi sampai integrasi pemutarnya diaktifkan. Cek dulu apakah judul lagu muncul di kontrol media Windows; kalau tidak muncul di sana, Tepi juga belum bisa melihatnya.

## AIMP

Di AIMP 5, pasang plugin **Windows 10 Media Control** dari [katalog plugin AIMP](https://aimp.ru/?do=catalog&rec_id=1097), lalu mulai ulang AIMP dan putar lagu. AIMP 6 memiliki dukungan kontrol media Windows default. Setelah sesi AIMP terlihat di Windows, Tepi akan membacanya; pilih sumber AIMP dari menu pemutar bila ada beberapa sesi.

## VLC

VLC desktop perlu integrasi SMTC. Pasang plugin `vlc-win10smtc` yang cocok dengan arsitektur VLC (x64 atau x86) dari [halaman proyek dan rilisnya](https://github.com/spmn/vlc-win10smtc). Salin DLL plugin ke folder `plugins/misc` di instalasi VLC. Di VLC, buka **Tools → Preferences**, pilih **Show settings: All → Interface → Control interfaces**, centang **Windows 10 SMTC integration**, simpan, lalu mulai ulang VLC.

## Pemutar lain

Aktifkan opsi bernama **Windows media controls**, **media keys**, **SMTC**, atau integrasi Windows di pengaturan pemutar. Beberapa pemutar memerlukan plugin terpisah. Browser dan situs juga harus menerbitkan sesi media; mulai pemutaran sekali agar sesi dibuat.

## Jika Tepi belum menampilkan lagu

1. Pastikan lagu sedang diputar dan judulnya terlihat di kontrol media Windows.
2. Mulai ulang pemutar setelah mengaktifkan integrasi.
3. Tutup pemutar lain sementara, lalu periksa lagi Tepi.
4. Kalau sesi Windows tersedia tapi Tepi belum berubah, buka ulang panel Musik. Daftar sumber akan disegarkan ketika sesi media berubah.

Nama dan kontrol yang tersedia bergantung pada informasi yang dikirim pemutar ke Windows. Tepi tidak bisa menambah metadata atau tombol yang tidak disediakan oleh sesi tersebut.
