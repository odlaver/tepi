namespace Tepi
{
    // English text, pairs: Indonesian then English
    static partial class Lang
    {
        static readonly string[] enJelas =
        {
            "{0} sekarang {1}.", "{0} is now {1}.",
            "Penjelasan halaman {0} dijeda.", "The explanation of {0} is paused.",
            "Lanjut dari {0}", "Continue from {0}",
            "1 pilihan lagi setelah ini nyala: {0}", "1 more option once this is on: {0}",
            "{0} pilihan lagi setelah ini nyala: {1}", "{0} more options once this is on: {1}",
            "Kembalikan halaman ini", "Restore this page",
            "Pilihan di halaman ini kembali ke default. Bisa diurungkan.", "The options on this page go back to default. You can undo it.",
            "Halaman dikembalikan ke default", "Page restored to default",
        };

        static bool jelasLoaded;

        // Adds only missing pairs, once
        public static void LoadJelas()
        {
            if (jelasLoaded) return;
            jelasLoaded = true;
            for (int i = 0; i + 1 < enJelas.Length; i += 2)
                if (!en.ContainsKey(enJelas[i])) en[enJelas[i]] = enJelas[i + 1];
        }
    }
}
