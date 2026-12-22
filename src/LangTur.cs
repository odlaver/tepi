namespace Tepi
{
    // English text, pairs: Indonesian then English
    static partial class Lang
    {
        static readonly string[] enTur =
        {
            "Berhasil", "Done",
            "Bukakan", "Open it",
            "Coba ini", "Try it",
            "Keduanya", "Both",
            "Buka Mulai cepat", "Open Quick setup",
            "Pilih Profil", "Choose a profile",
            "Ini island", "This is the island",
            "Bentuk hitam di tepi layar ini membesar saat ada lagu, pesan, atau unduhan.", "This black shape at the screen edge grows when there is a song, a message, or a download.",
            "Bentuk di tepi layar ini membesar saat ada lagu, pesan, atau unduhan.", "This shape at the screen edge grows when there is a song, a message, or a download.",
            "Saat tidak dipakai ia mengecil jadi garis tipis.", "When not in use it shrinks to a thin line.",
            "Buka panelnya", "Open the panel",
            "Arahkan kursor ke island.", "Move the pointer to the island.",
            "Klik island.", "Click the island.",
            "Klik ikon di bagian atas panel, atau putar roda mouse di panel.", "Click an icon at the top of the panel, or turn the mouse wheel over it.",
            "Lagu dan lirik", "Songs and lyrics",
            "Saat musik diputar, judul dan liriknya tampil di sini.", "While music plays, its title and lyrics show here.",
            "Saat musik diputar, judulnya tampil di sini.", "While music plays, its title shows here.",
            "Contoh lagu", "Sample song",
            "Baris ini sedang dinyanyikan", "This line is being sung",
            "Baris berikutnya menyusul", "The next line follows",
            "Lirik mengikuti lagunya", "Lyrics follow the song",
            "Lalu mulai lagi dari atas", "Then it starts from the top",
            "Pesan masuk", "Incoming messages",
            "Pesan baru tampil sebentar, lalu tersimpan di tab Pesan.", "A new message shows briefly, then stays in the Messages tab.",
            "Contoh", "Sample",
            "Besok kita mulai jam 9, ya", "We start at 9 tomorrow",
            "Ini contoh, bukan pesan sungguhan.", "This is a sample, not a real message.",
            "Ini contoh, bukan lagu sungguhan.", "This is a sample, not a real song.",
            "Titip berkas", "Park a file",
            "Seret berkas ke island dan lepas di sini. Ambil lagi kapan saja dari tab Rak.", "Drag a file to the island and drop it here. Take it back any time from the Shelf tab.",
            "Tekan {0}. Tekan lagi untuk memunculkannya.", "Press {0}. Press it again to bring the island back.",
            "Sembunyikan island dari menu klik kanan.", "Hide the island from the right-click menu.",
            "Island sedang tersembunyi.", "The island is hidden.",
            "Klik kanan island untuk membuka menunya.", "Right-click the island to open its menu.",
            "Pilih yang ditampilkan", "Choose what to show",
            "Island menampilkan lagu dan pesan. Dock berisi aplikasi dan widget.", "The island shows songs and messages. The Dock holds apps and widgets.",
            "Ini Dock", "This is the Dock",
            "Aplikasimu ada di sini. Klik ikon untuk membukanya.", "Your apps are here. Click an icon to open one.",
            "Aplikasi yang terbuka", "Open apps",
            "Titik di bawah ikon berarti aplikasinya terbuka. Arahkan kursor untuk melihat jendelanya.", "A dot under an icon means the app is open. Point at it to see its windows.",
            "Sematkan aplikasi", "Pin an app",
            "Klik kanan ikon, lalu pilih Sematkan di Dock.", "Right-click an icon, then choose Keep in Dock.",
            "Jam, cuaca, dan musik ada di samping ikon. Klik untuk membukanya.", "Time, weather, and music sit beside the icons. Click one to open it.",
            "Pesan tampil sebagai kartu di atas Dock.", "Messages show as a card above the Dock.",
            "Atur Dock", "Change the Dock",
            "Klik kanan bagian kosong Dock, lalu Pengaturan Dock.", "Right-click an empty part of the Dock, then Dock settings.",
            "Island dan Dock sedang mati. Nyalakan Dock untuk memulai tur.", "The island and the Dock are off. Turn on the Dock to start the tour.",
        };

        static bool turLoaded;

        // Merged when the tour first needs it
        public static void LoadTur()
        {
            if (turLoaded) return;
            turLoaded = true;
            Merge(enTur);
        }
    }
}
