using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace Tepi
{
    // Text size, weight and contrast
    static class TextLook
    {
        public static float Size = 1f;
        public static bool Bold, Strong;

        public static byte SubAlpha { get { return (byte)(Strong ? 224 : 189); } }
        public static byte FaintAlpha { get { return (byte)(Strong ? 148 : 117); } }
        // Least contrast on plain and glass
        public static double Need { get { return Strong ? 9 : 4.6; } }
        public static double GlassNeed { get { return Strong ? 7 : 4.6; } }

        public static void Read(Settings s)
        {
            string size = s.Get("text.size", "biasa");
            Size = size == "terbesar" ? 1.15f : size == "besar" ? 1.08f : 1f;
            Bold = s.Get("text.weight", "biasa") == "tebal";
            Strong = s.Get("text.contrast", "biasa") == "tinggi";
        }

        // Pulled toward text until readable
        public static Color Lift(Color c, Color text, Color bg, Color fill, double need)
        {
            bg = Color.FromArgb(255, bg.R, bg.G, bg.B);
            text = Color.FromArgb(255, text.R, text.G, text.B);
            var module = Ink.Over(fill, bg);
            for (int i = 0; i < 10; i++)
            {
                var t = Ink.Mix(c, text, i / 10f);
                if (AppTint.Ratio(Ink.Over(t, bg), bg) >= need && AppTint.Ratio(Ink.Over(t, module), module) >= need) return t;
            }
            return text;
        }
    }

    partial class Island
    {
        // Every window redraws with the new text
        void ApplyText()
        {
            TextLook.Read(settings);
            MenuLook.Refont();
            Ink.Apply(Ink.Light);
            if (chatWin != null && !chatWin.IsDisposed) chatWin.Rescale();
            if (dockWin != null) dockWin.Changed();
            if (lyricWin != null && !lyricWin.IsDisposed) lyricWin.Changed();
            Repaint();
        }

        partial class PrefsWindow
        {
            void TextRows(Action<string> cap, Action<KitRow> add)
            {
                cap(Lang.T("Teks"));
                string size = settings.Get("text.size", "biasa");
                add(Row(Lang.T("Ukuran teks"), Lang.T("Island, Dock, dan jendela Tepi"),
                    Seg(new[] { Lang.T("Biasa"), Lang.T("Besar"), Lang.T("Terbesar") }, size == "terbesar" ? 2 : size == "besar" ? 1 : 0,
                        i => SetText("text.size", i == 2 ? "terbesar" : i == 1 ? "besar" : "biasa"))));
                add(Row(Lang.T("Ketebalan teks"), null,
                    Seg(new[] { Lang.T("Biasa"), Lang.T("Lebih tebal") }, settings.Get("text.weight", "biasa") == "tebal" ? 1 : 0,
                        i => SetText("text.weight", i == 1 ? "tebal" : "biasa"))));
                add(Row(Lang.T("Kontras teks"), Lang.T("Teks abu-abu lebih tegas, kaca di belakangnya lebih pekat"),
                    Seg(new[] { Lang.T("Biasa"), Lang.T("Lebih jelas") }, settings.Get("text.contrast", "biasa") == "tinggi" ? 1 : 0,
                        i => SetText("text.contrast", i == 1 ? "tinggi" : "biasa"))));
            }

            void SetText(string key, string value)
            {
                island.SetChoice(key, value);
                BeginInvoke(new Action(Rescale));
            }

            // Island and Dock density
            void DensityRows(Action<KitRow> add, bool glass)
            {
                string off = glass ? null : Lang.T("Dipakai saat Gaya kaca Cair atau Buram");
                var isle = Slider(0, 100, 5, LiquidLook.Island, v => v + "%", v => island.SetChoice("glass.island", v.ToString(CultureInfo.InvariantCulture)));
                var dock = Slider(0, 100, 5, LiquidLook.Dock, v => v + "%", v => island.SetChoice("glass.dock", v.ToString(CultureInfo.InvariantCulture)));
                isle.Enabled = dock.Enabled = glass;
                add(Row(Lang.T("Kepekatan island"), off ?? Lang.T("Makin kecil makin tembus, teks tetap terbaca"), isle));
                add(Row(Lang.T("Kepekatan Dock"), off ?? Lang.T("Dipakai juga oleh Bar atas"), dock));
            }
        }
    }

    static partial class Lang
    {
        static readonly string[] enTeks =
        {
            "Ukuran teks", "Text size",
            "Island, Dock, dan jendela Tepi", "Island, Dock, and Tepi windows",
            "Biasa", "Normal",
            "Terbesar", "Largest",
            "Ketebalan teks", "Text weight",
            "Lebih tebal", "Bolder",
            "Kontras teks", "Text contrast",
            "Lebih jelas", "Higher",
            "Teks abu-abu lebih tegas, kaca di belakangnya lebih pekat", "Stronger grey text on denser glass",
            "Kepekatan island", "Island density",
            "Kepekatan Dock", "Dock density",
            "Makin kecil makin tembus, teks tetap terbaca", "Lower lets more through, text stays readable",
            "Dipakai juga oleh Bar atas", "Also used by the Top bar",
            "Dipakai saat Gaya kaca Cair atau Buram", "Used when Glass style is Liquid or Frosted",
        };
    }
}
