using System.Drawing;

namespace Tepi
{
    partial class Island
    {
        sealed partial class DockWindow
        {
            // Pointer in DIPs, for rim light
            PointF glowAt;

            // Shadow depth from backdrop brightness
            float DockShade()
            {
                if (plate == null || !Glass || !isle.LiquidOn || plate.Lum < 0) return 1;
                return GlassShadow(plate.Lum);
            }

            void DockGlow(System.Drawing.Drawing2D.GraphicsPath path)
            {
                if (LiquidLook.CursorOn && isle.LiquidOn) LiquidLook.CursorGlow(g, path, glowAt, 70, Ink.Light);
            }
        }
    }
}
