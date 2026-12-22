namespace Tepi
{
    // English text, pairs: Indonesian then English
    static partial class Lang
    {
        static readonly string[] enKirim =
        {
            "Kirim ke HP lewat QR", "Send to phone by QR",
            "Kirim {0} berkas ke HP lewat QR", "Send {0} files to phone by QR",
            "Kirim ke HP lewat QR (teks terlalu panjang)", "Send to phone by QR (text is too long)",
            "Kirim ke HP lewat QR (isinya kata sandi atau token)", "Send to phone by QR (holds a password or token)",
            "Klik kanan berkas di Rak. Port terbuka paling lama 5 menit, tanpa enkripsi", "Right-click a shelf file. Port open for up to 5 minutes, not encrypted",
            "Ke HP", "To phone",
            "Ke HP ({0})", "To phone ({0})",
            "Semua di Rak ({0} berkas)", "All on the shelf ({0} files)",
            "Pilih berkas untuk HP", "Choose files for the phone",

            "1 berkas", "1 file",
            "1 folder dilewati", "1 folder skipped",
            "{0} folder dilewati", "{0} folders skipped",
            "1 berkas dilewati", "1 file skipped",
            "{0} berkas dilewati", "{0} files skipped",
            "Diunduh", "Downloaded",
            "Diunduh {0}x", "Downloaded {0}x",
            "1 unduhan", "1 download",
            "{0} unduhan", "{0} downloads",
            "di Wi-Fi yang sama", "on the same Wi-Fi",
            "Halaman terbuka di HP", "Page open on the phone",
            "Sebagian belum diunduh", "Some not downloaded yet",
            "Semua sudah diunduh", "All downloaded",
            "Menyelesaikan unduhan", "Finishing downloads",
            "Kartu tertutup setelah ini", "The card closes after this",
            "QR tidak berlaku lagi", "The QR no longer works",
            "Tautan", "Link",
            "Tidak memakai jaringan", "Uses no network",
            "Belum ada HP yang tersambung", "No phone has connected yet",
            "HP harus memakai Wi-Fi yang sama dengan laptop. Wi-Fi kampus dan kantor sering memisahkan antar perangkat. Kalau begitu, nyalakan hotspot di HP, sambungkan laptop ke hotspot itu, lalu buat QR baru.",
            "The phone must use the same Wi-Fi as the laptop. Campus and office Wi-Fi often keeps devices apart. If so, turn on the phone's hotspot, connect the laptop to it, then make a new QR.",

            "Folder tidak bisa dikirim", "Folders can't be sent",
            "Jadikan ZIP dulu, lalu kirim ZIP itu", "Make a ZIP first, then send that ZIP",
            "Berkas jaringan tidak bisa dikirim", "Files on a network can't be sent",
            "Salin dulu ke laptop ini", "Copy them to this laptop first",
            "Mungkin sudah dipindah atau dihapus", "They may have been moved or deleted",
            "Terlalu banyak berkas", "Too many files",
            "Paling banyak {0} sekali kirim. Jadikan satu ZIP dulu", "At most {0} at a time. Make one ZIP first",
            "Sambungkan laptop ke Wi-Fi atau hotspot HP", "Connect the laptop to Wi-Fi or the phone's hotspot",
            "Coba lagi. Kalau tetap gagal, buka ulang Tepi", "Try again. If it still fails, restart Tepi",
            "Teks terlalu panjang untuk QR", "The text is too long for a QR",
            "Potong dulu, atau kirim sebagai berkas", "Shorten it, or send it as a file",
            "Masih ada unduhan berjalan", "A download is still running",
            "Masih ada kiriman masuk", "Files are still coming in",
            "Tunggu selesai atau tutup kartunya dulu", "Wait for it or close the card first",
            "Kirim ke HP ditutup", "Send to phone closed",
            "Jaringan laptop berganti. Buat QR baru", "The network changed. Make a new QR",

            "1 berkas dari laptop", "1 file from the laptop",
            "{0} berkas dari laptop", "{0} files from the laptop",
            "Ketuk Unduh untuk menyimpan ke HP. Halaman ini berlaku sampai pukul {0}, atau sampai kartu di laptop ditutup.",
            "Tap Download to save to this phone. This page works until {0}, or until the card on the laptop is closed.",
            "Kalau unduhan tidak mulai, buka alamat ini di browser utama HP, bukan dari dalam aplikasi lain.",
            "If a download does not start, open this address in the phone's main browser, not inside another app.",
            "Tautan ini tidak berlaku", "This link is not valid",
            "Kartu di laptop mungkin sudah ditutup. Buat QR baru di laptop, lalu pindai lagi.", "The card on the laptop may be closed. Make a new QR on the laptop, then scan again.",
            "Berkas ini tidak bisa dibaca", "This file can't be read",
            "Di laptop, berkasnya mungkin sudah dipindah, dihapus, atau sedang dipakai program lain.", "On the laptop, the file may have been moved, deleted, or be in use by another program.",
            "Permintaan ini tidak bisa dilayani", "This request can't be served",
            "Pindai lagi QR di laptop dengan kamera HP.", "Scan the QR on the laptop again with the phone camera.",
            "Kembali ke daftar", "Back to the list",
        };

        // Pages follow the phone's language, not Tepi's
        public static string In(bool english, string id)
        {
            string s;
            return english && en.TryGetValue(id, out s) ? s : id;
        }
    }
}
