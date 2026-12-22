using System.Drawing;
using System.Drawing.Drawing2D;

namespace Tepi
{
    partial class Island
    {
        sealed partial class DockWindow
        {
            // Under the bar; the outline moves, the glass window stays
            readonly GlassBed bed;
            bool onGlass;

            void ReadyBed()
            {
                onGlass = bed.Ready(Glass, new Rectangle(WindowOrigin(), new Size(cw, ch)), isle.PaneLook, scale, isle.HideFromCapture);
            }

            // Outline for this frame, committed with the content
            void SetBed()
            {
                if (!onGlass) return;
                const float b = GlassBed.Beyond;
                if (Tucked) bed.Clear();
                else if (Full) bed.Round(V2R(new RectangleF(-b, barTop, AlongDip + b * 2, BarH + Edge + b)), 0, WindowOrigin(), 1);
                else bed.Round(V2R(centerPill), Radius, WindowOrigin(), 1);
                GlassHost.Push();
            }

            // Clear hole over the glass, still clickable
            void HoldGlass(GraphicsPath path)
            {
                var was = g.CompositingMode;
                g.CompositingMode = CompositingMode.SourceCopy;
                g.FillPath(p.B(GlassHold), path);
                g.CompositingMode = was;
            }

            // Capture setting or screen sharing changed
            public void Guard()
            {
                if (!IsHandleCreated || closing) return;
                CaptureGuard.Exclude(Handle, isle.HideFromCapture);
                if (card != null) card.Guard();
                if (sheet != null) sheet.Guard();
                Render();
            }
        }
    }
}
