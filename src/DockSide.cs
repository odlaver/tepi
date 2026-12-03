using System.Drawing;

namespace Tepi
{
    // Dock on the left or right edge: laid out as if at the bottom, then turned on its side
    partial class Island
    {
        partial class DockWindow
        {
            // bottom, left, right; a side dock has no room for tray and clock, so it needs them elsewhere
            internal string Pos
            {
                get
                {
                    string p = S.Get("dockbar.pos", "bottom");
                    if (p != "left" && p != "right") return "bottom";
                    return Replacing && !isle.TopBarOn ? "bottom" : p;
                }
            }

            bool Vertical { get { return Pos != "bottom"; } }

            const float SideLabelRoom = 200;

            // Along the bar and across it, in DIPs
            float AlongDip { get { return (Vertical ? ch : cw) / scale; } }
            float AcrossDip { get { return (Vertical ? cw : ch) / scale; } }

            // Layout space to the canvas
            RectangleF V2R(RectangleF v)
            {
                if (!Vertical || v.IsEmpty) return v;
                float a = cw / scale;
                return Pos == "left" ? new RectangleF(a - v.Bottom, v.X, v.Height, v.Width) : new RectangleF(v.Y, v.X, v.Height, v.Width);
            }

            PointF P2R(PointF v)
            {
                if (!Vertical) return v;
                float a = cw / scale;
                return Pos == "left" ? new PointF(a - v.Y, v.X) : new PointF(v.Y, v.X);
            }

            // Canvas to layout space, for the pointer
            PointF R2V(PointF r)
            {
                if (!Vertical) return r;
                float a = cw / scale;
                return Pos == "left" ? new PointF(r.Y, a - r.X) : new PointF(r.Y, r.X);
            }
        }
    }
}
