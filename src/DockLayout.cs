using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Tepi
{
    partial class Island
    {
        sealed partial class DockWindow
        {
            // One spot in the centre capsule: a system button, a divider, or an app
            sealed class Slot
            {
                public string Id = "";
                public DockApp App;
                public bool Sep;
                public RectangleF Icon, Hit, Rest;
                public float Grow = 1, Show = 1;
            }

            // Sizes in DIPs
            float IconRest
            {
                get { return isle.DockIconPx(); }
            }

            float Mag
            {
                get
                {
                    if (!S.GetBool("dockbar.magnify", true) || Anim.Reduced) return 1f;
                    return Math.Max(1f, Math.Min(2f, S.GetInt("dockbar.mag", 150) / 100f));
                }
            }

            // Fixed: icons float, bar keeps width
            bool MagFixed { get { return S.Get("dockbar.magmode", "tetap") != "geser"; } }

            const float PadTop = 8, PadBottom = 8, GapX = 8, PadX = 12, Side = 8, Hop = 18, HopSecs = 0.42f;
            float BarH { get { return IconRest + PadTop + PadBottom; } }
            // Every tile and hover plate shares this size and centre line
            const float GlyphK = 0.62f;
            float PlateH { get { return IconRest * 0.86f; } }
            float PlateR { get { return PlateH * 0.3f; } }
            float PlateCy(RectangleF pill) { return pill.Y + PadTop + IconRest / 2; }
            // Plate's inset in its slot
            float PlateIn { get { return iconSize * 0.07f; } }
            // Shrunk icons stay on the centre line
            float Slack { get { return (IconRest - iconSize) / 2; } }
            // Open mark: between plate and edge
            float MarkUp { get { return (PadBottom + Slack + PlateIn) / 2; } }
            float Edge { get { return Full ? 0 : 6; } }
            // Room above the bar: magnified icons, their names, a bounce
            float Lift { get { return IconRest * (Mag - 1) + Hop + 40; } }
            float Radius { get { return Full ? 0 : Math.Min(BarH / 2, 18f); } }

            readonly List<Slot> slots = new List<Slot>();
            readonly Dictionary<string, Spring> sysGrow = new Dictionary<string, Spring>();
            // Widget presence: 0 gone, 1 full width
            readonly Dictionary<string, Spring> widgetShow = new Dictionary<string, Spring>();
            bool widgetsPrimed;
            float leftPresence = 1;
            // The capsule, and the widget and tray spans inside it
            RectangleF leftPill, centerPill, rightPill;
            float sepA = float.NaN, sepB = float.NaN;
            int widgetCap = int.MaxValue;
            float barTop, barBottom, fit = 1, iconSize = 42;
            // Pointer in canvas DIPs while over the dock
            float mouseX = -10000, mouseY = -10000;
            bool inside;

            Point WindowOrigin()
            {
                int dry = Dry ? 40000 : 0;
                if (Pos == "left") return new Point(area.Left - dry, area.Top);
                if (Pos == "right") return new Point(area.Right - cw - dry, area.Top);
                return new Point(Span.Left - dry, area.Bottom - ch);
            }

            void Place()
            {
                if (closing) return;
                // A side dock keeps room for names beside the icons
                int deep = (int)Math.Ceiling((Lift + BarH + Edge + (Vertical ? SideLabelRoom : 0)) * scale);
                int wantW = Vertical ? deep : Math.Max(64, Span.Width) & ~1;
                int wantH = Vertical ? Math.Max(64, area.Height) & ~1 : deep;
                if (wantW != cw || wantH != ch) MakeCanvas(wantW, wantH);
                if (tray != null) tray.SetArea(TrayArea());
            }

            void MakeCanvas(int w, int h)
            {
                FreeCanvas();
                cw = w;
                ch = h;
                surface = new DibCanvas(w, h);
                canvas = surface.Wrap();
                g = Graphics.FromImage(canvas);
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                p.G = g;
            }

            void FreeCanvas()
            {
                if (g == null) return;
                g.Dispose();
                canvas.Dispose();
                surface.Dispose();
                g = null;
            }

            // Screen spot of the tray corner, for apps placing flyouts
            Rectangle TrayArea()
            {
                var o = WindowOrigin();
                var r = rightPill.IsEmpty ? new RectangleF(cw / scale - 200, barTop, 200, BarH) : rightPill;
                return new Rectangle(o.X + (int)(r.X * scale), o.Y + (int)(r.Y * scale), (int)(r.Width * scale), (int)(r.Height * scale));
            }

            Rectangle ToScreen(RectangleF r)
            {
                r = V2R(r);
                var o = WindowOrigin();
                return Rectangle.FromLTRB(o.X + (int)Math.Floor(r.Left * scale), o.Y + (int)Math.Floor(r.Top * scale), o.X + (int)Math.Ceiling(r.Right * scale), o.Y + (int)Math.Ceiling(r.Bottom * scale));
            }

            Rectangle IconScreenRect(DockApp app)
            {
                foreach (var s in slots) if (s.App == app) return ToScreen(s.Icon);
                return Rectangle.Empty;
            }

            Spring SysSpring(string id)
            {
                Spring s;
                if (!sysGrow.TryGetValue(id, out s))
                {
                    s = new Spring(1, 1, 1, 0.0005f);
                    Tune(s, 900, 0.82f);
                    sysGrow[id] = s;
                }
                return s;
            }

            // Centre content: Start and search when replacing, then the apps
            void CenterSlots()
            {
                ReadMark();
                slots.Clear();
                if (Replacing)
                {
                    slots.Add(new Slot { Id = "start" });
                    if (S.GetBool("dockbar.search", true)) slots.Add(new Slot { Id = "search" });
                    if (S.GetBool("dockbar.taskview", false)) slots.Add(new Slot { Id = "taskview" });
                    if (apps.Count > 0) slots.Add(new Slot { Id = "sep", Sep = true });
                }
                foreach (var a in apps) slots.Add(new Slot { Id = "app:" + a.Key, App = a, Show = Ease.Clamp01(a.Show.Value) });
                AddPinSep();
                // Groups sit right after the apps
                int groups = isle.DockGroups().Count;
                for (int gi = 0; gi < groups; gi++) slots.Add(new Slot { Id = "grp:" + gi });
                // Rak closes the row, like a stack beside the apps
                bool shelf = S.GetBool("dockbar.shelf", true) && !isle.islandOff;
                int stacks = isle.DockStacks().Count;
                if (shelf || stacks > 0 || DownloadsTile || TrashTile)
                {
                    if (slots.Count > 0) slots.Add(new Slot { Id = "sepShelf", Sep = true });
                    if (shelf) slots.Add(new Slot { Id = "shelf" });
                    for (int si = 0; si < stacks; si++) slots.Add(new Slot { Id = "stk:" + si });
                    if (DownloadsTile) slots.Add(new Slot { Id = "downloads" });
                    if (TrashTile) slots.Add(new Slot { Id = "trash" });
                }
                // The dragged app leaves a gap that follows the pointer
                if (dragApp != null) InsertDragGap();
            }

            float SlotW(Slot s) { return s.Sep ? (s.Id == "sepPin" ? 5 : 13) * fit : iconSize; }

            // Where every piece of the dock sits this frame: one capsule, centred,
            // widgets | Start and apps | tray and clock
            void Compose()
            {
                float dipW = AlongDip, dipH = AcrossDip;
                float drop = (1 - reveal.Value) * (BarH + Edge + 8);
                barBottom = dipH - Edge + drop;
                barTop = barBottom - BarH;
                CenterSlots();
                widgetCap = int.MaxValue;
                fit = 1;
                iconSize = IconRest;
                float restW = RestWidth(), wl = Vertical ? 0 : LeftWidth(), wr = Vertical ? 0 : RightWidth();
                // Too wide for the screen: icons shrink first, then widgets drop from the end
                float room = dipW - Side * 2 - PadX * 2 + 10;
                // Room around both dividers, shrinks too
                float seams = ((GapX + 6.5f) * 2 + IconRest * 0.07f) * 2;
                float sides = wl + wr;
                if (sides + seams + restW > room && restW > 1)
                {
                    fit = Math.Max(0.6f, (room - sides) / (restW + seams));
                    iconSize = IconRest * fit;
                    restW = RestWidth();
                }
                while (sides + seams * fit + restW > room + 0.01f && wl > 0)
                {
                    widgetCap = LeftWidgets().Count - 1;
                    wl = LeftWidth();
                    sides = wl + wr;
                }
                // Fit by final widths, layout by springs
                AimWidgets();
                wl = Vertical ? 0 : LeftShown();
                bool hasL = wl > 0.5f, hasC = slots.Count > 0, hasR = wr > 0;
                // Same air on both divider sides
                float near = (GapX + 6.5f) * fit, air = near + PlateIn;
                float farL = Math.Max(4, air - WidgetAir(true)), farR = Math.Max(4, air - RightAir());
                bool alone = hasL && !hasC && !hasR;
                float padL = hasL ? PadX + (Math.Max(4, air - WidgetAir(false)) - PadX) * (alone ? 1 : leftPresence) : PadX;
                float padR = alone ? farL : PadX;
                float gapL = hasL && (hasC || hasR) ? (farL + near) * leftPresence : 0, gapR = hasR && hasC ? near + farR : 0;
                float leftBlock = hasL ? wl + gapL : 0, rightBlock = hasR ? wr + gapR : 0;
                float gap = GapX * fit;
                // Centre glides when the right side changes width
                rightGlide.Target = rightBlock;
                if (!rightPrimed || Anim.Reduced) { rightGlide.Snap(rightBlock); rightPrimed = true; }
                else if (!rightGlide.Settled) Animate();
                float originRest = dipW / 2 - (leftBlock + restW + rightGlide.Value + padR - padL) / 2 + leftBlock;
                // Magnification targets from rest positions: no feedback loop
                float mag = Mag;
                bool still = MagFixed;
                // Fixed: a narrower wave, neighbours barely grow
                float sigma = iconSize * (still ? 0.95f : 1.35f);
                bool wave = inside && mouseY >= barTop - iconSize * (mag - 1) - 8 && dragApp == null;
                float x = originRest;
                foreach (var s in slots)
                {
                    float w = SlotW(s) * s.Show;
                    if (!s.Sep)
                    {
                        float d = mouseX - (x + w / 2);
                        float target = wave ? 1 + (mag - 1) * (float)Math.Exp(-(d * d) / (2 * sigma * sigma)) : 1;
                        var spring = s.App != null ? s.App.Grow : s.Id == "gap" ? null : SysSpring(s.Id);
                        if (spring != null) { spring.Target = target; s.Grow = Math.Max(1, spring.Value); }
                    }
                    x += w + gap * s.Show;
                }
                // Grown spans; the slot under the pointer stays under it
                float grownW = restW, originGrown = originRest;
                if (!still) originGrown = GrownOrigin(originRest, restW, gap, out grownW);
                x = originGrown;
                float floor = barBottom - PadBottom - Slack;
                foreach (var s in slots)
                {
                    float rw = SlotW(s) * s.Show, w = rw * s.Grow;
                    float lift = s.App != null ? HopLift(s.App) : 0;
                    // Fixed: grows up from its rest centre
                    float ix = still ? x + (rw - w) / 2 : x;
                    s.Icon = new RectangleF(ix, floor - w - lift, w, w);
                    if (s.Sep) s.Icon = new RectangleF(x, barTop + 12, rw, BarH - 24);
                    s.Rest = still ? new RectangleF(x, floor - rw - lift, rw, rw) : s.Icon;
                    float span = still ? rw : w;
                    s.Hit = new RectangleF(x - gap / 2, Math.Min(s.Icon.Y, barTop), span + gap, barBottom - Math.Min(s.Icon.Y, barTop));
                    x += span + gap * s.Show;
                }
                // Widgets and the tray ride on either side of the apps
                float left = originGrown - leftBlock, right = originGrown + grownW + rightBlock;
                leftPill = hasL ? new RectangleF(left, barTop, wl, BarH) : RectangleF.Empty;
                rightPill = hasR ? new RectangleF(right - wr, barTop, wr, BarH) : RectangleF.Empty;
                sepA = hasL && gapL > 0 ? left + wl + farL * leftPresence : float.NaN;
                sepB = hasR && gapR > 0 ? right - wr - farR : float.NaN;
                centerPill = right > left ? new RectangleF(left - padL, barTop, right - left + padL + padR, BarH) : RectangleF.Empty;
            }

            // Grown row start; hovered slot stays put
            float GrownOrigin(float originRest, float restW, float gap, out float grownW)
            {
                grownW = 0;
                foreach (var s in slots) grownW += (SlotW(s) * s.Grow + gap) * s.Show;
                grownW -= slots.Count > 0 ? gap * slots[slots.Count - 1].Show : 0;
                float mouseRest = mouseX - originRest;
                if (mouseRest >= restW) return originRest + restW - grownW;
                if (mouseRest <= 0) return originRest;
                float rx = 0, gx = 0;
                foreach (var s in slots)
                {
                    float rs = (SlotW(s) + gap) * s.Show, gs = (SlotW(s) * s.Grow + gap) * s.Show;
                    if (mouseRest < rx + rs || s == slots[slots.Count - 1])
                    {
                        float f = rs > 0 ? (mouseRest - rx) / rs : 0;
                        return mouseX - (gx + f * gs);
                    }
                    rx += rs;
                    gx += gs;
                }
                return originRest;
            }

            float RestWidth()
            {
                float w = 0, gap = GapX * fit;
                foreach (var s in slots) w += (SlotW(s) + gap) * s.Show;
                if (slots.Count > 0) w -= gap * slots[slots.Count - 1].Show;
                return w;
            }

            // One small hop when launching; a few when an app calls for you
            static float HopLift(DockApp a)
            {
                if (a.Hop < 0 || Anim.Reduced) return 0;
                float t = a.Hop / HopSecs;
                float height = a.Attention ? 0.8f : 0.6f;
                return Hop * height * (float)Math.Sin(Math.PI * Ease.Clamp01(t));
            }

            // Springs and clocks; true while anything still moves
            bool Step(float dt)
            {
                bool moving = false;
                reveal.Step(dt);
                hover.Step(dt);
                StepHot(dt);
                rightGlide.Step(dt);
                moving |= !rightGlide.Settled;
                moving |= !reveal.Settled || !hover.Settled || HotMoving();
                foreach (var s in sysGrow.Values) { s.Step(dt); moving |= !s.Settled; }
                foreach (var s in widgetShow.Values) { s.Step(dt); moving |= !s.Settled; }
                for (int i = apps.Count - 1; i >= 0; i--)
                {
                    var a = apps[i];
                    a.Grow.Step(dt);
                    a.X.Step(dt);
                    if (a.Delay > 0) { a.Delay -= dt; moving = true; }
                    else a.Show.Step(dt);
                    a.Dot.Target = DotTarget(a);
                    a.Dot.Step(dt);
                    moving |= !a.Grow.Settled || !a.Show.Settled || !a.Dot.Settled || !a.X.Settled || BadgePopping(a);
                    if (a.Hop >= 0)
                    {
                        a.Hop += dt;
                        moving = true;
                        if (a.Hop >= HopSecs)
                        {
                            a.Hops--;
                            a.Hop = a.Hops > 0 ? 0 : -1;
                            if (a.Hop < 0) a.LaunchUtc = DateTime.MinValue;
                        }
                    }
                    if (a.Leaving && a.Show.Value < 0.02f && a.Show.Target == 0) { apps.RemoveAt(i); moving = true; }
                }
                if (StepDrag(dt)) moving = true;
                if (StepLabel(dt)) moving = true;
                return moving;
            }

            static bool BadgePopping(DockApp a) { return (DateTime.UtcNow - a.BadgeUtc).TotalSeconds < 0.32; }

            float DotTarget(DockApp a)
            {
                if (!a.Running) return 0;
                if (a.AwayOnly && markClear) return AwayDot;
                IntPtr fg = GetForegroundWindow();
                return a.Wins.Exists(w => w.H == fg) ? 2 : 1;
            }

            // Spans on either side of the apps
            float LeftWidth()
            {
                var ids = LeftWidgets();
                if (ids.Count == 0) return 0;
                float w = -6;
                foreach (var id in ids) w += WidgetW(id) + 6;
                return w;
            }

            readonly Spring rightGlide = new Spring(0, 240, 31, 0.05f);
            bool rightPrimed;

            Spring WidgetSpring(string id)
            {
                Spring s;
                if (!widgetShow.TryGetValue(id, out s))
                {
                    s = new Spring(0, 1, 1, 0.002f);
                    Tune(s, 240, 1f);
                    widgetShow[id] = s;
                }
                return s;
            }

            float WidgetShown(string id) { return Ease.Clamp01(WidgetSpring(id).Value); }

            // First layout snaps; later changes animate
            void AimWidgets()
            {
                var want = LeftWidgets();
                foreach (var id in DockSpanIds)
                {
                    var s = WidgetSpring(id);
                    s.Target = want.Contains(id) ? 1 : 0;
                    if (!widgetsPrimed || Anim.Reduced) s.Snap(s.Target);
                }
                widgetsPrimed = true;
                if (WidgetsMoving()) Animate();
            }

            bool WidgetsMoving()
            {
                foreach (var s in widgetShow.Values) if (!s.Settled) return true;
                return false;
            }

            float LeftShown()
            {
                float w = 0, sum = 0;
                foreach (var id in DockSpanIds)
                {
                    float s = WidgetShown(id);
                    w += (WidgetW(id) + 6) * s;
                    sum += s;
                }
                leftPresence = Math.Min(1, sum);
                return Math.Max(0, w - 6 * leftPresence);
            }

            float RightWidth()
            {
                // Bar atas holds the tray, status and clock
                if (!Replacing || isle.TopBarOn) return 0;
                float w = 0;
                foreach (var ic in InlineTray()) w += 26;
                if (OverflowTray().Count > 0) w += 24;
                // Last plate ends like first tile
                w += StatusWidth() + 4 + ClockWidth() + IconRest * 0.07f;
                return w;
            }

            // Empty margin inside the first tray cell
            float RightAir() { return InlineTray().Count > 0 ? 5 : isle.hasBattery || OverflowTray().Count > 0 ? 8 : 11; }

            // End widget too, blended while changing
            float WidgetAir(bool last)
            {
                var ids = DockSpanIds;
                float air = 0, rest = 1;
                for (int i = 0; i < ids.Length; i++)
                {
                    string id = ids[last ? ids.Length - 1 - i : i];
                    float s = WidgetShown(id);
                    air += rest * s * (id == "media" ? 5 : 9);
                    rest *= 1 - s;
                }
                return air + rest * 9;
            }

            float StatusWidth() { return isle.hasBattery ? 92 : 56; }

            string clockFor = "";
            float clockW;

            float ClockWidth()
            {
                var now = DateTime.Now;
                string key = Fmt.Clock(now) + now.Date.Ticks;
                if (key == clockFor) return clockW;
                clockFor = key;
                float a = p.Measure(Fmt.Clock(now), Ink.Semi(12.5f)), b = p.Measure(now.ToString("d MMM yyyy", Fmt.Id), Ink.Small(11f));
                return clockW = Math.Max(a, b) + 21;
            }

            List<string> LeftWidgets()
            {
                var list = new List<string>();
                // Bar atas: a clean dock, apps only
                if (isle.TopBarOn) return list;
                if (!Replacing && isle.DockWidget("clock")) list.Add("clock");
                if (isle.DockWidget("media") && isle.HomeHasMedia) list.Add("media");
                if (isle.DockWidget("ai") && (isle.QuotaCount(false) > 0 || isle.BusyCount() > 0)) list.Add("ai");
                if (isle.DockWidget("timer") && isle.TimerOn) list.Add("timer");
                if (isle.DockWidget("weather") && isle.WeatherOn && isle.weather != null) list.Add("weather");
                if (!Replacing && isle.DockWidget("battery") && isle.hasBattery) list.Add("battery");
                if (isle.DockWidget("system") && cpuPct >= 0) list.Add("system");
                if (isle.DockWidget("disk") && disks.Length > 0) list.Add("disk");
                if (isle.DockWidget("net") && netDown >= 0) list.Add("net");
                if (isle.DockWidget("calendar")) list.Add("calendar");
                isle.AddDockItems(list);
                if (list.Count > widgetCap) list.RemoveRange(widgetCap, list.Count - widgetCap);
                return list;
            }

            static readonly Dictionary<string, float> wordW = new Dictionary<string, float>();

            // Widest one, so the bar stays put
            static float WordsW(params string[] words)
            {
                float most = 0;
                foreach (var word in words)
                {
                    string t = Lang.T(word);
                    float w;
                    if (!wordW.TryGetValue(t, out w))
                        using (var b = new Bitmap(1, 1))
                        using (var g = Graphics.FromImage(b))
                            wordW[t] = w = g.MeasureString(t, Ink.Small(11f), PointF.Empty, StringFormat.GenericTypographic).Width;
                    most = Math.Max(most, w);
                }
                return (float)Math.Ceiling(most);
            }

            static float WidgetW(string id)
            {
                if (IsDockItem(id)) return DockItemW(id);
                switch (id)
                {
                    case "clock": return 86;
                    case "media": return 196;
                    case "ai": return 108;
                    case "timer": return 98;
                    case "weather": return Math.Max(92, 46 + WordsW("Cerah berawan", "Berawan", "Berkabut", "Gerimis", "Badai petir", "Hujan"));
                    case "system": return 106;
                    case "disk": return 92;
                    case "net": return 128;
                    case "calendar": return 164;
                    case "battery": return Math.Max(112, 58 + WordsW("mengisi daya", "penuh", "Baterai"));
                }
                return 80;
            }

            static bool Listed(TrayIcon ic) { return ic.Unshown() == null; }

            // Tray icons Windows shows on the taskbar; the rest wait behind the arrow
            List<TrayIcon> InlineTray()
            {
                var list = new List<TrayIcon>();
                foreach (var ic in TrayOrdered()) if (InBar(ic)) list.Add(ic);
                return list;
            }

            List<TrayIcon> OverflowTray()
            {
                var list = new List<TrayIcon>();
                foreach (var ic in TrayOrdered()) if (FlagOf(ic) != 'x' && !InBar(ic)) list.Add(ic);
                return list;
            }
        }
    }
}
