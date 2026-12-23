# Performa

[← Kembali ke README](../README.md)

Ringan. Island tidak menggambar apa pun selama tidak ada yang bergerak; bagian kecil yang hidup (visualizer, lirik, spinner, timer) digambar ulang sendiri, tepat pada refresh layar. Diukur di laptop Intel Core i3-1115G4 pada 1 November 2026, bergantian dengan versi 2.1 memakai lagu dan lirik tiruan yang sama, 45 detik per putaran, median 3 putaran:

| Kondisi | 2.1 | 2.4 |
|---|---|---|
| Musik diputar, lirik di island | 3,8% CPU | 2,6% CPU |
| Panel terbuka selagi musik diputar | 0,7% CPU | 0,6% CPU |
| Memori saat panel terbuka | sekitar 21 MB | sekitar 22 MB |

Persen CPU dihitung terhadap satu core; Task Manager membaginya lagi dengan jumlah thread, jadi angka di sana lebih kecil. Sejak 2.2, bagian yang hidup digambar tepat pada refresh layar, tanpa frame kosong di antaranya, jadi musik sekitar sepertiga lebih ringan. Di 2.5, visualizer turun ke 24 kali per detik dan penangkap suaranya hanya bangun sekali per frame. Diukur 2 November 2026 dengan menghitung siklus CPU, 2.5 dan 2.4 berjalan berdampingan: musik dengan visualizer 7% lebih ringan, island diam dengan musik 10% lebih ringan, panel terbuka sama, memori selisih 1 MB. Sambungan HP mati sampai dinyalakan; selama menyala, Tepi hanya menunggu pesan dari HP.

## 2.6.6

Diukur 23 Desember 2026 siang di laptop yang sama, saat laptop tidak dipakai. Perbaikan gerak, kaca, dan tata letak yang masuk sore harinya belum ikut terukur, jadi angka build yang dirilis bisa berbeda. 2.6.5 dan 2.6.6 berjalan berdampingan di luar layar dengan pengaturan sendiri dan lagu tiruan. Tiap kondisi dibiarkan tenang 15 detik lalu diukur 60 detik. Angkanya siklus CPU proses, median 3 ronde:

| Kondisi | 2.6.5 | 2.6.6 | Selisih |
|---|---|---|---|
| Island diam | 1.438 juta/menit | 1.440 juta/menit | 0% |
| Musik, lirik di island | 3.196 juta/menit | 3.200 juta/menit | 0% |
| Musik, panel Musik terbuka | 6.666 juta/menit | 6.526 juta/menit | −2% |
| Memori privat, panel Musik terbuka | 19 MB | 19 MB | 0 MB |
| Puncak memori saat Tepi dibuka | 166 MB | 86 MB | −80 MB |

Kaca hanya bisa dinilai di layar sungguhan, dan sejak 2.6.6 kacanya digambar Windows (DWM), jadi biaya Tepi dan DWM dijumlahkan lalu dikurangi beban layar yang sama tanpa Tepi. Persen dari satu core, median 5 ronde:

| Di layar sungguhan, kaca Liquid | 2.6.5 | 2.6.6 |
|---|---|---|
| Diam, layar tidak bergerak | 5,6% | 2,2% |
| Kursor menyapu Dock terus-menerus | 33,6% | 29,2% |
| Panel island dibuka-tutup terus-menerus | 35,4% | 47,1% |

Saat diam 2.6.6 lebih ringan. Selama panel membuka dan menutup 2.6.6 lebih berat, karena isi di balik kacanya sekarang ikut digambar di setiap frame. Menyapu Dock kira-kira sama.

Exe 2.6.6 berukuran 3.256 KB, naik 748 KB dari 2.6.5.

## 2.6.5

Diukur 2 Desember 2026 di laptop yang sama, saat laptop juga dipakai bekerja. Build sebelum paket 2.6.5 dan build 2.6.5 berjalan berdampingan di luar layar dengan pengaturan sendiri dan lagu tiruan, bergantian siapa yang menyala lebih dulu. Tiap kondisi dibiarkan tenang 15 detik lalu diukur 60 detik, 3 ronde. Angkanya siklus CPU proses, median 3 ronde:

| Kondisi | Sebelum | 2.6.5 | Selisih |
|---|---|---|---|
| Island diam | 2.597 juta/menit | 2.021 juta/menit | −22% |
| Musik, lirik di island | 6.964 juta/menit | 6.416 juta/menit | −8% |
| Musik, panel Musik terbuka | 12.773 juta/menit | 12.188 juta/menit | −5% |
| Memori privat, panel Musik terbuka | 24 MB | 34 MB | +9 MB |

2.6.5 lebih rendah di setiap ronde dan setiap kondisi. Penurunan saat diam datang dari Dock yang tidak lagi menggambar ulang untuk nilai yang tidak tampil, timer yang digabung Windows, dan visualizer yang lebih jarang bekerja saat hening.

Uji di luar layar tidak mengukur kaca Liquid, karena di sana tidak ada latar untuk ditangkap. Di layar sungguhan, build sebelum dan sesudah dipasang bergantian dua kali dan diukur 30 detik tiap kali selagi laptop dipakai: Tepi memakai 2,3–9,3% satu core sebelum dan 2,2–6,3% sesudah, dan DWM 14–26% sebelum dan 11–27% sesudah. Rentang keduanya saling menimpa dan mengikuti apa yang sedang bergerak di layar, jadi bebannya setara.

Kaca Liquid di 2.6.5 lebih bening, jadi lebih peka terhadap gerak di belakangnya, dan bar atas kini ikut membaca layar. Dua hal menahan biayanya. Selama ada yang bergerak di layar (jendela berpindah, animasi Tepi sendiri), kaca tidak membaca layar dan baru menyegarkan diri 0,2 detik setelah semuanya diam, paling lama tertunda 1 detik. Kalau latar terus berubah, misalnya video, kaca membaca 4 kali per detik pada detik pertama, lalu 2 kali, lalu sekali per detik. Dengan latar tiruan yang terus bergerak, island, Dock, dan bar atas bersama-sama memakai 4,3% satu core.

Exe 2.6.5 berukuran 2.508 KB, naik 459 KB dari 2.6.4.

## 2.6.4

Diukur 1 Desember 2026 di laptop yang sama, saat laptop juga dipakai bekerja, dengan alat ukur dan kondisi yang sama seperti 2.6.3: Tepi uji terpisah dengan pengaturan sendiri, lagu tiruan, dan semua jendela di luar layar. Tiap kondisi dibiarkan tenang 4 detik lalu diukur 8 detik, 3 putaran.

2.6.3.1 dan 2.6.4 dijalankan dua kali bergantian, lalu dua kali berdampingan sekaligus, supaya gangguan dari pekerjaan lain di laptop mengenai keduanya sama rata. Median 12 putaran:

| Kondisi | 2.6.3.1 | 2.6.4 |
|---|---|---|
| Island diam | 1,0% CPU | 0,7% CPU |
| Musik, lirik di island | 2,6% CPU | 2,8% CPU |
| Musik, panel Musik terbuka | 3,8% CPU | 4,5% CPU |
| Dock tanpa widget | 0,7% CPU | 0,9% CPU |
| Memori, island diam setelah semua kondisi | 12–14 MB | 8–13 MB |

Selisih tiap baris masih di dalam derau: alat ini menghitung waktu CPU dalam langkah sekitar 0,2%, dan rentang putaran kedua versi saling menimpa (panel Musik 2,3–7,8% untuk 2.6.3.1 dan 2,5–7,6% untuk 2.6.4). Ukuran yang lebih tajam adalah siklus CPU total seluruh urutan kondisi saat keduanya berjalan berdampingan: 2.6.4 memakai 2,6% lebih banyak di putaran pertama dan 0,03% di putaran kedua, jadi bebannya sama dengan 2.6.3.1.

Fitur baru hanya bekerja saat dipakai. Kapsul cari terbuka dalam 110 ms dan menjawab ketikan dalam 36 ms. Pembaca QR membaca QR versi 1–40 dalam waktu di bawah 50 ms, dan hanya berjalan pada area yang kamu kotaki. Huruf latin lirik dihitung sekali per baris saat baris itu pertama tampil. Hitung mundur ujian digambar ulang sekali per menit, sama seperti jam di samping island.

Exe 2.6.4 berukuran 2.049 KB, naik 71 KB dari 2.6.3.1.

## 2.6.3

Diukur 27 November 2026 di laptop yang sama, saat laptop juga dipakai bekerja. Tepi uji berjalan terpisah dari Tepi yang terpasang, dengan pengaturan sendiri, lagu dan wallpaper tiruan, dan semua jendelanya di luar layar. Tiap kondisi dibiarkan tenang 4 detik lalu diukur 8 detik.

2.6.2.1 dan 2.6.3 dijalankan bergantian dengan alat ukur yang sama, dua kali masing-masing (median 6 putaran; panel Musik 15 putaran):

| Kondisi | 2.6.2.1 | 2.6.3 |
|---|---|---|
| Island diam | 0,7% CPU | 0,7% CPU |
| Musik, lirik di island | 2,4% CPU | 2,4% CPU |
| Musik, panel Musik terbuka | 3,5% CPU | 3,9% CPU |
| Dock tanpa widget | 0,7% CPU | 0,4% CPU |

Selisih di panel Musik masih di dalam derau: rentang putarannya 2,5–6,6% untuk 2.6.2.1 dan 2,7–5,6% untuk 2.6.3.

Fitur baru, median 9 putaran dalam pengukuran terpisah. Baris pertama diukur ulang di putaran yang sama sebagai pembanding, jadi angkanya berbeda dari tabel di atas:

| Kondisi | CPU |
|---|---|
| Musik, lirik di island | 3,3% |
| Musik, jendela lirik terbuka, latar sampul album | 1,6% |
| Musik, jendela lirik terbuka, latar kaca | 1,8% |
| Dock tanpa widget | 0,8% |
| Dock dengan widget disk dan internet | 1,2% |
| Bar atas dan Dock | 1,2% |
| Bar atas dan Dock, musik diputar | 4,1% |

Selama jendela lirik terbuka, island berhenti menyapu lirik, jadi CPU saat musik justru turun. Disk dibaca sekali semenit (0,07 ms) dan kecepatan internet tiap 2 detik (0,14 ms). Kaca bar atas dan jendela lirik dipotong dari salinan wallpaper berukuran seperempat yang hanya dibuat ulang saat wallpaper berganti. Mode **Sembunyikan bar atas otomatis** memeriksa posisi kursor 10 kali per detik, sekitar 5 µs sekali periksa, dan hanya selama mode itu menyala.

| Memori (private working set) | MB |
|---|---|
| Island diam | 8 |
| Jendela lirik terbuka | 18–22 |
| Bar atas, Dock, dan widget | 11–28 |
| Tepi terpasang setelah 12 menit dipakai (bar atas, Dock, widget sistem) | 23 |

Exe 2.6.3 berukuran 1.976 KB, naik 93 KB dari 2.6.2.1.

## 2.6.2

Diukur 17 November 2026 di laptop yang sama, saat laptop juga menjalankan pekerjaan lain (terminal dan beberapa proses build), jadi angkanya lebih berisik daripada pengukuran sebelumnya. Tiap kondisi dibiarkan tenang 4 detik lalu diukur 8 detik; angka di bawah adalah median dari 3 putaran.

| Kondisi | CPU |
|---|---|
| Island diam | 0,6% (putaran: 0,8 · 0,2 · 0,6) |
| Timer fokus di island | 2,7% (1,4 · 2,9 · 2,7) |
| Panel terbuka, rata-rata 11 tab | 1,2% (1,2 · 0,7 · 1,5) |

| Memori (private working set) | MB |
|---|---|
| Diam, setelah panel ditutup | 6 |
| Diam, sesaat setelah start | 18 |
| Panel terbuka | 18–27 |

Membuka panel dan pindah tab rata-rata 3–6 ms per frame (`TEPI_FPS=1`). Saat pindah tab beruntun, frame terlama 14 ms; gambar pertama sebuah halaman bisa sampai 39 ms.

Di 2.6.2 island tidak lagi bereaksi pada gerakan kursor dan kursor teks di seluruh Windows: hanya perpindahan jendela utuh yang membangunkan kaca dan pemeriksaan Dock.

## Semua tampilan, keadaan tenang

Diukur 5 November 2026 dengan data asli (Kulia, lirik, naskah prompter): tiap tampilan diberi 4 detik untuk tenang, lalu CPU dihitung selama 8 detik.

| Kondisi | CPU |
|---|---|
| Island diam, mata mengikuti kursor | 0,2–1% |
| Mini | 0,2% |
| Panel terbuka, tab apa pun | 0–0,8% |
| Timer, stopwatch, atau fokus di island | 1,2–1,8% |
| Dikte sedang mendengar | 2,3% |

Membuka Pengaturan sekitar 120 ms, berpindah halaman 18–66 ms. Menyalin screenshot 4K kini hanya menahan island kurang dari 1 ms (sebelumnya 165 ms): thumbnail dan berkasnya dibuat di belakang.

Untuk mengukur sendiri, jalankan dengan `TEPI_FPS=1`: log mencatat fps, frame lambat beserta bagiannya, serta CPU thread UI dan seluruh proses. Jangan pasang `TEPI_DUMP` saat mengukur, karena setiap frame yang bergerak ikut disimpan sebagai PNG dan angkanya jadi berlipat.
