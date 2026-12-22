namespace Tepi
{
    // Stage texts: Indonesian, then English
    static partial class Lang
    {
        static readonly string[] enPanggung =
        {
            "Bagian ini sedang mati. Gambarnya menunjukkan tampilannya kalau dinyalakan.", "This part is off. The picture shows how it looks when it is on.",
            "Ini contoh. Tidak ada yang disimpan.", "This is a sample. Nothing is saved.",
            "Baris ini tampil setelah {0} dinyalakan.", "This row appears once {0} is turned on.",
            "Atur", "Set up",
            "Gambar contoh: {0}", "Sample picture: {0}",
            "Aplikasi contoh", "Sample app",
            "Headset contoh", "Sample headset",
            "Wi-Fi contoh", "Sample Wi-Fi",
            "Flashdisk contoh", "Sample USB drive",
            "Kelas contoh", "Sample class",
            "Praktikum contoh", "Sample lab",
            "Ruang 2", "Room 2",
            "Tugas contoh", "Sample task",
            "Laporan contoh", "Sample report",
            "Laporan contoh.pdf", "Sample report.pdf",
            "Rapat contoh", "Sample call",
            "Foto contoh.png", "Sample photo.png",
            "contoh.zip", "sample.zip",
            "HP contoh", "Sample phone",
            "3 pesan selama fokus", "3 messages while you focused",
            "Agen contoh", "Sample agent",
            "Proyek contoh", "Sample project",
            "contoh", "sample",
            "Contoh kalimat", "Sample sentence",
            "Catatannya sudah kukirim", "I sent you the notes",
            "Alamat contoh, Jalan Mawar 10", "Sample address, 10 Rose Street",
            "Baca berkas", "Read the files",
            "Susun halaman", "Lay out the page",
            "Tulis isi", "Write the text",
            "Atur warna", "Set the colors",
            "Uji di HP", "Test on a phone",
            "Perbaiki galat", "Fix the errors",
            "Tulis ringkasan", "Write a summary",
            "Semua tes lulus", "All tests passed",
            "Halaman depan selesai", "The front page is done",
            "catatan.txt", "notes.txt",
            "Jadwal minggu ini", "This week's schedule",
            "Rapat contoh jam 8", "Sample call at 8",
            "Rapat contoh jam 9", "Sample call at 9",
            "Hari ini pun berjalan pelan", "Walking slowly today, too",
            "Halo, ini contoh naskah. Naskah bergerak pelan supaya mudah dibaca.", "Hello, this is a sample script. It moves slowly so it is easy to read.",
            "timer 10 menit", "timer 10 minutes",
            "ingetin angkat jemuran jam 4 sore", "remind me to bring in the laundry at 4 pm",
            "Angkat jemuran", "Bring in the laundry",
            "Tepi, dock di kiri", "Tepi, dock on the left",
            "Dock pindah ke kiri", "Dock moved to the left",
            "Kenapa langit biru?", "Why is the sky blue?",
            "Cahaya biru paling banyak dihamburkan udara, jadi langit tampak biru dari semua arah.", "Air scatters blue light the most, so the sky looks blue from every side.",
            "Oke, catatannya kukirim", "OK, I will send the notes",
            "Aku siapkan ruangannya", "I will prepare the room",
            "Ringkasan rapat", "Summary",
            "Daftar tugas", "To-do list",
            "Kirim catatan", "Send the notes",
            "Siapkan ruangan", "Prepare the room",
            "Grup contoh", "Sample group",
            "Folder contoh", "Sample folder",
            "Catatan", "Notes",
            "Wisuda", "Graduation",
            "UTS", "Midterm",
            "Kode contoh dari tur Tepi", "Sample code from the Tepi tour",
        };

        static bool panggungLoaded;

        // Merged when a step plays
        public static void LoadPanggung()
        {
            if (panggungLoaded) return;
            panggungLoaded = true;
            Merge(enPanggung);
        }
    }
}
