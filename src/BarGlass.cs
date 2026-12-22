using System.Drawing;

namespace Tepi
{
    partial class Island
    {
        sealed partial class TopBar
        {
            // Under the bar; the outline slides with it
            readonly GlassBed bed;
            bool onGlass;

            // True when glass came or went
            bool ReadyBed()
            {
                bool was = onGlass;
                var box = new Rectangle(mon.Left, DockWindow.Dry ? -30000 : Top0, cw, ch);
                onGlass = bed.Ready(isle.GlassOn, box, isle.PaneLook, scale, isle.HideFromCapture);
                return onGlass != was;
            }

            // Three sides lie past the screen: only the bottom shows
            void SetBed(int top)
            {
                if (!onGlass) return;
                const float b = GlassBed.Beyond;
                if (slide <= 0) bed.Clear();
                else bed.Round(new RectangleF(-b, -b, cw / scale + b * 2, ch / scale + b), 0, new PointF(mon.Left, DockWindow.Dry ? -30000 : top), 1);
                GlassHost.Push();
            }

            // Capture setting or screen sharing changed
            public void Guard()
            {
                if (!IsHandleCreated || closing) return;
                CaptureGuard.Exclude(Handle, isle.HideFromCapture);
                Render();
            }
        }
    }
}
