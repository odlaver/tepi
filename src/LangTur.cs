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
            "Buka Pengaturan", "Open Settings",
            "Musik dan lirik", "Music and lyrics",
            "Pesan dan Senyap", "Messages and Quiet",
            "Dikte dan Suruh Tepi", "Dictation and Ask Tepi",
            "Agen coding", "Coding agents",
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
            "Bab ini memakai Dock, dan Dock sedang mati.", "This chapter uses the Dock, which is off.",
            "Tombol putar, lompat, dan daftar pemutar ada di tab Musik.", "Play, skip, and the player list are in the Music tab.",
            "Lirik juga bisa tampil di jendela sendiri.", "Lyrics can also show in their own window.",
            "Pesan dikelompokkan per pengirim di tab Pesan.", "The Messages tab groups messages by sender.",
            "Senyap menahan pesan biasa. Izin, tenggat, sholat, dan timer tetap tampil.", "Quiet holds ordinary messages. Approvals, deadlines, prayer times, and timers still show.",
            "Lepas di sini untuk mengubah format berkasnya.", "Drop here to change the file's format.",
            "Berkas yang dititipkan ada di tab Rak. Seret keluar untuk memakainya.", "Parked files are in the Shelf tab. Drag one out to use it.",
            "Tahan {0}, bicara, lalu lepas. Teksnya ditempel di aplikasi yang aktif.", "Hold {0}, speak, then release. The text is pasted into the active app.",
            "Suruh Tepi menerima perintah seperti \"timer 25 menit\".", "Ask Tepi takes commands such as \"timer 25 minutes\".",
            "Dikte membutuhkan layanan atau model. Statusnya ada di halaman ini.", "Dictation needs a service or a model. Its status is on this page.",
            "Agen yang sedang bekerja tampil di tab Agen.", "Agents at work show in the Agents tab.",
            "Izin yang diminta agen dijawab di island.", "Approvals an agent asks for are answered on the island.",
            "Agen disambungkan dari halaman Agen di Pengaturan.", "Agents are connected from the Agents page in Settings.",
            "Contoh kartu izin dengan tombol Tolak dan Izinkan", "Sample approval card with Deny and Allow buttons",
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
