using System;
using System.Collections.Generic;
using System.Drawing;

namespace Tepi
{
    // Messages: one chip per app, tap to show only that app
    partial class Island
    {
        string notifApp;
        readonly List<NotifItem> shownNotifs = new List<NotifItem>();
        readonly List<string> chipApps = new List<string>();
        const float ChipRow = 34;

        List<NotifItem> ShownNotifs()
        {
            if (notifApp == null) return notifs;
            shownNotifs.Clear();
            foreach (var n in notifs) if (n.AppName == notifApp) shownNotifs.Add(n);
            // The app's last message went: back to all
            if (shownNotifs.Count == 0) { notifApp = null; return notifs; }
            return shownNotifs;
        }

        // Apps by their newest message, at most four
        List<string> ChipApps()
        {
            chipApps.Clear();
            foreach (var n in notifs)
                if (n.AppName.Length > 0 && !chipApps.Contains(n.AppName))
                {
                    chipApps.Add(n.AppName);
                    if (chipApps.Count == 4) break;
                }
            return chipApps;
        }

        float NotifChipsH() { return ChipApps().Count >= 2 ? ChipRow : 0; }

        float DrawNotifChips(float w)
        {
            var apps = ChipApps();
            if (apps.Count < 2) { notifApp = null; return 0; }
            var f = Ink.Semi(11.5f);
            float x = PageEdge, y = PanelTop + 2, ch = 26;
            Chip(ref x, y, ch, w, f, null, Lang.T("Semua"), Color.Empty);
            foreach (var app in apps)
            {
                var item = notifs.Find(n => n.AppName == app);
                if (!Chip(ref x, y, ch, w, f, app, app, BrandInk(item))) break;
            }
            return ChipRow;
        }

        // False when it no longer fits
        bool Chip(ref float x, float y, float h, float w, Font f, string app, string label, Color brand)
        {
            float tw = Math.Min(110, p.Measure(label, f)), cw = InkEnd(label, f, 110) + (brand.IsEmpty ? 22 : 34);
            if (x + cw > w - PageEdge) return false;
            var r = new RectangleF(x, y, cw, h);
            string id = "chip" + (app ?? "*");
            bool on = notifApp == app;
            string pick = app;
            AddHit(r, id, delegate { notifApp = pick; notifScroll.Snap(0); Kick(); });
            float hk = HoverK(id), ok = StateK(id, on);
            if (ok < 0.999f && (hk > 0 || Pressed(id))) p.FillRound(r, h / 2, SoftFill(id));
            if (ok > 0.001f) p.FillRound(r, h / 2, Ink.A(p.T.FillHover, ok));
            p.StrokeRound(r, h / 2, Ink.Mix(p.T.Line, Ink.A(p.T.Text, 0.4f), ok), 1f);
            var ink = Ink.Mix(SoftInk(id), p.T.Text, ok);
            if (brand.IsEmpty) p.TextCenter(label, f, ink, x + cw / 2, y + h / 2);
            else
            {
                p.Circle(x + 15, y + h / 2, 4f, brand);
                p.Text(label, f, ink, x + 23, y + h / 2, tw + 2, StringAlignment.Near);
            }
            x += cw + 6;
            return true;
        }
    }
}
