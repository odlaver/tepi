using System;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    // Line naming options a switch hides
    sealed class KitTurunan : KitRow
    {
        // Hidden row titles, shown language
        public string[] Names;
        public string Line = "";

        public void Fit(int width, float s)
        {
            using (var f = new Font(Ink.MenuFamily, 12f * s, GraphicsUnit.Pixel))
            {
                int h = TextRenderer.MeasureText(Line, f, new Size(width - (int)(72 * s), int.MaxValue), Wrap).Height;
                Height = Math.Max((int)(40 * s), h + (int)(18 * s));
            }
            AccessibleName = Line;
            AccessibleRole = AccessibleRole.StaticText;
        }

        const TextFormatFlags Wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;

        protected override void OnPaint(PaintEventArgs e)
        {
            var w = FindForm() as KitWindow;
            float s = w != null ? w.Ui : 1;
            using (var f = new Font(Ink.MenuFamily, 12f * s, GraphicsUnit.Pixel))
            {
                var box = new Rectangle((int)(56 * s), 0, Width - (int)(72 * s), Height);
                int h = TextRenderer.MeasureText(e.Graphics, Line, f, new Size(box.Width, int.MaxValue), Wrap).Height;
                box.Y = (Height - h) / 2;
                box.Height = h;
                TextRenderer.DrawText(e.Graphics, Line, f, box, KitInk.Sub, Wrap);
            }
        }
    }

    partial class Island
    {
        partial class PrefsWindow
        {
            // Indonesian titles of the hidden rows
            KitTurunan Turunan(params string[] titles)
            {
                Lang.LoadJelas();
                var names = Array.ConvertAll(titles, t => Lang.T(t));
                string list = string.Join(", ", names);
                var row = new KitTurunan
                {
                    Names = names,
                    Line = names.Length == 1 ? Lang.F("1 pilihan lagi setelah ini nyala: {0}", list) : Lang.F("{0} pilihan lagi setelah ini nyala: {1}", names.Length, list)
                };
                row.Fit(rowW, Ui);
                return row;
            }
        }
    }
}
