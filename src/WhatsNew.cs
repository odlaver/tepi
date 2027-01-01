using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    // Release highlights, shown once per version
    static class WhatsNew
    {
        public class Note
        {
            public string Version;
            // Title, detail, icon from Settings
            public string[][] Items;
        }

        // Newest first; Indonesian source, English in Lang
        public static readonly Note[] Notes =
        {
            new Note
            {
                Version = "2.6.8",
                Items = new[]
                {
                    new[] { "Cari fitur Tepi", "Ketik di kapsul cari atau menu Start Tepi, misalnya ambil warna, separuh kiri, atau timer tidur. Yang bertanda Jalankan langsung bekerja, yang bertanda Panduan membuka penjelasannya. Semua fitur ada di sana.", "\uE721" },
                    new[] { "Pintasan yang dijelaskan", "Tiap baris di Pengaturan › Pintasan sekarang menyebut gunanya, dan sembilan di antaranya punya tombol Coba. Fiturnya bisa dipakai tanpa memasang pintasan.", "\uE765" },
                    new[] { "Alt+Tab dari desktop kosong", "Pratinjau jendela sekarang muncul juga saat semua jendela sedang diperkecil. Sebelumnya Windows langsung berpindah tanpa pratinjau.", "\uE7C4" },
                    new[] { "Teks lebih mudah dibaca", "Teks abu-abu dibuat lebih jelas. Ukuran, ketebalan, dan kontras teks diatur di Pengaturan › Tema dan warna, begitu juga kepekatan island dan Dock.", "\uE8D2" },
                    new[] { "Kalender dengan catatan dan hari libur", "Klik tanggal di kalender Dock untuk menulis catatan. Libur nasional dan cuti bersama Indonesia 2026 dan 2027 ditandai, dan bisa dimatikan di Pengaturan › Dock.", "\uE787" },
                    new[] { "Desktop virtual dan layar penuh", "Klik titik desktop di Dock untuk langsung pindah. Layar penuh dikenali di game tanpa bingkai dan di monitor lain, dan pengingat menunggu sampai selesai.", "\uE740" },
                    new[] { "Perbaikan dari masukan kalian", "Tepi menunggu sebelum membaca clipboard, supaya tidak mengganggu DataLoad dan Oracle. Daftar Wi-Fi, menu ikon tray, tombol Tampilkan desktop, Mulai bersama Windows, dan paket tema ZIP lebih andal. Memori lebih hemat bagi pemakai Copilot.", "\uE90F" },
                },
            },
            new Note
            {
                Version = "2.6.7",
                Items = new[]
                {
                    new[] { "Jadwal Kulia selesai tidak berulang", "Semester dengan penanda beku tidak lagi dibaca sebagai jadwal aktif.", "\uE787" },
                    new[] { "Pengaturan dan UAC", "Jendela Pengaturan yang sudah terbuka dipulihkan ke depan. Menjalankan aplikasi sebagai administrator dari Dock tidak menahan UI Dock saat prompt UAC muncul.", "\uE713" },
                    new[] { "Dock dan island lebih fleksibel", "Paket tema bisa dimuat ulang; ikon tray dan pemutar bisa disembunyikan tanpa menghilangkan mata atau jam island. Persentase baterai tampil terpisah dari ikonnya di bar atas, dan USB bisa dikeluarkan dari Dock.", "\uE90E" },
                    new[] { "Jelajahi Pintasan", "Pengaturan › Pintasan berisi tombol untuk perintah Tepi, teks, dan jendela. Saat Dock menggantikan taskbar: Win+S membuka Cari, Win+A Kontrol cepat, Win+N Kalender, Win+X menu Windows, Win+T memilih aplikasi. Win+angka membuka aplikasi Dock; Shift membuat jendela baru, Ctrl pindah ke jendela berikutnya, Alt membuka Jump List.", "\uE765" },
                    new[] { "Desktop virtual dan layar penuh", "Dock dan jendela mengikuti desktop aktif; desktop baru tidak membawa jendela dari desktop utama. Menu klik kanan desktop tersedia, dan celah taskbar yang menghalangi layar penuh diperbaiki.", "\uE9D9" },
                    new[] { "Input, Wi-Fi, dan pemutar media", "Perbaikan tombol Win, Alt+Tab di Edge, Tampilkan desktop, input sintetis DataLoad, dan daftar Wi-Fi. Pemutar yang menerbitkan sesi media Windows bisa dikendalikan; AIMP 5 dan VLC perlu plugin.", "\uE8D7" },
                    new[] { "Peringatan Spark", "Saat jendela Spark berkedip di taskbar, Tepi menampilkan notifikasi umum. Tepi tidak terhubung ke akun atau server Spark.", "\uE8BD" },
                },
            },
            new Note
            {
                Version = "2.6.6",
                Items = new[]
                {
                    new[] { "Panduan semua fitur", "Pengaturan › Bantuan › Panduan memuat semua fitur Tepi: penjelasan, cara memakai, dan peragaan di layar untuk fitur yang bisa ditunjukkan. Tiap halaman Pengaturan juga punya tombol Jelaskan halaman ini.", "\uE736" },
                    new[] { "Pengaturan disusun ulang", "Semua halaman utama ada di daftar samping. Mulai cepat berisi pilihan yang paling sering diubah, pilihan yang jarang dipakai terlipat di Lanjutan, dan satu halaman bisa dikembalikan ke bawaan. Pencariannya mengerti kata sehari-hari seperti \"jam tebal\" atau \"azan\".", "\uE713" },
                    new[] { "Kaca baru", "Liquid glass sekarang digambar langsung oleh Windows, tanpa memotret layar, jadi isi di belakang panel ikut bergerak. Selama video atau halaman di bawahnya bergerak, pil island, Dock, dan bar atas jadi polos supaya laptop tetap ringan. Tidak ada lagi pita hitam di rekaman layar.", "\uE790" },
                    new[] { "Dock yang diam", "Ikon yang ditunjuk membesar di tempatnya tanpa menggeser ikon lain, dan aplikasi yang terbuka bertitik satu per jendela, sampai tiga. Cara lama masih ada di Pengaturan › Dock › Tampilan.", "\uE90E" },
                    new[] { "Island bisa dimatikan", "Pakai Dock saja: notifikasi dan pengingat muncul sebagai kartu di atas Dock. Island hanya keluar saat dibutuhkan, misalnya untuk izin agen atau dikte. Sakelarnya di Pengaturan › Island.", "\uE737" },
                    new[] { "Kota dari seluruh dunia", "Pilih negara, lalu kotanya: 246 negara dan wilayah, 10.777 kota, dengan zona waktunya. Cuaca dan waktu sholat mengikuti. Pengaturan › Lokasi dan pengingat.", "\uE774" },
                    new[] { "Kirim ke HP lewat QR", "Klik kanan berkas di Rak, pindai QR-nya, dan HP mengunduh lewat browser tanpa aplikasi. HP harus di Wi-Fi yang sama, dan jalurnya hanya terbuka selama QR tampil, kecuali untuk unduhan yang sedang berjalan. Nyalakan di Pengaturan › Berkas dan layar.", "\uE8EA" },
                    new[] { "Kompres sampai batas unggah", "Seret foto atau PDF ke Ubah format, pilih Kompres, lalu 200 KB, 500 KB, 1 MB, atau 2 MB. Kalau tidak bisa sekecil itu, Tepi menyebut ukuran terkecilnya.", "\uE7B8" },
                    new[] { "Pengingat dan hitung mundur buatanmu", "Minum obat, absen, bayar kos, atau tanggal wisuda: namanya, jamnya, dan harinya kamu yang tentukan. Pengaturan › Lokasi dan pengingat.", "\uE823" },
                    new[] { "Timer tidur", "Lagu dijeda atau laptop dikunci setelah 15, 30, 60, atau 90 menit. Satu menit sebelumnya muncul kartu dengan tombol Batal. Klik kanan island › Timer › Timer tidur.", "\uE708" },
                    new[] { "Dock dan desktop virtual", "Aplikasi yang dibuka di desktop baru tetap di sana, tidak lagi melempar ke desktop pertama. Ikon tray yang tidak sampai ke Dock tampil sebagai pengganti.", "\uE7C4" },
                    new[] { "Tambahan kecil", "Huruf jam tebal, lama PC menyala, widget Kalender di Dock, dan tur fitur yang selalu cocok dengan yang tampil di island.", "\uE8A9" },
                },
            },
            new Note
            {
                Version = "2.6.5",
                Items = new[]
                {
                    new[] { "Liquid glass yang bening", "Kaca bening dengan garis kilau tipis di tepinya, kini juga dipakai bar atas dan menu klik kanan. Pengaturan › Tema dan warna punya Kejernihan kaca (Pekat, Seimbang, Bening), serta Kilau ikut kursor, Bentuk cair, dan Ikuti transparansi Windows yang mati sampai dinyalakan. Jendela lirik punya lima latar di Pengaturan › Musik dan lirik.", "\uE790" },
                    new[] { "Clipboard lengkap", "Riwayat clipboard kini mencatat gambar dan berkas, bisa dicari, dan klip penting bisa disematkan; angka 1 sampai 9 langsung menempel, dan kata sandi serta token tidak disimpan. Riwayat clipboard, Simpan riwayat, dan pintasan Tempel teks polos mati sampai dinyalakan di Pengaturan.", "\uE77F" },
                    new[] { "Tangkapan layar lebih lengkap", "Rekam area layar ke MP4 atau GIF lewat ffmpeg yang terpasang, ambil screenshot dengan hitung mundur 3 atau 5 detik, dan sematkan screenshot di atas jendela lain. Nyalakan di Pengaturan › Berkas dan layar.", "\uE722" },
                    new[] { "Terima berkas lewat QR", "HP di Wi-Fi yang sama memindai QR di island, lalu mengirim berkas lewat browser tanpa aplikasi. Port hanya terbuka selama QR tampil; nyalakan di Pengaturan › Berkas dan layar.", "\uE8EA" },
                    new[] { "Jendela dan desktop", "Tata jendela menaruh jendela di separuh, sepertiga, atau seperempat layar dari menu Jendela di bar atas atau lewat pintasan, dan Akhiri tugas ada di klik kanan ikon Dock. Penanda desktop virtual di bar atas dan Jendela dari semua desktop di Dock mati sampai dinyalakan di Pengaturan › Dock.", "\uE7C4" },
                    new[] { "Folder, grup, dan sudut", "Sematkan folder ke Dock sebagai daftar atau kisi, atur ikon tray, kelompokkan ikon, ganti ikon aplikasi, dan taruh Dock di kiri atau kanan. Dock juga ikut posisi taskbar Windows, dan Sudut aktif (mati sampai dinyalakan di Pengaturan › Dock › Sudut layar) menjalankan aksi saat kursor didorong ke pojok layar.", "\uE8A9" },
                    new[] { "Kapsul cari dan profil", "Kapsul cari mencari aplikasi, berkas, dan halaman Pengaturan. Hasil tambahan di kapsul cari (Pengaturan › Dock › Perilaku, mati sampai dinyalakan) menambah hitungan, konversi, perintah offline Suruh Tepi, jendela terbuka, baris Pengaturan, jalur seperti Win+R, dan clipboard. Empat profil siap pakai (Minimal, Kuliah, Coding, Lengkap) ada di Pengaturan › Mulai cepat › Profil.", "\uE721" },
                    new[] { "Agen, skrip, dan MCP", "Tepi memantau Cursor dan Factory Droid, serta agen di WSL dan di server lewat SSH, dan Tepi.exe --activity, --item, dan --mcp memasang progres, tombol, dan teks di island untuk skrip dan agen. Aktivitas, butir, MCP, dan riwayat agen 7 hari mati sampai dinyalakan di Pengaturan › Agen coding.", "\uE756" },
                    new[] { "Pengaturan lebih ringkas", "Tiap halaman dimulai dari sakelar utama fiturnya, pilihan turunan baru muncul setelah sakelarnya nyala, dan pilihan yang jarang dipakai pindah ke halaman di dalamnya. Dock kini terbagi menjadi Tampilan, Perilaku, Aplikasi dan folder, Widget, Pengganti taskbar, Bar atas, dan Sudut layar. Tur Pengaturan 12 langkah mengenalkan pintasan utama dan bisa diulang dari Pengaturan › Bantuan.", "\uE713" },
                    new[] { "Pilihan kecil lainnya", "Bahasa lain lewat berkas terjemahan di folder data (Pengaturan › Umum), hemat daya saat pakai baterai, mode gelap Windows otomatis (jadwal atau matahari), baris lirik dan menu aplikasi di bar atas, terjemahan lirik, mata yang ikut irama, layar santai, sudut layar membulat, dan jatuhkan berkas .lrc ke jendela lirik. Halaman Beban dan Cek kesehatan ada di Pengaturan › Bantuan; sebagian besar lainnya mati sampai dinyalakan di Pengaturan.", "\uE712" },
                },
            },
            new Note
            {
                Version = "2.6.4",
                Items = new[]
                {
                    new[] { "Kapsul cari", "Tekan Win+Alt+Space untuk kapsul cari di tengah layar: aplikasi, berkas, halaman Pengaturan, dan web. Butuh Dock.", "\uE721" },
                    new[] { "Pintasan Windows lebih lengkap", "Win+X berisi menu lengkap Windows, Win+A punya 15 tile termasuk mode pesawat, lampu malam, dan hotspot, Win+N punya sesi fokus, dan Start punya ganti pengguna. Klik kanan ikon Dock menampilkan berkas terakhir dan tugas aplikasinya.", "\uE765" },
                    new[] { "Tunjuk lalu tanya", "Kotaki area di layar, dan Suruh Tepi langsung menjelaskan isinya. QR berisi tautan langsung terbuka di browser. Ada di menu tray, pintasannya di Pengaturan › Pintasan.", "\uE8F2" },
                    new[] { "Lirik pilihan dan huruf latin", "Lirik yang salah bisa diganti versi lain lewat klik kanan jendela lirik, dan lirik Korea serta Jepang bisa tampil dalam huruf latin.", "\uE8D6" },
                    new[] { "Hitung mundur ujian", "\"UTS · 5 hari\" di samping island dan di kartu Kuliah, dari tugas dan jadwal ujian 60 hari ke depan.", "\uE787" },
                    new[] { "Pengaturan lebih mudah", "Tur singkat saat Pengaturan pertama dibuka, ukuran ikon Dock bebas, dan penanda saat Dock atau island sedang dikendalikan keyboard. Dikte tidak lagi menutup Tepi saat clipboard berisi salinan dari Word.", "\uE713" },
                },
            },
            new Note
            {
                Version = "2.6.3.1",
                Items = new[]
                {
                    new[] { "Masuk ke Kulia lewat browser", "Tombol Masuk sekarang membuka kulia.live. Masuk di sana, lalu tekan Hubungkan Tepi. Cara lama dengan kode email gagal sejak kulia.live memakai verifikasi keamanan.", "\uE77B" },
                },
            },
            new Note
            {
                Version = "2.6.3",
                Items = new[]
                {
                    new[] { "Tampilan bar atas", "Bar di tepi atas dengan menu aplikasi, status, dan jam, dan island jadi notch di tengahnya. Jendela berhenti di bawah bar, atau bar sembunyi sampai kursor menyentuh tepi atas. Pilih di Pengaturan › Dock; Biasa mengembalikan setelan lamamu.", "\uE7F4" },
                    new[] { "Jendela lirik", "Lirik pindah ke jendela sendiri yang bisa digeser dan diubah ukurannya, berlatar sampul album, kaca, atau tembus. Klik kanan satu baris untuk menyamakan waktunya.", "\uE8D6" },
                    new[] { "Volume, Rak, Unduhan, dan Recycle Bin di Dock", "Gulir di atas ikon aplikasi untuk mengatur volumenya. Jatuhkan berkas ke Rak atau Recycle Bin, dan klik Unduhan untuk sepuluh berkas terbaru.", "\uE8A9" },
                    new[] { "Disk dan kecepatan internet", "Widget baru di Dock dan bar atas: sisa ruang tiap disk dan kecepatan unduh serta unggah.", "\uEDA2" },
                    new[] { "Suruh Tepi mengatur Tepi", "Bilang \"Tepi, buka pengaturan dock\", \"buka jendela lirik\", \"Tepi, pakai bar atas\", atau \"Tepi, buka rak\". Jalan tanpa internet.", "\uE765" },
                },
            },
            new Note
            {
                Version = "2.6.2.1",
                Items = new[]
                {
                    new[] { "Lagu di YouTube Music", "Minta lagu lewat Suruh Tepi atau suara, misalnya \"putar Hindia\", sekarang dibuka di YouTube Music, bukan YouTube biasa. Lagu favoritmu juga.", "\uE8D6" },
                    new[] { "Langkah di Integrasi", "Kulia, Notion, Todoist, Spotify, dan kalender punya tombol Lihat langkah di Pengaturan › HP dan akun. Untuk kalender, pilih Google, Outlook, iCloud, atau lainnya, lalu ikuti cara mengambil tautan iCal-nya.", "\uE897" },
                },
            },
            new Note
            {
                Version = "2.6.2",
                Items = new[]
                {
                    new[] { "Siapkan suara dan AI", "Halaman baru di Pengaturan yang mengecek mikrofon, mesin dikte, layanan teks, dan pengenal ucapan, lalu memandu yang kurang: key Groq gratis, model offline, Ollama, atau layanan lain.", "\uE9D5" },
                    new[] { "Dengarkan terus", "Ucapkan \"Tepi, pause\", \"Tepi, open Spotify\", atau \"Tepi, turn on wifi\" tanpa menekan tombol. Dikenali offline, dalam bahasa Inggris. Nyalakan di Pengaturan › Suara dan AI › Perintah suara.", "\uE720" },
                    new[] { "Perintah perangkat dan lagu", "Suruh Tepi menyalakan Wi-Fi dan Bluetooth, mengatur kecerahan, membuka aplikasi, dan memutar lagu dari judulnya, misalnya \"putar Evaluasi dari Hindia\".", "\uE765" },
                    new[] { "Lagu favorit", "Tempel tautan YouTube di Pengaturan › Suara dan AI › Perintah suara, lalu bilang \"putar lagu biasa\".", "\uE734" },
                    new[] { "Pesan yang menunjukkan jalan", "Saat dikte, rapat, atau Dengarkan terus belum bisa jalan, notifikasinya menyebut sebabnya. Klik untuk membuka tempat memperbaikinya, misalnya izin mikrofon Windows.", "\uE946" },
                    new[] { "Dock lebih lengkap", "Pengaturan cepat bergaya Windows 11, pencarian Start yang paham singkatan seperti \"wa\" untuk WhatsApp dan bisa mencari berkas, serta jendela yang mengecil masuk ke ikonnya saat diminimalkan.", "\uE90E" },
                    new[] { "Dari laporan pengguna", "Kirim saran terkirim lagi, Dock tetap di atas jendela lain, menu tertutup saat diklik di luar, klik ikon aplikasi yang di depan untuk meminimalkannya, dan tile Wi-Fi menyebut nama jaringan.", "\uE90F" },
                    new[] { "Coret di Edit gambar", "Coret bebas di atas screenshot dengan pilihan warna dan ketebalan, lalu urungkan per langkah. Kontribusi dari movlution.", "\uE70F" },
                    new[] { "Lebih halus", "Toggle dan Pengaturan bergerak lebih halus, lingkaran pengirim memakai warna aplikasinya, dan toast bisa digeser. Pesan, isi rak, dan tugas yang dihapus atau ditandai selesai bisa diurungkan selama 5 detik.", "\uE7AD" },
                },
            },
            new Note
            {
                Version = "2.6.1",
                Items = new[]
                {
                    new[] { "Island di mana saja", "Atas tengah, pojok atas, atau sisi kiri dan kanan layar dengan island berdiri tegak. Saat diam, island bisa menampilkan jam, tanggal, baterai, atau suhu di sampingnya.", "\uE759" },
                    new[] { "Dock", "Bar kaca di tepi bawah berisi aplikasi, pratinjau jendela, dan widget, yang bisa menggantikan taskbar Windows sepenuhnya. Nyalakan di Pengaturan › Dock.", "\uE90E" },
                    new[] { "Ringkasan pilihanmu", "Pilih dan urutkan kartunya, termasuk cuaca, baterai, clipboard, dan sholat. Panel yang lebar memakai tiga kolom.", "\uE80F" },
                    new[] { "Ngobrol dengan Tepi", "Suruh Tepi punya jendela obrolan yang ingat percakapannya, dan bisa memakai Groq, OpenAI, Claude, Gemini, OpenRouter, DeepSeek, Mistral, AI lokal di laptop sendiri, atau server sendiri.", "\uE8F2" },
                    new[] { "Perbaiki dan terjemahkan teks", "Blok teks di aplikasi apa pun, tekan pintasannya, dan teks itu diganti versi yang sudah diperbaiki atau diterjemahkan.", "\uE8AC" },
                    new[] { "Ubah format lebih lengkap", "PDF ke Word dan teks, OCR untuk foto dan hasil scan, kompres PDF, gambar, video, dan audio, gabung PDF dan gambar jadi satu, serta slide ke gambar.", "\uE8AB" },
                    new[] { "Notifikasi lebih rapi", "Tepi bisa jadi penerima utama banner chat, panggilan, dan screenshot. Pesan dari HP dan laptop tampil sekali, dan isinya disamarkan saat berbagi layar.", "\uE8BD" },
                    new[] { "Screenshot dan Downloads", "Screenshot bisa disamarkan, dipotong, diputar, dan dibalik. Berkas lepas di Downloads bisa dirapikan per jenis dan diurungkan selama satu jam.", "\uE7B3" },
                    new[] { "Agen lebih hati-hati", "Perintah berisiko selalu ditanya ulang, island merangkum hasil kerja agen, klik notifikasinya membuka sesinya di tab Agen, dan kuota semua agen kini satu sakelar.", "\uE756" },
                    new[] { "Pengaturan baru", "Dikelompokkan per kategori: pilih satu untuk melihat daftar halamannya. Aksesibilitas, Pintasan, dan Tentang langsung ada di samping.", "\uE713" },
                },
            },
            new Note
            {
                Version = "2.6.0.2",
                Items = new[]
                {
                    new[] { "Dikte", "Tahan Ctrl kanan di aplikasi apa pun, bicara, lalu lepas: teksnya ditempel di tempat kursor. Ada kamus istilah dan snippet, lewat layanan AI pilihanmu atau offline.", "\uE720" },
                    new[] { "Suruh Tepi", "Ketik atau ucapkan \"ingetin minum 30 menit lagi\", \"timer 5:30\", \"15% dari 240.000\", atau \"5 km ke mil\". Pengingat, timer, catatan, hitungan, dan konversi satuan jalan tanpa internet.", "\uE765" },
                    new[] { "Transkrip rapat", "Rekam panggilan tanpa bot dengan Ctrl+Alt+T. Mic jadi Kamu, suara laptop jadi Lawan bicara, lengkap dengan ringkasan dan to-do.", "\uE7C8" },
                    new[] { "Tab Bicara", "Dikte, rekam rapat, Suruh Tepi, pengingat yang menunggu, dan riwayatnya di satu tab.", "\uE8A9" },
                    new[] { "Ringkasan setelah fokus", "Selama sesi fokus, pesan biasa ditahan. Begitu selesai, island merangkum siapa saja yang mengirim pesan.", "\uE7E7" },
                    new[] { "Garis cahaya", "Progres timer, unduhan, dan cas baterai menyala di tepi island. Saat tugas hari ini habis, island ikut merayakan.", "\uE781" },
                    new[] { "Salin teks dari layar", "Pilih area mana pun, teksnya langsung tersalin. Ada di menu klik kanan, dan pintasannya bisa dipasang di Pengaturan.", "\uE8C8" },
                    new[] { "Samarkan", "Kartu screenshot punya tombol Samarkan: seret di atas data pribadi sebelum gambarnya dibagikan.", "\uE7B3" },
                    new[] { "Kirim saran", "Ide fitur atau laporan masalah bisa dikirim langsung dari Pengaturan, bagian Tentang.", "\uE939" },
                    new[] { "Tur dan Apa yang baru", "Pengguna baru dipandu sembilan langkah di bawah island, dan setiap pembaruan merangkum isinya di sini.", "\uE7C1" },
                    new[] { "Pengaturan lebih lega", "Jendelanya terbuka lebih besar, daftar di samping bisa digulir, dan ada opsi menyisakan ruang di tepi atas untuk jendela.", "\uE713" },
                    new[] { "Perbaikan kecil untuk agen", "Antigravity tidak lagi terblokir saat terhubung ke Tepi, setiap sesi agen kini bertanda Claude, Codex, atau Antigravity, dan sesi Codex atau Antigravity yang sudah diam 30 menit hilang sendiri dari daftar.", "\uE756" },
                    new[] { "Kuota semua agen", "Tab Agen kini menampilkan kuota Claude, Codex, Antigravity, dan Copilot dalam satu daftar, dengan nama AI di depan tiap baris.", "\uEC4A" },
                    new[] { "Copilot CLI", "Copilot CLI bisa dihubungkan dari Pengaturan › Agen coding: sesinya tampil di island, bertanda Copilot, dan ditutup rapi saat selesai.", "\uE756" },
                },
            },
            new Note
            {
                Version = "2.5.2",
                Items = new[]
                {
                    new[] { "Ibadah sendiri", "Tambahkan doa, kebaktian, meditasi, atau waktu ibadah lain dengan jam, hari, dan suaranya sendiri, di samping jadwal sholat.", "\uE708" },
                    new[] { "Suara pengingat", "Minum, Istirahat mata, dan Peregangan kini berbunyi, dan tiap pengingat bisa diberi suara sendiri, misalnya berkas adzan untuk waktu sholat.", "\uE767" },
                    new[] { "Pengingat yang benar-benar terbaca", "Selama pengingat tampil, notifikasi lain menunggu dan musik dikecilkan sebentar.", "\uEA8F" },
                    new[] { "Mata saat diam", "Island yang diam menampilkan mata, jam tetap bisa dipilih.", "\uE890" },
                    new[] { "Mini lebih mudah dibuka", "Cukup diamkan kursor di dekat tepi atas, tidak harus tepat di piksel teratas.", "\uE898" },
                },
            },
        };

        static Version Parse(string v)
        {
            Version r;
            return Version.TryParse(v ?? "", out r) ? r : new Version(0, 0);
        }

        // Unseen notes up to now, newest first
        public static List<Note> Since(string seen, string current)
        {
            var list = new List<Note>();
            Version cur = Parse(current), last = Parse(seen);
            foreach (var n in Notes)
            {
                var v = Parse(n.Version);
                if (v <= cur && (string.IsNullOrEmpty(seen) ? v == cur : v > last)) list.Add(n);
            }
            // A micro release brings its base release
            if (cur.Revision > 0)
            {
                var b = For(cur.Major + "." + cur.Minor + "." + cur.Build);
                if (b != null && !list.Contains(b)) list.Add(b);
            }
            return list;
        }

        public static Note For(string version)
        {
            foreach (var n in Notes) if (n.Version == version) return n;
            return null;
        }
    }

    partial class Island
    {
        // First Settings open after an update
        void OfferWhatsNew(Form owner)
        {
            string seen = settings.Get("whatsnew.seen", "");
            if (seen == AppVersion) return;
            settings.Set("whatsnew.seen", AppVersion);
            settings.Save();
            var notes = WhatsNew.Since(seen, AppVersion);
            if (notes.Count == 0) return;
            ShowWhatsNew(owner, notes);
        }

        void ShowWhatsNew(Form owner, List<WhatsNew.Note> notes)
        {
            using (var w = new WhatsNewWindow(notes)) w.ShowDialog(owner);
        }
    }

    class WhatsNewWindow : KitWindow
    {
        readonly List<WhatsNew.Note> notes;
        readonly Panel scroller = new Panel();
        readonly NoteList list = new NoteList();
        readonly KitButton done = new KitButton(), full = new KitButton();

        public WhatsNewWindow(List<WhatsNew.Note> notes)
        {
            this.notes = notes;
            list.Notes = notes;
            Text = Lang.T("Apa yang baru");
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = MaximizeBox = false;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            scroller.AutoScroll = true;
            scroller.Controls.Add(list);
            done.Text = Lang.T("Oke");
            done.Primary = true;
            done.Click += delegate { Close(); };
            full.Text = Lang.T("Catatan lengkap");
            full.AccessibleDescription = "GitHub";
            full.Click += delegate { Island.OpenUrl("https://github.com/odlaver/tepi/releases/tag/v" + notes[0].Version); };
            Controls.Add(scroller);
            Controls.Add(done);
            Controls.Add(full);
            AcceptButton = done;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Relayout();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            done.Focus();
        }

        // Heading in the Settings voice
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(KitInk.Window);
            float s = Ui;
            // Micro digit drawn small: 2.6.2.1
            string[] parts = notes[0].Version.Split('.');
            string ver = parts.Length > 3 ? string.Join(".", parts, 0, 3) : notes[0].Version;
            string tail = parts.Length > 3 ? "." + string.Join(".", parts, 3, parts.Length - 3) : "";
            string head = Lang.F("Baru di Tepi {0}", ver);
            var at = new Point((int)(26 * s), (int)(22 * s));
            using (var f = UiFont(24f))
            {
                TextRenderer.DrawText(g, head, f, at, KitInk.Text, TextFormatFlags.NoPrefix);
                if (tail.Length == 0) return;
                const TextFormatFlags tight = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
                using (var small = UiFont(14f))
                {
                    int padded = TextRenderer.MeasureText(g, head, f, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width;
                    int bare = TextRenderer.MeasureText(g, head, f, Size.Empty, tight).Width;
                    float x = at.X + (padded - bare) / 2f + bare + 1 * s;
                    float baseline = at.Y + Ascent(f);
                    TextRenderer.DrawText(g, tail, small, new Point((int)Math.Round(x), (int)Math.Round(baseline - Ascent(small))), KitInk.Sub, tight);
                }
            }
        }

        static float Ascent(Font f) { return f.Size * f.FontFamily.GetCellAscent(f.Style) / f.FontFamily.GetEmHeight(f.Style); }

        public override void Relayout()
        {
            float s = Ui;
            Func<float, int> u = v => (int)Math.Round(v * s);
            BackColor = KitInk.Window;
            Native.DarkFrame(Handle, !Ink.Light);
            // Settings page metrics: 28 margin, 520 group
            int m = u(28), w = u(520), top = u(78), btnH = u(30);
            list.Width = w;
            list.Measure(s);
            var area = Screen.FromHandle(Handle).WorkingArea;
            int room = Math.Max(u(200), area.Height - top - btnH - u(200));
            bool scrolls = list.Height > room;
            scroller.BackColor = KitInk.Window;
            Native.ThemeScroll(scroller);
            scroller.SetBounds(m, top, w + (scrolls ? SystemInformation.VerticalScrollBarWidth : 0), Math.Min(list.Height, room));
            list.Location = Point.Empty;
            foreach (var b in new[] { done, full })
            {
                b.Font = UiFont(12.5f);
                b.Size = new Size(TextRenderer.MeasureText(b.Text, b.Font).Width + u(32), btnH);
            }
            int by = scroller.Bottom + u(18);
            done.Location = new Point(scroller.Left + w - done.Width, by);
            full.Location = new Point(done.Left - u(8) - full.Width, by);
            ClientSize = new Size(scroller.Right + m, by + btnH + u(22));
            Invalidate(true);
        }

        // Rows drawn like Settings groups
        class NoteList : Control
        {
            public List<WhatsNew.Note> Notes;
            float s = 1;
            readonly List<RectangleF> groups = new List<RectangleF>();
            readonly List<KeyValuePair<float, string[]>> rows = new List<KeyValuePair<float, string[]>>();
            readonly List<KeyValuePair<float, string>> captions = new List<KeyValuePair<float, string>>();

            public NoteList()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = false;
                AccessibleRole = AccessibleRole.List;
            }

            const TextFormatFlags Wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

            float TextX { get { return 56 * s; } }
            int TextW { get { return (int)(Width - TextX - 18 * s); } }

            public void Measure(float scale)
            {
                s = scale;
                groups.Clear(); rows.Clear(); captions.Clear();
                var spoken = new System.Text.StringBuilder();
                float y = 0;
                using (var title = new Font(Ink.MenuFamily, 13.5f * s, GraphicsUnit.Pixel))
                using (var detail = new Font(Ink.MenuFamily, 12f * s, GraphicsUnit.Pixel))
                    for (int k = 0; k < Notes.Count; k++)
                    {
                        // Older versions: a caption, like Settings
                        if (k > 0)
                        {
                            y += 22 * s;
                            captions.Add(new KeyValuePair<float, string>(y, Lang.F("Tepi {0}", Notes[k].Version)));
                            y += 24 * s;
                        }
                        float top = y;
                        foreach (var it in Notes[k].Items)
                        {
                            string t = Lang.T(it[0]), d = Lang.T(it[1]);
                            float th = TextRenderer.MeasureText(t, title, new Size(TextW, int.MaxValue), Wrap).Height;
                            float dh = TextRenderer.MeasureText(d, detail, new Size(TextW, int.MaxValue), Wrap).Height;
                            rows.Add(new KeyValuePair<float, string[]>(y, new[] { t, d, it.Length > 2 ? it[2] : "", (th).ToString(System.Globalization.CultureInfo.InvariantCulture) }));
                            y += 13 * s + th + 3 * s + dh + 14 * s;
                            spoken.Append(t).Append(". ").Append(d).Append(' ');
                        }
                        groups.Add(new RectangleF(0, top, Width - 1, y - top));
                    }
                Height = (int)Math.Ceiling(y) + 2;
                AccessibleName = spoken.ToString();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(KitInk.Window);
                KitInk.Smooth(g);
                foreach (var r in groups)
                    using (var path = Ink.Round(r, 12 * s))
                    using (var b = new SolidBrush(KitInk.Group)) g.FillPath(b, path);
                using (var cap = new Font(Ink.MenuFamily, 12f * s, GraphicsUnit.Pixel))
                    foreach (var c in captions) TextRenderer.DrawText(g, c.Value, cap, new Point((int)(14 * s), (int)c.Key), KitInk.Sub, TextFormatFlags.NoPrefix);
                using (var title = new Font(Ink.MenuFamily, 13.5f * s, GraphicsUnit.Pixel))
                using (var detail = new Font(Ink.MenuFamily, 12f * s, GraphicsUnit.Pixel))
                using (var icons = new Font(Ink.IconFamily, 15f * s, GraphicsUnit.Pixel))
                using (var line = new Pen(KitInk.Line, 1f))
                    for (int i = 0; i < rows.Count; i++)
                    {
                        float y = rows[i].Key;
                        var row = rows[i].Value;
                        float th = float.Parse(row[3], System.Globalization.CultureInfo.InvariantCulture);
                        // Divider unless a group starts here
                        bool first = groups.Exists(gr => Math.Abs(gr.Y - y) < 0.5f);
                        if (!first) g.DrawLine(line, TextX, y, Width - 16 * s, y);
                        if (row[2].Length > 0)
                        {
                            var tile = new RectangleF(14 * s, y + 13 * s, 30 * s, 30 * s);
                            using (var path = Ink.Round(tile, 8 * s))
                            using (var b = new SolidBrush(KitInk.Hover)) g.FillPath(b, path);
                            KitInk.Draw(g, row[2], icons, KitInk.Text, tile, ContentAlignment.MiddleCenter);
                        }
                        TextRenderer.DrawText(g, row[0], title, new Rectangle((int)TextX, (int)(y + 13 * s), TextW, (int)th + 2), KitInk.Text, Wrap);
                        TextRenderer.DrawText(g, row[1], detail, new Rectangle((int)TextX, (int)(y + 16 * s + th), TextW, Height), KitInk.Sub, Wrap);
                    }
            }
        }
    }
}
