namespace Tepi
{
    // English text, pairs: Indonesian then English
    static partial class Lang
    {
        static readonly string[] enPanduan =
        {
            "Panduan", "Guide",
            "Semua fitur Tepi dan cara memakainya", "Every Tepi feature and how to use it",
            "Cari fitur", "Search features",
            "Sehari-hari", "Everyday",
            "Di dalam panel", "Inside the panel",
            "Alat dan layar", "Tools and screen",
            "Desktop", "Desktop",
            "Tepi", "Tepi",
            "Tidak ada fitur yang cocok dengan \"{0}\"", "No feature matches \"{0}\"",
            "Lihat semua fitur", "See every feature",
            "Kirim saran", "Send feedback",
            "Tampilkan {0} lagi", "Show {0} more",
            "{0} fitur cocok", "{0} features match",
            "Cara memakai", "How to use it",
            "Tunjukkan", "Show me",
            "Atur", "Set up",
            "Mati", "Off",
            "Fitur ini mati.", "This is off.",
            "Island sedang mati, jadi fitur ini belum terlihat.", "The island is off, so this is not visible yet.",
            "Dock sedang mati, jadi fitur ini belum terlihat.", "The Dock is off, so this is not visible yet.",
            "Fitur ini bekerja saat Dock mengganti taskbar Windows.", "This works while the Dock replaces the Windows taskbar.",
            "Bar atas sedang mati, jadi fitur ini belum terlihat.", "The Top bar is off, so this is not visible yet.",
            "Kota belum dipilih.", "No city is chosen yet.",
            "Belum ada akun yang tersambung.", "No account is connected yet.",
            "Belum ada HP yang tersambung.", "No phone is linked yet.",
            "Belum ada agen yang tersambung.", "No agent is connected yet.",
            "Layanan AI belum siap.", "The AI service is not ready yet.",
            "Shortcut-nya belum dipasang.", "Its shortcut is not set yet.",
            "Batas cabut charger belum dipilih.", "The unplug limit is not set yet.",
            "Shortcut-nya dipakai aplikasi lain. Pasang yang baru.", "Another app uses this shortcut. Set a new one.",
            "shortcut {0} (belum dipasang)", "the {0} shortcut (not set yet)",
            "Tur singkat", "Short tour",
            "Tur lengkap", "Full tour",
            "{0} bab, bisa berhenti kapan saja", "{0} chapters, stop at any time",
            "Bab tur", "Tour chapters",
            "Tur singkat, tur lengkap, dan bab per bagian", "Short tour, full tour, and a chapter for each part",
            "{0} langkah", "{0} steps",
            "Lanjut dari langkah {0}", "Continue from step {0}",
            "Selesai", "Done",
            "Mulai tur bagian ini", "Start the tour of this part",
            "Ada {0} bab lagi untuk bagian lain Tepi. Bisa dilihat sekarang atau nanti.", "There are {0} more chapters for the other parts of Tepi. You can watch them now or later.",
            "Ada 1 bab lagi untuk bagian lain Tepi. Bisa dilihat sekarang atau nanti.", "There is 1 more chapter for another part of Tepi. You can watch it now or later.",
            "Bab ini selesai", "Chapter finished",
            "Bab berikutnya: {0}.", "Next chapter: {0}.",
            "Lanjut", "Next",
            "Cukup dulu", "Stop here",
            "Bab berhenti di sini. Lanjutkan dari Bantuan kapan saja.", "The chapter stops here. Continue it from Help at any time.",
            "Bagian ini sedang mati. Gambarnya menunjukkan tampilannya kalau dinyalakan.", "This part is off. The picture shows how it looks when it is on.",
            "Ini contoh. Tidak ada yang disimpan.", "This is a sample. Nothing is saved.",
            "Jelaskan halaman ini", "Explain this page",
            "Semua halaman", "All pages",
            "Dari halaman pertama sampai terakhir", "From the first page to the last",
            "Kalau dibiarkan", "If you leave it",
            "Halaman berikutnya: {0}.", "Next page: {0}.",
            "Halaman ini selesai", "Page finished",
            "Coba sekarang", "Try now",
            "Urungkan", "Undo",
            "Biarkan", "Keep it",
            "Arahkan kursor ke island.", "Move the pointer to the island.",
            "Klik island.", "Click the island.",
            "Tekan {0}. Tekan lagi untuk memunculkannya.", "Press {0}. Press it again to bring the island back.",
            "Sembunyikan island dari menu klik kanan.", "Hide the island from the right-click menu.",
            "Saat musik diputar, judul dan liriknya tampil di sini.", "While music plays, its title and lyrics show here.",
            "Saat musik diputar, judulnya tampil di sini.", "While music plays, its title shows here.",
            "Contoh", "Sample",
            "Aplikasi contoh", "Sample app",
            "Headset contoh", "Sample headset",
            "Flashdisk contoh", "Sample USB drive",
            "Kelas contoh", "Sample class",
            "Tugas contoh", "Sample task",
            "Rapat contoh", "Sample call",
            "Foto contoh.png", "Sample photo.png",
            "contoh.zip", "sample.zip",
            "Hujan sekitar 30 menit lagi", "Rain in about 30 minutes",
            "3 pesan selama fokus", "3 messages while you focused",
            "Agen contoh", "Sample agent",
            "Halo, ini contoh naskah. Naskah bergerak pelan supaya mudah dibaca.", "Hello, this is a sample script. It moves slowly so it is easy to read.",
            "Besok kita mulai jam 9, ya", "We start at 9 tomorrow",
            "ingetin angkat jemuran jam 4 sore", "remind me to bring in the laundry at 4 pm",
            "timer 10 menit", "timer 10 minutes",
            "Tepi, dock di kiri", "Tepi, dock on the left",
            "Panduan dan tur", "Guide and tours",
            "Yang mendekati", "Close matches",
        };

        static bool panduanLoaded;

        // Adds only missing pairs, once
        public static void LoadPanduan()
        {
            if (panduanLoaded) return;
            panduanLoaded = true;
            for (int i = 0; i + 1 < enPanduan.Length; i += 2)
                if (!en.ContainsKey(enPanduan[i])) en[enPanduan[i]] = enPanduan[i + 1];
        }

        // Script text: pack, then English column
        public static string Dua(string id, string english)
        {
            string s = pack != null ? Pack(id) : null;
            return s ?? (English ? english : id);
        }
    }
}
