using System.Windows.Forms;

namespace Tepi
{
    // Drag rest over an app raises it
    partial class Island
    {
        partial class DockWindow
        {
            const int HoldMs = 600;
            // Exists only during a drag
            Timer holdTimer;
            string holdId;

            void AimHold(string id, DockApp app)
            {
                if (id == holdId) return;
                holdId = id;
                if (holdTimer != null) holdTimer.Stop();
                if (app == null || !app.Running) return;
                if (holdTimer == null)
                {
                    holdTimer = new Timer { Interval = HoldMs };
                    holdTimer.Tick += delegate { HoldDone(); };
                }
                holdTimer.Start();
            }

            void HoldDone()
            {
                if (holdTimer != null) holdTimer.Stop();
                var app = AppById(holdId);
                if (app == null || !app.Running || closing) return;
                var w = DockApp.Recent(WinsHere(app));
                if (w != null && GetForegroundWindow() != w.H) ShellApp.Activate(w.H);
            }

            void EndHold()
            {
                holdId = null;
                if (holdTimer == null) return;
                holdTimer.Dispose();
                holdTimer = null;
            }
        }
    }
}
