using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Tepi
{
    partial class Island
    {
        sealed partial class DockWindow
        {
            readonly List<KeyValuePair<RectangleF, string>> hits = new List<KeyValuePair<RectangleF, string>>();
            readonly Dictionary<string, Action> acts = new Dictionary<string, Action>(), menus = new Dictionary<string, Action>();
            readonly Dictionary<string, Bitmap> restIcons = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
            int restPx;
            readonly Spring labelShow = new Spring(0, 1, 1, 0.002f);
            string labelText = "";

            static RectangleF Inset(RectangleF r, float d) { return new RectangleF(r.X + d, r.Y + d, r.Width - d * 2, r.Height - d * 2); }
            static RectangleF Inset(RectangleF r, float dx, float dy) { return new RectangleF(r.X + dx, r.Y + dy, r.Width - dx * 2, r.Height - dy * 2); }

            readonly GlassInk.Hold inkHold = new GlassInk.Hold();

            void Render()
            {
                if (!shown || closing) return;
                Place();
                if (g == null) return;
                int pp = Prof.Enter(Prof.PartDock);
                Prof.Count("dock: render");
                drawnSig = Signature();
                ReadyBed();
                hits.Clear();
                acts.Clear();
                menus.Clear();
                p.T = Ink.Base;
                p.Alpha = 1;
                p.HalfPx = 0.5f / scale;
                g.ResetTransform();
                g.SetClip(new Rectangle(0, 0, cw, ch));
                g.Clear(Color.Transparent);
                g.ResetClip();
                g.ScaleTransform(scale, scale);
                Compose();
                if (Tucked) DrawSensor();
                else
                {
                    Hit(centerPill, "pill", null, null);
                    if (onGlass) p.T = GlassInk.For(Ink.Base, isle.DockLook.Worst, inkHold);
                    if (Full) DrawBar(V2R(new RectangleF(-1, barTop, AlongDip + 2, BarH + Edge + 2)), 0);
                    else
                    {
                        // Screen edge gap counts as hover
                        if (HideMode != "never") g.FillRectangle(p.B(GlassHold), V2R(new RectangleF(centerPill.X, centerPill.Bottom - 1, centerPill.Width, Edge + 3)));
                        Shadow(V2R(centerPill));
                        DrawBar(V2R(centerPill), Radius);
                    }
                    if (!Vertical) Dividers();
                    DrawSpan(leftPill, true);
                    DrawSpan(rightPill, false);
                    DrawDeskCorner();
                    DrawCenter();
                    DrawTop();
                    if (isle.stage != null) DrawStageRing();
                }
                Present();
                Prof.Leave(pp);
            }

            void Present()
            {
                g.Flush(FlushIntention.Sync);
                SetBed();
                Cadence.Land();
                var at = WindowOrigin();
                // Tucked away: window shrinks
                var part = Tucked ? SensorPx() : new Rectangle(0, 0, cw, ch);
                skip = part.Location;
                var dst = new Native.POINT(at.X + part.X, at.Y + part.Y);
                var size = new Native.SIZE(part.Width, part.Height);
                var src = new Native.POINT(part.X, part.Y);
                var blend = new Native.BLENDFUNCTION { SourceConstantAlpha = 255, AlphaFormat = 1 };
                Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref size, surface.Dc, ref src, 0, ref blend, Native.ULW_ALPHA);
                if (dumpDir != null) DumpDock();
                if (onGlass) GlassHost.Push();
            }

            // TEPI_DUMP: the dock skips screenshots too
            void DumpDock()
            {
                try
                {
                    Directory.CreateDirectory(dumpDir);
                    using (var copy = canvas.Clone(new Rectangle(0, 0, cw, ch), PixelFormat.Format32bppArgb)) copy.Save(Path.Combine(dumpDir, "dock.png"), ImageFormat.Png);
                }
                catch (Exception ex) { Log.Write("dock dump: " + ex.Message); }
            }

            // Fully hidden, not returning
            bool Tucked { get { return reveal.Value < 0.02f && reveal.Target == 0; } }

            // Hidden: a 2 px edge the pointer can still find
            RectangleF Sensor { get { return new RectangleF(0, AcrossDip - 2 / scale, AlongDip, 2 / scale); } }

            void DrawSensor()
            {
                g.FillRectangle(p.B(Color.FromArgb(1, 0, 0, 0)), V2R(Sensor));
                Hit(Sensor, "sensor", null, null);
            }

            Rectangle SensorPx()
            {
                var r = V2R(Sensor);
                var px = Rectangle.Intersect(new Rectangle(0, 0, cw, ch), Rectangle.FromLTRB((int)Math.Floor(r.Left * scale + 0.01f), (int)Math.Floor(r.Top * scale + 0.01f), (int)Math.Ceiling(r.Right * scale - 0.01f), (int)Math.Ceiling(r.Bottom * scale - 0.01f)));
                return px.IsEmpty ? new Rectangle(0, 0, cw, ch) : px;
            }

            // Window corner on the canvas
            Point skip;
            Point OnCanvas(Point at) { return new Point(at.X + skip.X, at.Y + skip.Y); }

            // Elevation from a cached nine-slice tile; the middle hides under glass
            Bitmap shadowTile;
            int shadowKey, shadowPad, shadowCore;
            const float ShadowRoom = 20;

            void Shadow(RectangleF r)
            {
                if (r.IsEmpty) return;
                float shade = onGlass ? isle.DockLook.Shade : 1;
                int key = ((int)(Radius * 100) * 1000 + (int)(scale * 100)) * 8 + (int)(shade * 4);
                if (shadowTile == null || key != shadowKey) ShadowTile(key);
                int c = shadowPad + shadowCore;
                var b = Rectangle.FromLTRB((int)Math.Floor(r.Left * scale) - shadowPad, (int)Math.Floor(r.Top * scale) - shadowPad, (int)Math.Ceiling(r.Right * scale) + shadowPad, (int)Math.Ceiling(r.Bottom * scale) + shadowPad);
                b.Offset(-offX, -offY);
                if (b.Width < c * 2 || b.Height < c * 2) return;
                var st = g.Save();
                g.ResetTransform();
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                int t = shadowTile.Width;
                // Corners as is, edges stretched from the tile's middle line
                Piece(new Rectangle(b.Left, b.Top, c, c), new Rectangle(0, 0, c, c));
                Piece(new Rectangle(b.Right - c, b.Top, c, c), new Rectangle(t - c, 0, c, c));
                Piece(new Rectangle(b.Left, b.Bottom - c, c, c), new Rectangle(0, t - c, c, c));
                Piece(new Rectangle(b.Right - c, b.Bottom - c, c, c), new Rectangle(t - c, t - c, c, c));
                Piece(new Rectangle(b.Left + c, b.Top, b.Width - c * 2, c), new Rectangle(c, 0, 1, c));
                Piece(new Rectangle(b.Left + c, b.Bottom - c, b.Width - c * 2, c), new Rectangle(c, t - c, 1, c));
                Piece(new Rectangle(b.Left, b.Top + c, c, b.Height - c * 2), new Rectangle(0, c, c, 1));
                Piece(new Rectangle(b.Right - c, b.Top + c, c, b.Height - c * 2), new Rectangle(t - c, c, c, 1));
                g.Restore(st);
            }

            void Piece(Rectangle dst, Rectangle src)
            {
                if (dst.Width > 0 && dst.Height > 0) g.DrawImage(shadowTile, dst, src, GraphicsUnit.Pixel);
            }

            void ShadowTile(int key)
            {
                if (shadowTile != null) shadowTile.Dispose();
                shadowKey = key;
                shadowPad = (int)Math.Ceiling(ShadowRoom * scale);
                shadowCore = (int)Math.Ceiling(Radius * scale) + 2;
                int size = (shadowPad + shadowCore) * 2 + 1;
                shadowTile = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
                using (var tg = Graphics.FromImage(shadowTile))
                using (var sp = new Painter { G = tg })
                {
                    tg.SmoothingMode = SmoothingMode.AntiAlias;
                    tg.ScaleTransform(scale, scale);
                    float pad = shadowPad / scale, side = (size - shadowPad * 2) / scale;
                    ShadowLayers(sp, new RectangleF(pad, pad, side, side), Radius, 0.85f * (key % 8) / 4f);
                }
            }

            void DrawBar(RectangleF r, float radius)
            {
                if (r.IsEmpty) return;
                using (var path = radius > 0 ? Ink.Round(r, radius) : Box(r))
                {
                    if (onGlass) { HoldGlass(path); return; }
                    var st = g.Save();
                    g.SetClip(path, CombineMode.Intersect);
                    g.FillPath(p.B(Ink.A(Ink.Base.Bg, 0.9f)), path);
                    Sheen(r);
                    g.Restore(st);
                    RimLight(r, path);
                    Rim(r, radius);
                }
            }

            // Glass catches light on its top edge, a little on the bottom
            void RimLight(RectangleF r, GraphicsPath path)
            {
                using (var lg = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.White, Color.White, 90f))
                {
                    var cb = new ColorBlend(3);
                    cb.Colors = new[] { Color.FromArgb(Ink.Light ? 170 : 120, 255, 255, 255), Color.FromArgb(Ink.Light ? 50 : 16, 255, 255, 255), Color.FromArgb(Ink.Light ? 110 : 52, 255, 255, 255) };
                    cb.Positions = new[] { 0f, 0.5f, 1f };
                    lg.InterpolationColors = cb;
                    using (var pen = new Pen(lg, 1f)) g.DrawPath(pen, path);
                }
            }

            static GraphicsPath Box(RectangleF r)
            {
                var gp = new GraphicsPath();
                gp.AddRectangle(r);
                return gp;
            }

            // Light from above; the pointer warms the glass under it
            void Sheen(RectangleF r)
            {
                float h = Math.Min(r.Height * 0.55f, 28);
                using (var lg = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, h + 2), Color.FromArgb(Ink.Light ? 80 : 24, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                    g.FillRectangle(lg, r.X, r.Y, r.Width, h);
                if (hover.Value < 0.01f || mouseX < r.Left - 60 || mouseX > r.Right + 60) return;
                float rx = Math.Max(70, r.Height * 1.7f), ry = r.Height * 1.05f;
                using (var gp = new GraphicsPath())
                {
                    gp.AddEllipse(mouseX - rx, r.Top - ry * 0.55f, rx * 2, ry * 2);
                    using (var pb = new PathGradientBrush(gp))
                    {
                        pb.CenterColor = Color.FromArgb((int)(hover.Value * (Ink.Light ? 80 : 40)), 255, 255, 255);
                        pb.SurroundColors = new[] { Color.FromArgb(0, 255, 255, 255) };
                        g.FillPath(pb, gp);
                    }
                }
            }

            // Top edge catches the light near the pointer
            void Rim(RectangleF r, float radius)
            {
                if (hover.Value < 0.01f || mouseX < r.Left || mouseX > r.Right) return;
                float span = Math.Max(60, r.Height * 1.5f);
                float a = Math.Max(r.Left + radius * 0.7f, mouseX - span), b = Math.Min(r.Right - radius * 0.7f, mouseX + span);
                if (b - a < 2) return;
                using (var lg = new LinearGradientBrush(new PointF(mouseX - span, 0), new PointF(mouseX + span, 0), Color.FromArgb(0, 255, 255, 255), Color.FromArgb(0, 255, 255, 255)))
                {
                    var blend = new ColorBlend(3);
                    int peak = (int)(hover.Value * (Ink.Light ? 230 : 150));
                    blend.Colors = new[] { Color.FromArgb(0, 255, 255, 255), Color.FromArgb(peak, 255, 255, 255), Color.FromArgb(0, 255, 255, 255) };
                    blend.Positions = new[] { 0f, 0.5f, 1f };
                    lg.InterpolationColors = blend;
                    using (var pen = new Pen(lg, 1.3f)) g.DrawLine(pen, a, r.Top + 0.65f, b, r.Top + 0.65f);
                }
            }

            void Hit(RectangleF r, string id, Action act, Action menu)
            {
                hits.Add(new KeyValuePair<RectangleF, string>(r, id));
                if (act != null) acts[id] = act;
                if (menu != null) menus[id] = menu;
            }

            void DrawCenter()
            {
                // Fixed: biggest icon drawn last
                Slot top = null;
                if (MagFixed) foreach (var s in slots) if (s.Grow > 1.001f && (top == null || s.Grow > top.Grow)) top = s;
                foreach (var s in slots) if (s != top) DrawSlot(s);
                if (top != null) DrawSlot(top);
            }

            void DrawSlot(Slot s)
            {
                if (s.Show < 0.01f || s.Id == "gap") return;
                if (s.Sep)
                {
                    float cx = s.Icon.X + s.Icon.Width / 2;
                    g.DrawLine(p.P(Ink.A(p.T.Line, s.Show * 1.6f), 1f), P2R(new PointF(cx, s.Icon.Top)), P2R(new PointF(cx, s.Icon.Bottom)));
                    return;
                }
                if (s.App == null) DrawSys(s);
                else DrawApp(s);
            }

            void DrawSys(Slot s)
            {
                string id = "sys:" + s.Id;
                float hk = keyMode && keySel == id ? 1 : HotK(id), dk = HeldK(id);
                var r = V2R(Inset(s.Icon, s.Icon.Width * 0.05f * dk));
                Action act = null, menu = null;
                int grpAt = GroupIndex(s.Id);
                if (grpAt >= 0) { act = delegate { GroupMenu(grpAt); }; menu = delegate { GroupEditMenu(grpAt); }; }
                int stkAt = StackIndex(s.Id);
                if (stkAt >= 0) { string sid = s.Id; act = delegate { OpenStack(sid, StackPathAt(stkAt), false); }; menu = delegate { StackMenu(stkAt); }; }
                if (stackOn == s.Id) hk = 1;
                switch (s.Id)
                {
                    case "start": act = delegate { ToggleSheet("start"); }; menu = QuickMenu; break;
                    case "search": act = delegate { ToggleSheet("start"); }; break;
                    case "taskview": act = OpenTaskView; break;
                    case "shelf": act = shelfAct ?? (shelfAct = delegate { isle.shelfSeg = 0; isle.OpenFromDock(PageShelf); }); break;
                    case "downloads": act = DownloadsMenu; menu = delegate { Launch(DownloadsFolder()); }; break;
                    case "trash": act = OpenBin; menu = TrashMenu; break;
                }
                // Files held over Rak or the bin light it up
                if ((s.Id == "shelf" || s.Id == "trash") && dropHover == id) hk = 1;
                Hit(s.Hit, id, act, menu);
                Plate(V2R(OnBar(s.Rest, 0, dk)), hk, dk, 1);
                if (keyMode && keySel == id) FocusRing(V2R(s.Icon));
                float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, u = r.Width / 42f;
                Color ink = Ink.Mix(Ink.Mix(p.T.Sub, p.T.Text, 0.55f), p.T.Text, hk);
                if (grpAt >= 0)
                {
                    float sk = StackK(s.Id);
                    DrawGroupTile(r, grpAt, sk);
                    if (sk > 0) { var gs = isle.DockGroups(); StackCue(V2R(s.Icon), grpAt < gs.Count ? gs[grpAt].Items.Count : 4, sk); }
                    return;
                }
                if (stkAt >= 0) { DrawStackTile(r, stkAt, ink); return; }
                switch (s.Id)
                {
                    case "start":
                        var own = StartIcon();
                        if (own != null)
                        {
                            var keep = g.InterpolationMode;
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            float sz = 22 * u;
                            g.DrawImage(own, new RectangleF(cx - sz / 2, cy - sz / 2, sz, sz));
                            g.InterpolationMode = keep;
                            break;
                        }
                        float q = 6.6f * u, gap = 1.7f * u;
                        for (int i = 0; i < 4; i++)
                            p.FillRound(new RectangleF(cx - q - gap / 2 + (i % 2) * (q + gap), cy - q - gap / 2 + (i / 2) * (q + gap), q, q), 1.4f * u, ink);
                        break;
                    case "search": p.Icon('\uE721', 16 * u, ink, cx, cy); break;
                    case "taskview": p.Icon('\uE7C4', 16 * u, ink, cx, cy); break;
                    case "shelf":
                        DrawTray(cx, cy, u * 1.15f, ink);
                        int n = isle.shelf.Count;
                        if (n > 0) Count(r, n);
                        break;
                    case "downloads": DrawDownloads(r, cx, cy, u, ink); break;
                    case "trash": DrawTrash(r, cx, cy, u, ink); break;
                }
            }

            Action shelfAct;

            // The island's Rak glyph: a tray with a lip
            void DrawTray(float cx, float cy, float k, Color c)
            {
                cy -= 0.5f * k;
                var pen = p.P(c, 1.5f * k);
                using (var tray = Ink.Round(new RectangleF(cx - 8 * k, cy - 5.5f * k, 16 * k, 12 * k), 3.5f * k)) g.DrawPath(pen, tray);
                g.DrawLines(pen, new[]
                {
                    new PointF(cx - 8 * k, cy + 0.5f * k), new PointF(cx - 3.2f * k, cy + 0.5f * k), new PointF(cx - 2 * k, cy + 2.6f * k),
                    new PointF(cx + 2 * k, cy + 2.6f * k), new PointF(cx + 3.2f * k, cy + 0.5f * k), new PointF(cx + 8 * k, cy + 0.5f * k)
                });
            }

            // How many files wait in Rak: neutral, not an alert
            void Count(RectangleF r, int n)
            {
                string s = n > 99 ? "99+" : n.ToString();
                var f = Ink.SmallSemi(11f);
                float h = 17, w = Math.Max(h, p.Measure(s, f) + 9);
                var b = new RectangleF(r.Right - w * 0.7f, r.Top - h * 0.28f, w, h);
                p.FillRound(Inset(b, -1.2f), (h + 2.4f) / 2, Ink.A(Ink.Base.Bg, 0.55f));
                p.FillRound(b, h / 2, p.T.Text);
                p.TextCenter(s, f, Ink.Base.Bg, b.X + b.Width / 2, b.Y + h / 2);
            }

            void DrawApp(Slot s)
            {
                var a = s.App;
                if (a == dragApp) return;
                var app = a;
                if (!float.IsNaN(a.LandX))
                {
                    a.X.Snap(a.LandX - (s.Icon.X + s.Icon.Width / 2));
                    a.X.Target = 0;
                    a.LandX = float.NaN;
                    Animate();
                }
                var icon = s.Icon;
                icon.Offset(a.X.Value, 0);
                var bed = s.Rest;
                bed.Offset(a.X.Value, 0);
                Hit(s.Hit, s.Id, delegate { OpenApp(app, false); }, delegate { AppMenu(app); });
                bool focus = keyMode && keySel == s.Id;
                float hk = focus || stackOn == s.Id ? 1 : HotK(s.Id), dk = HeldK(s.Id);
                AppPlate(V2R(OnBar(bed, HopLift(a), dk)), hk, dk, s.Show, a);
                if (focus) FocusRing(V2R(icon));
                var r = Glyph(V2R(Inset(icon, icon.Width * 0.05f * dk)));
                float sk = StackK(s.Id);
                // Stack target: icon steps into the group's first spot
                if (sk > 0)
                {
                    StackCue(V2R(icon), 1, sk);
                    r = Toward(r, GroupCell(V2R(icon), 0, 2), sk);
                }
                DrawIconImage(a, r, s.Show, DimOf(a, hk));
                Indicator(a, icon);
                if (a.Badge != a.BadgeShown)
                {
                    // New count: pop in
                    a.BadgeShown = a.Badge;
                    a.BadgeUtc = Anim.Reduced ? DateTime.MinValue : DateTime.UtcNow;
                    Animate();
                }
                if (a.Badge > 0 && s.Show > 0.5f) Badge(V2R(icon), a.Badge, 0.6f + 0.4f * Ease.Pop((float)(FineClock.Utc - a.BadgeUtc).TotalSeconds / 0.3f));
            }

            // Apps and system buttons sit on one tile shape
            void Tile(RectangleF slot, bool hot, bool down, float alpha)
            {
                Plate(Inset(slot, slot.Width * (down ? 0.1f : 0.07f)), hot ? 1 : 0, down ? 1 : 0, alpha);
            }

            // Hover and press blend, never snap
            void Plate(RectangleF plate, float hot, float down, float alpha)
            {
                p.Alpha = Ease.Clamp01(alpha);
                Color c = Ink.Mix(Ink.Mix(p.T.Fill, p.T.FillHover, hot), p.T.FillPressed, down);
                p.FillRound(plate, Math.Min(plate.Width, plate.Height) * 0.3f, c);
                p.Alpha = 1;
            }

            // Icon may rise; plate stays put
            RectangleF OnBar(RectangleF slot, float lift, float down)
            {
                var plate = Inset(new RectangleF(slot.X, slot.Y + lift, slot.Width, slot.Height), slot.Width * (0.07f + 0.03f * down));
                float top = Math.Max(plate.Y, barTop + 4);
                return RectangleF.FromLTRB(plate.Left, Math.Min(top, plate.Bottom - 8), plate.Right, plate.Bottom);
            }

            // Keyboard focus: a ring the eye finds at once
            void FocusRing(RectangleF slot)
            {
                var ring = Inset(slot, slot.Width * 0.02f);
                p.StrokeRound(ring, ring.Width * 0.32f, p.T.Text, 2f);
            }

            static RectangleF Glyph(RectangleF slot)
            {
                float s = slot.Width * GlyphK;
                return new RectangleF(slot.X + (slot.Width - s) / 2, slot.Y + (slot.Height - s) / 2, s, s);
            }

            void DrawIconImage(DockApp a, RectangleF r, float alpha) { DrawIconImage(a, r, alpha, 0); }

            void DrawIconImage(DockApp a, RectangleF r, float alpha, float dim)
            {
                Bitmap ic;
                icons.TryGetValue(a.Key, out ic);
                float shown = alpha * (1 - (1 - DimA) * dim);
                if (ic == null)
                {
                    // No icon: the name's first letter on a tile
                    p.Alpha = shown;
                    p.TextCenter(a.Name.Length > 0 ? a.Name.Substring(0, 1).ToUpperInvariant() : "?", Ink.Semi(r.Width * 0.62f), p.T.Text, r.X + r.Width / 2, r.Y + r.Height / 2);
                    p.Alpha = 1;
                    return;
                }
                // Settled closed pin: faded copies made once
                bool baked = dim > 0.995f && alpha > 0.995f;
                if (shown > 0.995f || baked)
                {
                    // At rest: exact pixel copy
                    if (Math.Abs(r.Width - iconSize * GlyphK) < 0.02f)
                    {
                        var rest = RestIcon(a.Key, ic, baked);
                        if (rest != null) { DrawExact(rest, r); return; }
                    }
                    // Magnified: from a copy near the drawn size, cheap to scale
                    var big = BigIcon(a.Key, ic, baked);
                    if (big != null || !baked)
                    {
                        var keep = g.InterpolationMode;
                        g.InterpolationMode = InterpolationMode.Bilinear;
                        g.DrawImage(big ?? ic, r);
                        g.InterpolationMode = keep;
                        return;
                    }
                }
                var ia = Fade(shown);
                var dst = new Rectangle((int)Math.Round(r.X * scale) - offX, (int)Math.Round(r.Y * scale) - offY, Math.Max(1, (int)Math.Round(r.Width * scale)), Math.Max(1, (int)Math.Round(r.Height * scale)));
                var st = g.Save();
                g.ResetTransform();
                g.DrawImage(ic, dst, 0, 0, ic.Width, ic.Height, GraphicsUnit.Pixel, ia);
                g.Restore(st);
            }

            Bitmap RestIcon(string key, Bitmap src, bool dim)
            {
                int px = Math.Max(8, (int)Math.Round(iconSize * GlyphK * scale));
                if (px != restPx)
                {
                    foreach (var b in restIcons.Values) if (b != null) b.Dispose();
                    foreach (var b in restDim.Values) if (b != null) b.Dispose();
                    restIcons.Clear();
                    restDim.Clear();
                    restPx = px;
                }
                var map = dim ? restDim : restIcons;
                Bitmap bmp;
                if (map.TryGetValue(key, out bmp)) return bmp;
                if (dim) bmp = BakeDim(src, px);
                else
                {
                    bmp = new Bitmap(px, px, PixelFormat.Format32bppPArgb);
                    using (var bg = Graphics.FromImage(bmp))
                    {
                        bg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        bg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        bg.DrawImage(src, new Rectangle(0, 0, px, px));
                    }
                }
                map[key] = bmp;
                return bmp;
            }

            readonly Dictionary<string, Bitmap> bigIcons = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
            int bigPx;

            Bitmap BigIcon(string key, Bitmap src, bool dim)
            {
                int px = Math.Max(8, (int)Math.Ceiling(iconSize * GlyphK * Math.Max(1, Mag) * scale));
                if (px >= src.Width) return null;
                if (px != bigPx)
                {
                    foreach (var b in bigIcons.Values) if (b != null) b.Dispose();
                    foreach (var b in bigDim.Values) if (b != null) b.Dispose();
                    bigIcons.Clear();
                    bigDim.Clear();
                    bigPx = px;
                }
                var map = dim ? bigDim : bigIcons;
                Bitmap bmp;
                if (map.TryGetValue(key, out bmp)) return bmp;
                if (dim) bmp = BakeDim(src, px);
                else
                {
                    bmp = new Bitmap(px, px, PixelFormat.Format32bppPArgb);
                    using (var bg = Graphics.FromImage(bmp))
                    {
                        bg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        bg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        bg.DrawImage(src, new Rectangle(0, 0, px, px));
                    }
                }
                map[key] = bmp;
                return bmp;
            }

            // A capsule drawn once into its own bitmap, with its hit spots
            sealed class SideCache
            {
                public Bitmap Bmp;
                public string Sig = "";
                public readonly List<KeyValuePair<RectangleF, string>> Hits = new List<KeyValuePair<RectangleF, string>>();
                public readonly Dictionary<string, Action> Acts = new Dictionary<string, Action>(), Menus = new Dictionary<string, Action>();

                public void Drop()
                {
                    if (Bmp != null) Bmp.Dispose();
                    Bmp = null;
                    Sig = "";
                }
            }

            readonly SideCache leftSide = new SideCache(), rightSide = new SideCache();
            const int SpanPad = 4;
            // Pixel origin of the surface being drawn; zero for the canvas
            int offX, offY;

            // Widgets or tray, drawn once onto a clear bitmap and reused while
            // only their position changes (the bar grows under the pointer)
            void DrawSpan(RectangleF span, bool left)
            {
                if (span.IsEmpty && left) DropGhosts();
                if (span.IsEmpty) return;
                var c = left ? leftSide : rightSide;
                const int pad = SpanPad;
                int w = (int)Math.Ceiling(span.Width * scale) + pad * 2, h = (int)Math.Ceiling(span.Height * scale) + pad * 2;
                int px = (int)Math.Round(span.X * scale) - pad, py = (int)Math.Round(span.Y * scale) - pad;
                string sig = SpanSig(left) + "@" + w + "x" + h;
                if (sig != c.Sig || c.Bmp == null)
                {
                    if (left && c.Bmp != null) KeepGhosts(c.Bmp);
                    if (c.Bmp == null || c.Bmp.Width != w || c.Bmp.Height != h)
                    {
                        if (c.Bmp != null) c.Bmp.Dispose();
                        c.Bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
                    }
                    var main = g;
                    int from = hits.Count;
                    using (var sg = Graphics.FromImage(c.Bmp))
                    {
                        sg.Clear(Color.Transparent);
                        sg.SmoothingMode = SmoothingMode.AntiAlias;
                        sg.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                        sg.InterpolationMode = InterpolationMode.HighQualityBilinear;
                        sg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        // The span lands exactly on (pad, pad)
                        sg.TranslateTransform(pad - span.X * scale, pad - span.Y * scale);
                        sg.ScaleTransform(scale, scale);
                        g = sg;
                        p.G = sg;
                        offX = px;
                        offY = py;
                        try { if (left) DrawLeft(); else DrawRight(); }
                        finally
                        {
                            g = main;
                            p.G = main;
                            offX = offY = 0;
                        }
                    }
                    c.Sig = sig;
                    c.Hits.Clear();
                    c.Acts.Clear();
                    c.Menus.Clear();
                    for (int i = from; i < hits.Count; i++)
                    {
                        string id = hits[i].Value;
                        var r = hits[i].Key;
                        r.Offset(-span.X, -span.Y);
                        c.Hits.Add(new KeyValuePair<RectangleF, string>(r, id));
                        Action a;
                        if (acts.TryGetValue(id, out a)) c.Acts[id] = a;
                        if (menus.TryGetValue(id, out a)) c.Menus[id] = a;
                    }
                    hits.RemoveRange(from, hits.Count - from);
                }
                // Hit spots and tray anchors follow the span
                foreach (var kv in c.Hits)
                {
                    var r = kv.Key;
                    r.Offset(span.X, span.Y);
                    hits.Add(new KeyValuePair<RectangleF, string>(r, kv.Value));
                    if (!left && kv.Value.StartsWith("tray:", StringComparison.Ordinal))
                    {
                        var ic = TrayById(kv.Value);
                        if (ic != null) ic.Spot = ToScreen(r);
                    }
                }
                foreach (var kv in c.Acts) acts[kv.Key] = kv.Value;
                foreach (var kv in c.Menus) menus[kv.Key] = kv.Value;
                var st = g.Save();
                g.ResetTransform();
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(c.Bmp, px, py, w, h);
                g.Restore(st);
            }

            // Thin lines between widgets, apps and the tray
            void Dividers()
            {
                if (!float.IsNaN(sepA)) g.DrawLine(p.P(Ink.A(p.T.Line, 1.6f * leftPresence), 1f), sepA, barTop + 12, sepA, barBottom - 12);
                if (!float.IsNaN(sepB)) g.DrawLine(p.P(Ink.A(p.T.Line, 1.6f), 1f), sepB, barTop + 12, sepB, barBottom - 12);
            }

            // Everything a span shows, apart from where it sits
            string SpanSig(bool left)
            {
                var sb = new System.Text.StringBuilder();
                sb.Append(Ink.Epoch).Append(scale).Append(Lang.English).Append(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(p.T)).Append('|');
                // Hover weights, so fading plates redraw
                if (hotInId != null && Owns(hotInId, left)) sb.Append('h').Append(hotInId).Append((int)(HotK(hotInId) * 24));
                if (hotOutId != null && Owns(hotOutId, left)) sb.Append('o').Append(hotOutId).Append((int)(HotK(hotOutId) * 24));
                if (hoverKey != null && Owns(hoverKey, left)) sb.Append('v').Append(hoverKey);
                if (pressId != null && Owns(pressId, left)) sb.Append('p').Append(pressId);
                var now = DateTime.Now;
                if (left)
                {
                    foreach (var id in LeftWidgets()) sb.Append(id).Append(',');
                    foreach (var id in DockSpanIds) sb.Append((int)(WidgetShown(id) * 1000)).Append(',');
                    foreach (var it in isle.dockItems) sb.Append(it.Glyph).Append(it.Text).Append(',');
                    sb.Append(Fmt.Clock(now)).Append(now.Day);
                    var mi = isle.mediaInfo;
                    if (mi.Present) sb.Append(mi.Title).Append(mi.Artist).Append(mi.App).Append(mi.Playing).Append(mi.Cover != null ? mi.Cover.GetHashCode() : 0);
                    sb.Append(isle.quotaVersion).Append(isle.BusyCount());
                    if (isle.TimerOn) sb.Append(isle.TimerClock()).Append(isle.timerPaused).Append(isle.TimerLabel()).Append((int)(isle.TimerFraction() * 300));
                    if (isle.weather != null) sb.Append(isle.weather.Temp).Append(isle.weather.Code);
                    if (isle.DockWidget("calendar")) sb.Append(isle.AgendaSig());
                    sb.Append(isle.battery).Append(isle.onAc).Append(cpuPct).Append(ramPct).Append(diskSig).Append((long)netDown).Append((long)netUp);
                }
                else
                {
                    foreach (var ic in InlineTray()) sb.Append(ic.Key).Append(ic.Stamp).Append(',');
                    sb.Append(OverflowTray().Count > 0).Append(card != null && card.Kind == DockCard.TrayKind);
                    sb.Append(isle.net.Current.Sig).Append(Math.Round(isle.vol, 2)).Append(isle.muted);
                    sb.Append(isle.hasBattery).Append(isle.battery).Append(isle.onAc);
                    sb.Append(Fmt.Clock(now)).Append(now.Day).Append(isle.unread);
                }
                return sb.ToString();
            }

            static bool Owns(string id, bool left)
            {
                if (left) return id.StartsWith("w_", StringComparison.Ordinal);
                return id.StartsWith("tray:", StringComparison.Ordinal) || id == "chev" || id == "status" || id == "vol" || id == "clock" || id == "desk";
            }

            public void FreeCaches()
            {
                foreach (var b in restIcons.Values) if (b != null) b.Dispose();
                foreach (var b in bigIcons.Values) if (b != null) b.Dispose();
                restIcons.Clear();
                bigIcons.Clear();
                FreeDim();
                DropGhosts();
                FreeStackIcons();
                leftSide.Drop();
                rightSide.Drop();
            }

            void DrawExact(Bitmap bmp, RectangleF r)
            {
                var st = g.Save();
                g.ResetTransform();
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(bmp, (int)Math.Round(r.X * scale) - offX, (int)Math.Round(r.Y * scale) - offY, bmp.Width, bmp.Height);
                g.Restore(st);
            }

            // Dot when running, a wider bar for the front app; accent when it calls for you
            void Indicator(DockApp a, RectangleF r)
            {
                float v = a.Dot.Value;
                if (v < 0.02f) return;
                if (markClear) { IndicatorClear(a, r, v); return; }
                float focus = Ease.Clamp01(v - 1), cx = r.X + r.Width / 2, cy = barBottom - MarkUp;
                float w = 4 + 12 * focus, h = 3.6f;
                // Faint dot off glass, guarded on glass
                Color c = a.Attention ? (Glass || AppTint.Ratio(p.T.Accent, p.T.Bg) < 3 ? p.T.AccentText : p.T.Accent) : Ink.Mix(Ink.A(p.T.Text, Glass ? 0.8f : 0.62f), p.T.Text, focus);
                MarkDot(a, V2R(new RectangleF(cx - w / 2, cy - h / 2, w, h)), h / 2, Ink.A(c, Ease.Clamp01(v)));
            }

            // White numbers on it reach 4.77:1
            static readonly Color BadgeRed = Color.FromArgb(255, 217, 48, 37);

            // Unread count from Windows notifications
            void Badge(RectangleF r, int n, float k)
            {
                string s = n > 99 ? "99+" : n.ToString();
                var f = Ink.SmallSemi(11f);
                float h = 17, w = Math.Max(h, p.Measure(s, f) + 9);
                var b = new RectangleF(r.Right - w * 0.7f, r.Top - h * 0.28f, w, h);
                b = new RectangleF(b.X + b.Width * (1 - k) / 2, b.Y + b.Height * (1 - k) / 2, b.Width * k, b.Height * k);
                h *= k;
                f = Ink.SmallSemi(11f * k);
                p.FillRound(Inset(b, -1.2f), (h + 2.4f) / 2, Ink.A(Ink.Base.Bg, 0.55f));
                p.FillRound(b, h / 2, BadgeRed);
                p.TextCenter(s, f, Color.White, b.X + b.Width / 2, b.Y + h / 2);
            }

            void DrawTop()
            {
                RectangleF anchor;
                string id = keyMode ? keySel : hoverKey;
                string text = LabelFor(id, out anchor);
                float t = labelShow.Value;
                if (text.Length > 0 && !anchor.IsEmpty) AimLabel(id, text, anchor, t);
                if (t > 0.01f && labelText.Length > 0 && !labelAnchor.IsEmpty) DrawLabel(t);
                if (dragApp != null) DrawDragGhost();
            }

            string LabelFor(string id, out RectangleF anchor)
            {
                anchor = RectangleF.Empty;
                if (string.IsNullOrEmpty(id) || dragApp != null) return "";
                foreach (var s in slots)
                    if (s.Id == id && s.App != null)
                    {
                        anchor = s.Icon;
                        if (!VolShown(s.App)) return StateLabel(s.App);
                        return volLevel < 0 ? Lang.F("{0} · tidak bersuara", s.App.Name) : s.App.Name + " · " + (int)Math.Round(volLevel * 100) + "%";
                    }
                    else if (s.Id == id.Replace("sys:", "") && id.StartsWith("sys:", StringComparison.Ordinal))
                    {
                        anchor = s.Icon;
                        int gl = GroupIndex(s.Id);
                        if (gl >= 0) { var gs = isle.DockGroups(); return gl < gs.Count ? gs[gl].Name + " · " + gs[gl].Items.Count : ""; }
                        if (StackIndex(s.Id) >= 0) return StackTileLabel(s.Id);
                        return s.Id == "start" ? "Start" : s.Id == "search" ? Lang.T("Cari") : s.Id == "shelf" ? Lang.T("Rak") : s.Id == "downloads" || s.Id == "trash" ? StackLabel(s.Id) : Lang.T("Semua jendela");
                    }
                // Disk: free space only on hover
                if (id == "w_disk" && disks.Length > 0)
                    foreach (var kv in hits)
                        if (kv.Value == id) { anchor = kv.Key; return DiskLabel(); }
                // System: uptime only on hover
                if (id == "w_system")
                    foreach (var kv in hits)
                        if (kv.Value == id) { anchor = kv.Key; return Uptime.Label(); }
                foreach (var kv in hits)
                    if (kv.Value == id && id.StartsWith("tray:", StringComparison.Ordinal))
                    {
                        var ic = trayIcons.Find(x => "tray:" + x.Key == id);
                        if (ic != null && (ic.Version < 4 || ic.ShowTip)) { anchor = kv.Key; return FirstLine(ic.Tip); }
                    }
                return "";
            }

            static string FirstLine(string s)
            {
                int n = s.IndexOfAny(new[] { '\r', '\n' });
                return (n >= 0 ? s.Substring(0, n) : s).Trim();
            }

            // Label glides between icons, words swap at once
            RectangleF labelAnchor;
            string labelId;
            readonly Spring labelX = new Spring(0, 1, 1, 0.05f), labelW = new Spring(0, 1, 1, 0.05f);

            void AimLabel(string id, string text, RectangleF anchor, float t)
            {
                float w = Math.Min(420, p.Measure(text, Ink.Semi(12f)) + 22);
                // Clamp along the bar, not across
                float half = Vertical ? 13 : w / 2;
                float cx = Math.Max(half + 4, Math.Min(AlongDip - half - 4, anchor.X + anchor.Width / 2));
                bool hidden = t < 0.05f || labelAnchor.IsEmpty || Anim.Reduced;
                // Same icon, already arrived: follow magnification exactly
                bool follow = id == labelId && labelX.Settled && labelW.Settled;
                if (id != labelId && !hidden)
                {
                    Springs.Tune(labelX, 0.2f, 1f);
                    Springs.Tune(labelW, 0.2f, 1f);
                }
                labelX.Target = cx;
                labelW.Target = w;
                // New word: width fits at once, no ellipsis
                if (hidden || follow || text != labelText) labelW.Snap(w);
                if (hidden || follow) labelX.Snap(cx);
                if (id != labelId || hidden) labelAnchor = anchor;
                else labelAnchor = new RectangleF(labelAnchor.X, anchor.Y, labelAnchor.Width, anchor.Height);
                labelId = id;
                labelText = text;
            }

            void DrawLabel(float t)
            {
                var f = Ink.Semi(12f);
                float w = labelW.Value, h = 26, cx = labelX.Value;
                float bottom = labelAnchor.Y - 9 + (1 - t) * 5;
                var r = new RectangleF(cx - w / 2, bottom - h, w, h);
                if (Vertical)
                {
                    // Beside the icon, on the screen's side
                    var ar = V2R(labelAnchor);
                    float slide = (1 - t) * 5;
                    r = Pos == "left" ? new RectangleF(ar.Right + 9 - slide, cx - h / 2, w, h) : new RectangleF(ar.Left - 9 - w + slide, cx - h / 2, w, h);
                    cx = r.X + w / 2;
                }
                p.Alpha = t;
                p.FillRound(r, 9, Ink.A(Ink.Base.Bg, 0.9f));
                p.StrokeRound(r, 9, p.T.Line, 1f);
                p.Text(labelText, f, p.T.Text, cx, r.Y + h / 2, w - 22, StringAlignment.Center);
                // Level under the words while the wheel turns it
                var va = AppById(labelId);
                if (VolShown(va) && volLevel >= 0)
                {
                    var track = new RectangleF(r.X + 11, r.Bottom - 5, w - 22, 2);
                    p.FillRound(track, 1, Ink.A(p.T.Text, 0.18f));
                    p.FillRound(new RectangleF(track.X, track.Y, Math.Max(2, track.Width * volLevel), 2), 1, p.T.Text);
                }
                p.Alpha = 1;
            }

            bool StepLabel(float dt)
            {
                labelShow.Step(dt);
                labelX.Step(dt);
                labelW.Step(dt);
                if (labelShow.Settled && labelShow.Value < 0.01f) labelAnchor = RectangleF.Empty;
                return !labelShow.Settled || !labelX.Settled || !labelW.Settled;
            }

            // Tray, network and sound, battery, clock, the desktop sliver
            void DrawRight()
            {
                if (rightPill.IsEmpty) return;
                var r = rightPill;
                float x = r.X, top = PlateCy(r) - PlateH / 2;
                foreach (var ic in InlineTray())
                {
                    DrawTrayIcon(ic, new RectangleF(x, top, 26, PlateH));
                    x += 26;
                }
                if (OverflowTray().Count > 0)
                {
                    var cr = new RectangleF(x, top, 24, PlateH);
                    float hk = card != null && card.Kind == DockCard.TrayKind ? 1 : HotK("chev");
                    Hit(cr, "chev", ToggleTrayCard, null);
                    SpanPlate(cr, "chev", hk);
                    // Points up while closed, down while the grid is open
                    p.Icon(card != null && card.Kind == DockCard.TrayKind ? '\uE70D' : '\uE70E', 10f, Ink.Mix(p.T.Sub, p.T.Text, hk), cr.X + cr.Width / 2, cr.Y + cr.Height / 2);
                    x += 24;
                }
                DrawStatus(new RectangleF(x, top, StatusWidth(), PlateH));
                x += StatusWidth() + 4;
                DrawClock(new RectangleF(x, top, ClockWidth(), PlateH));
                if (!Vertical) return;
                Hit(new RectangleF(r.Right - 10, r.Y, 10 + PadX, r.Height), "desk", ShowDesktop, null);
                float dk = HotK("desk");
                float dx = r.Right + (PadX - PlateIn) / 2;
                if (dk > 0) g.DrawLine(p.P(Ink.A(p.T.Sub, dk), 1.2f), dx, r.Y + 13, dx, r.Bottom - 13);
            }

            // Show desktop: the screen's own corner
            void DrawDeskCorner()
            {
                if (Vertical || rightPill.IsEmpty) return;
                var desk = new RectangleF(AlongDip - 8, AcrossDip - 8, 8, 8);
                // Clear pixels let clicks through
                if (!Full) g.FillRectangle(p.B(GlassHold), desk);
                Hit(desk, "desk", ShowDesktop, null);
                float dk = HotK("desk");
                if (dk > 0) p.FillRound(new RectangleF(AlongDip - 6, AcrossDip - 6, 4, 4), 1.5f, Ink.A(p.T.Sub, dk));
            }

            // Hover plate faded by weight, press solid
            void SpanPlate(RectangleF r, string id, float hk)
            {
                if (pressId == id && hoverKey == id) p.FillRound(r, PlateR, p.T.FillPressed);
                else if (hk > 0) p.FillRound(r, PlateR, Ink.A(p.T.FillHover, hk));
            }

            void DrawTrayIcon(TrayIcon ic, RectangleF cell)
            {
                string id = "tray:" + ic.Key;
                Hit(cell, id, null, null);
                ic.Spot = ToScreen(cell);
                SpanPlate(cell, id, HotK(id));
                var bmp = tray != null ? tray.Picture(ic) : null;
                if (bmp == null) return;
                float s = 16;
                var dst = new RectangleF(cell.X + (cell.Width - s) / 2, cell.Y + (cell.Height - s) / 2, s, s);
                g.DrawImage(bmp, dst);
            }

            void DrawStatus(RectangleF r)
            {
                Hit(r, "status", delegate { ToggleSheet("quick"); }, null);
                SpanPlate(r, "status", HotK("status"));
                // The icon group, centred: Wi-Fi to the battery's cap
                float span = isle.hasBattery ? 76 : 33.8f;
                float cx = r.X + (r.Width - span) / 2 + 7.25f, cy = r.Y + r.Height / 2;
                var net = isle.net.Current;
                char netGlyph = !net.Any ? Ink.IcoNoNet : net.Wifi ? Ink.IcoWifi : '\uE839';
                p.Icon(netGlyph, 14.5f, net.Online || !net.Any ? p.T.Text : p.T.Sub, cx, cy);
                cx += 22;
                char volGlyph = isle.muted ? Ink.IcoMute : isle.vol < 0.01f ? Ink.IcoVol0 : isle.vol < 0.34f ? Ink.IcoVol1 : isle.vol < 0.67f ? Ink.IcoVol2 : Ink.IcoVol3;
                p.Icon(volGlyph, 14.5f, p.T.Text, cx, cy);
                if (isle.hasBattery)
                {
                    cx += 24;
                    p.Battery(cx - 9, cy, isle.battery / 100f, isle.battery <= 20 && !isle.onAc ? p.T.Negative : p.T.Text, isle.onAc);
                }
            }

            void DrawClock(RectangleF r)
            {
                Hit(RectangleF.FromLTRB(r.X - 4, r.Y, r.Right, r.Bottom), "clock", delegate { ToggleSheet("cal"); }, ClockMenu);
                SpanPlate(r, "clock", HotK("clock"));
                var now = DateTime.Now;
                float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
                p.TextCenter(Fmt.Clock(now), Ink.Semi(12.5f), p.T.Text, cx, cy - 7.25f);
                p.TextCenter(now.ToString("d MMM yyyy", Fmt.Id), Ink.Small(11f), p.T.Sub, cx, cy + 7.75f);
                // Messages waiting: a count, like the app badges
                if (isle.unread > 0) Badge(r, isle.unread, 1);
            }

            static void ShowDesktop() { ShellVerb("ToggleDesktop"); }

            // Explorer's own commands, no simulated keys
            static void ShellVerb(string verb)
            {
                try
                {
                    var t = Type.GetTypeFromProgID("Shell.Application");
                    object sh = Activator.CreateInstance(t);
                    t.InvokeMember(verb, BindingFlags.InvokeMethod, null, sh, null);
                    Marshal.ReleaseComObject(sh);
                }
                catch (Exception ex) { Log.Write("dock " + verb + ": " + ex.Message); }
            }

            // Live widgets in the left capsule
            void DrawLeft()
            {
                if (leftPill.IsEmpty) return;
                float x = leftPill.X;
                var want = LeftWidgets();
                foreach (var id in DockSpanIds)
                {
                    float s = WidgetShown(id);
                    if (s < 0.01f) { DropGhost(id); continue; }
                    bool here = want.Contains(id);
                    var r = new RectangleF(x, leftPill.Y + 6, WidgetW(id), leftPill.Height - 12);
                    x += (WidgetW(id) + 6) * s;
                    if (here && s > 0.995f)
                    {
                        DrawWidget(id, r);
                        widgetPx[id] = new Point((int)Math.Floor((r.X - 1 - leftPill.X) * scale) + SpanPad, (int)Math.Ceiling((r.Right + 1 - leftPill.X) * scale) + SpanPad);
                        continue;
                    }
                    // Arriving or leaving: fades while resizing
                    widgetPx.Remove(id);
                    var st = g.Save();
                    g.SetClip(new RectangleF(r.X - 1, leftPill.Y, (r.Width + 2) * s, leftPill.Height), CombineMode.Intersect);
                    if (here) { p.Alpha = s * s; DrawWidget(id, r); p.Alpha = 1; }
                    else DrawGhost(id, r, s * s);
                    g.Restore(st);
                }
            }

            // Leavers' last picture and bitmap columns
            readonly Dictionary<string, Bitmap> ghosts = new Dictionary<string, Bitmap>();
            readonly Dictionary<string, Point> widgetPx = new Dictionary<string, Point>();

            // Before a redraw, leavers keep their look
            void KeepGhosts(Bitmap old)
            {
                var want = LeftWidgets();
                foreach (var id in DockSpanIds)
                {
                    Point cols;
                    if (want.Contains(id)) { DropGhost(id); continue; }
                    if (ghosts.ContainsKey(id) || !widgetPx.TryGetValue(id, out cols)) continue;
                    widgetPx.Remove(id);
                    var at = Rectangle.Intersect(Rectangle.FromLTRB(cols.X, 0, cols.Y, old.Height), new Rectangle(0, 0, old.Width, old.Height));
                    if (at.Width > 0 && at.Height > 0) ghosts[id] = old.Clone(at, PixelFormat.Format32bppPArgb);
                }
            }

            void DropGhost(string id)
            {
                Bitmap b;
                if (!ghosts.TryGetValue(id, out b)) return;
                b.Dispose();
                ghosts.Remove(id);
            }

            void DropGhosts()
            {
                foreach (var b in ghosts.Values) b.Dispose();
                ghosts.Clear();
                widgetPx.Clear();
            }

            void DrawGhost(string id, RectangleF r, float alpha)
            {
                Bitmap b;
                if (!ghosts.TryGetValue(id, out b)) return;
                using (var ia = new ImageAttributes())
                {
                    ia.SetColorMatrix(new ColorMatrix { Matrix33 = Ease.Clamp01(alpha) });
                    var st = g.Save();
                    g.ResetTransform();
                    int dx = (int)Math.Floor((r.X - 1 - leftPill.X) * scale) + SpanPad;
                    g.DrawImage(b, new Rectangle(dx, 0, b.Width, b.Height), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel, ia);
                    g.Restore(st);
                }
            }

            void DrawWidget(string id, RectangleF r)
            {
                string hid = "w_" + id;
                float hk = HotK(hid);
                Action open = null;
                switch (id)
                {
                    case "clock": open = isle.islandOff ? (Action)delegate { ToggleSheet("cal", hid); } : delegate { isle.OpenFromDock(PageHome); }; break;
                    case "media": open = isle.islandOff ? null : (Action)delegate { isle.OpenFromDock(PageMusic); }; break;
                    case "ai": open = isle.islandOff ? null : (Action)delegate { isle.OpenFromDock(PageAgents); }; break;
                    case "timer": open = isle.islandOff ? (Action)delegate { ToggleSheet("quick", hid); } : delegate { isle.OpenFromDock(PageControl); }; break;
                    case "weather": open = delegate { ToggleSheet("weather"); }; break;
                    case "battery": open = isle.islandOff ? (Action)delegate { ToggleSheet("quick", hid); } : delegate { isle.OpenFromDock(PageControl); }; break;
                    case "system": open = delegate { Open("taskmgr.exe"); }; break;
                    case "disk": open = delegate { Open("shell:MyComputerFolder"); }; break;
                    case "net": open = delegate { Open("ms-settings:network-status"); }; break;
                    case "calendar": open = delegate { ToggleSheet("cal"); }; break;
                }
                Hit(r, hid, open, null);
                if (open != null && pressId == hid && hoverKey == hid) p.FillRound(r, 12, p.T.FillPressed);
                else if (open != null && hk > 0) p.FillRound(r, 12, Ink.A(p.T.Fill, hk));
                float cy = r.Y + r.Height / 2, x;
                switch (id)
                {
                    case "clock":
                        string hm = Fmt.Clock(DateTime.Now), day = DateTime.Now.ToString("ddd, d MMM", Fmt.Id);
                        x = Lead(r, 0, hm, Ink.Display(18f), day);
                        p.Text(hm, Ink.Display(18f), p.T.Text, x, cy - 7.75f, r.Right - 4 - x, StringAlignment.Near);
                        p.Text(day, Ink.Small(11f), p.T.Sub, x, cy + 10.25f, r.Right - 4 - x, StringAlignment.Near);
                        break;
                    case "media": DrawMedia(r, cy); break;
                    case "ai": DrawAi(r, cy); break;
                    case "timer":
                        x = Lead(r, 24.4f, Zeros(isle.TimerClock()), Ink.Semi(13.5f), isle.TimerLabel());
                        Ring(x - 19.2f, cy, 11, isle.TimerFraction(), isle.timerPaused);
                        TwoLines(r, x, cy, isle.TimerClock(), Ink.Semi(13.5f), isle.timerPaused ? p.T.Sub : p.T.Text, isle.TimerLabel());
                        break;
                    case "weather":
                        x = Lead(r, 17, isle.weather.Temp + "°", Ink.Semi(14f), WeatherWord(isle.weather.Code));
                        WeatherIcon(p, isle.weather.Code, x - 15.5f, cy, 17f, p.T.Text);
                        TwoLines(r, x, cy, isle.weather.Temp + "°", Ink.Semi(14f), p.T.Text, WeatherWord(isle.weather.Code));
                        break;
                    case "battery":
                        string state = isle.onAc ? Lang.T(isle.battery >= 100 ? "penuh" : "mengisi daya") : Lang.T("Baterai");
                        Color tone = isle.battery <= 20 && !isle.onAc ? p.T.Negative : p.T.Text;
                        x = Lead(r, 32.5f, Ink.Percent(isle.battery), Ink.Semi(14f), state);
                        p.Battery(x - 38.8f, cy, isle.battery / 100f, tone, isle.onAc);
                        TwoLines(r, x, cy, Ink.Percent(isle.battery), Ink.Semi(14f), tone, state);
                        break;
                    case "system":
                        Meter(r.X + 9, cy - 9, r.Width - 18, "CPU", cpuPct);
                        Meter(r.X + 9, cy + 9, r.Width - 18, "RAM", ramPct);
                        break;
                    case "disk": DrawDisks(r, cy); break;
                    case "net": DrawNet(r, cy); break;
                    case "calendar": DrawCalendar(r, cy); break;
                    default: DrawItemWidget(id, r, cy); break;
                }
            }

            // Running digits at one width: nothing shifts
            static string Zeros(string s)
            {
                var q = s.ToCharArray();
                for (int i = 0; i < q.Length; i++) if (q[i] >= '0' && q[i] <= '9') q[i] = '0';
                return new string(q);
            }

            // Centred mark and two lines
            float Lead(RectangleF r, float mark, string top, Font f, string under)
            {
                float text = Math.Max(p.Measure(top, f), p.Measure(under, Ink.Small(11f)));
                if (mark > 0) mark += 7;
                return r.X + mark + Math.Max(7, (r.Width - mark - text) / 2);
            }

            void TwoLines(RectangleF r, float x, float cy, string top, Font f, Color c, string under)
            {
                p.Text(top, f, c, x, cy - 7.5f, r.Right - 4 - x, StringAlignment.Near);
                p.Text(under, Ink.Small(11f), p.T.Sub, x, cy + 8.5f, r.Right - 4 - x, StringAlignment.Near);
            }

            // Date tile, then the next event today
            void DrawCalendar(RectangleF r, float cy)
            {
                var now = DateTime.Now;
                float th = Math.Min(34f, r.Height);
                var ev = isle.AgendaNow();
                string top = ev == null ? now.ToString("MMMM", Fmt.Id) : ev.Title;
                string under = ev == null ? now.Year.ToString(Fmt.Id) : now >= ev.Start ? Lang.F("sampai {0}", Fmt.Hm(ev.End)) : Fmt.Hm(ev.Start);
                float x = Lead(r, th, top, Ink.Semi(12.5f), under);
                var tile = new RectangleF(x - 7 - th, cy - th / 2, th, th);
                p.FillRound(tile, 9, p.T.Fill);
                float tx = tile.X + th / 2;
                p.TextCenter(now.ToString("ddd", Fmt.Id), Ink.SmallSemi(11f), p.T.Sub, tx, tile.Y + th * 0.3f);
                p.TextCenter(now.Day.ToString(Fmt.Id), Ink.Semi(13.5f), p.T.Text, tx, tile.Y + th * 0.69f);
                TwoLines(r, x, cy, top, Ink.Semi(12.5f), p.T.Text, under);
            }

            // Font has sun and cloud only
            public static void WeatherIcon(Painter p, int code, float cx, float cy, float size, Color c)
            {
                if (code == 0) { p.Icon('\uE706', size, c, cx, cy); return; }
                if (code == 45 || code == 48)
                {
                    var fog = p.P(c, Math.Max(1.2f, size / 13));
                    for (int i = 0; i < 3; i++)
                    {
                        float half = size * (i == 1 ? 0.42f : 0.32f), y = cy - size * 0.24f + i * size * 0.24f;
                        p.G.DrawLine(fog, cx - half, y, cx + half, y);
                    }
                    return;
                }
                bool storm = code >= 95, drizzle = code >= 51 && code <= 57, wet = storm || IsRain(code) || drizzle;
                if (!wet) { p.Icon('\uE753', size, c, cx, cy); return; }
                p.Icon('\uE753', size, c, cx, cy - size * 0.16f);
                var pen = p.P(c, Math.Max(1.2f, size / 13));
                float top = cy + size * 0.16f, bottom = cy + size * 0.42f;
                if (storm)
                {
                    float s = size;
                    p.G.DrawLines(pen, new[] { new PointF(cx + s * 0.06f, top), new PointF(cx - s * 0.08f, cy + s * 0.31f), new PointF(cx + s * 0.06f, cy + s * 0.31f), new PointF(cx - s * 0.08f, bottom + s * 0.04f) });
                    return;
                }
                for (int i = -1; i <= 1; i++)
                {
                    float x = cx + i * size * 0.22f;
                    if (drizzle) p.Circle(x, top + size * 0.12f, size / 18, c);
                    else p.G.DrawLine(pen, x + size * 0.05f, top, x - size * 0.05f, bottom);
                }
            }

            // Cover, title, and a play button that stays put
            void DrawMedia(RectangleF r, float cy)
            {
                var mi = isle.mediaInfo;
                var cover = new RectangleF(r.X + 5, cy - 18, 36, 36);
                if (mi.Cover != null) p.Image(mi.Cover, cover, 9);
                else p.FillRound(cover, 9, p.T.FillHover);
                float tx = cover.Right + 9, play = r.Right - 18;
                p.Text(mi.Title, Ink.Semi(12.5f), p.T.Text, tx, cy - 7.75f, play - 18 - tx, StringAlignment.Near);
                p.Text(mi.Artist.Length > 0 ? mi.Artist : mi.App, Ink.Small(11f), p.T.Sub, tx, cy + 8.25f, play - 18 - tx, StringAlignment.Near);
                var btn = new RectangleF(play - 14, cy - 14, 28, 28);
                Hit(btn, "w_play", delegate { isle.media.TogglePlay(); }, null);
                p.Circle(play, cy, 13 + HotK("w_play"), p.T.Text);
                if (mi.Playing) p.Pause(play, cy, 9.5f, p.T.Bg);
                else p.Play(play, cy, 10f, p.T.Bg);
            }

            // Highest quota as a ring; a busy agent fills its centre
            void DrawAi(RectangleF r, float cy)
            {
                float top = 0;
                string label = "";
                foreach (var q in isle.quotas)
                {
                    if (!QuotaShown(q)) continue;
                    for (int i = 0; i < q.W.Length; i++)
                        if (q.W[i].Has && q.W[i].Pct >= top) { top = q.W[i].Pct; label = WindowLabel(q.W[i], i); }
                }
                int busy = isle.BusyCount();
                string big = label.Length > 0 ? Ink.Percent((int)Math.Floor(top)) : Lang.F("{0} agen", busy);
                string small = busy > 0 ? Lang.F("{0} bekerja", busy) : label;
                float x = Lead(r, 26.4f, big, Ink.Semi(13.5f), small), at = x - 20.2f;
                Ring(at, cy, 12, top / 100f, false);
                if (busy > 0) p.Circle(at, cy, 4f, p.T.Accent);
                TwoLines(r, x, cy, big, Ink.Semi(13.5f), p.T.Text, small);
            }

            void Ring(float cx, float cy, float rad, float f, bool quiet)
            {
                var rect = new RectangleF(cx - rad, cy - rad, rad * 2, rad * 2);
                g.DrawEllipse(p.P(p.T.Line, 2.4f), rect);
                float sweep = 360f * Ease.Clamp01(f);
                if (sweep > 0.5f) g.DrawArc(p.P(quiet ? p.T.Sub : p.T.Progress, 2.4f), rect, -90, sweep);
            }

            // One bar per drive, stacked; free space waits for the hover label
            void DrawDisks(RectangleF r, float cy)
            {
                int n = disks.Length;
                float x = r.X + 11, w = r.Width - 22;
                float pitch = n <= 2 ? 16 : n == 3 ? 11 : 9, thick = n == 1 ? 5 : n <= 2 ? 4 : 3;
                var f = Ink.SmallSemi(n <= 2 ? 11f : 9.5f);
                float top = cy - pitch * (n - 1) / 2;
                for (int i = 0; i < n; i++)
                {
                    var d = disks[i];
                    float y = top + i * pitch, used = (float)(d.Total - d.Free) / d.Total;
                    p.Text(d.Name, f, p.T.Sub, x, y, 12, StringAlignment.Near);
                    var track = new RectangleF(x + 13, y - thick / 2, w - 13, thick);
                    p.FillRound(track, thick / 2, p.T.Line);
                    p.FillRound(new RectangleF(track.X, track.Y, Math.Max(thick, track.Width * used), thick), thick / 2, used >= 0.9f ? p.T.Negative : p.T.Progress);
                }
            }

            string DiskLabel()
            {
                var sb = new System.Text.StringBuilder();
                foreach (var d in disks)
                {
                    sb.Append(sb.Length == 0 ? Lang.T("Ruang kosong") + ": " : "  ·  ");
                    sb.Append(d.Name).Append(' ').Append(DiskText(d.Free));
                }
                return sb.ToString();
            }

            // Sparkline of the last minute, then down and up as number and small unit
            void DrawNet(RectangleF r, float cy)
            {
                // Room for three digits, whatever the speed
                float need = 56 + p.Measure("000", Ink.Semi(12.5f)) + p.Measure("MB/s", Ink.Small(10f));
                var box = new RectangleF(r.X + Math.Max(8, (r.Width - need) / 2), cy - 11, 34, 22);
                float peak = 1024 * 64;
                foreach (var v in netHist) if (v > peak) peak = v;
                int n = netHist.Length;
                var pts = new PointF[n + 2];
                for (int i = 0; i < n; i++)
                {
                    float v = netHist[(netHistAt + i) % n];
                    pts[i] = new PointF(box.X + box.Width * i / (n - 1), box.Bottom - box.Height * Math.Min(1, v / peak));
                }
                pts[n] = new PointF(box.Right, box.Bottom);
                pts[n + 1] = new PointF(box.X, box.Bottom);
                g.FillPolygon(p.B(Ink.A(p.T.Progress, 0.22f)), pts);
                var line = new PointF[n];
                Array.Copy(pts, line, n);
                g.DrawLines(p.P(p.T.Progress, 1.3f), line);
                float tx = box.Right + 10;
                Speed(tx, cy - 8.5f, r.Right - 6, true, netDown);
                Speed(tx, cy + 8.5f, r.Right - 6, false, netUp);
            }

            void Speed(float x, float cy, float right, bool down, double perSec)
            {
                string num, unit;
                if (perSec < 1024) { num = "0"; unit = "KB/s"; }
                else if (perSec < 1048576) { num = ((int)(perSec / 1024)).ToString(); unit = "KB/s"; }
                else { double mb = perSec / 1048576; num = mb.ToString(mb >= 10 ? "0" : "0.0", Fmt.Id); unit = "MB/s"; }
                float s = 3f, ax = x + 3;
                var pts = down
                    ? new[] { new PointF(ax - s, cy - 1.5f), new PointF(ax + s, cy - 1.5f), new PointF(ax, cy + s - 1) }
                    : new[] { new PointF(ax - s, cy + 1.5f), new PointF(ax + s, cy + 1.5f), new PointF(ax, cy - s + 1) };
                g.FillPolygon(p.B(down ? p.T.Text : p.T.Sub), pts);
                var nf = Ink.Semi(12.5f);
                float nw = p.Measure(num, nf);
                p.Text(num, nf, p.T.Text, x + 10, cy, nw + 2, StringAlignment.Near);
                p.Text(unit, Ink.Small(10f), p.T.Sub, x + 12 + nw, cy + 0.5f, Math.Max(4, right - x - 12 - nw), StringAlignment.Near);
            }

            // Whole gigabytes once there are ten or more
            static string DiskText(long bytes)
            {
                double gb = bytes / 1073741824.0;
                if (gb >= 1000) return (gb / 1024).ToString(gb >= 10240 ? "0" : "0.0", Fmt.Id) + " TB";
                return gb.ToString(gb >= 10 ? "0" : "0.0", Fmt.Id) + " GB";
            }

            void Meter(float x, float cy, float w, string name, int pct)
            {
                p.Text(name, Ink.SmallSemi(11f), p.T.Sub, x, cy, 30, StringAlignment.Near);
                p.TextRight(pct < 0 ? "–" : Ink.Percent(pct), Ink.SmallSemi(11f), p.T.Text, x + w, cy);
                var track = new RectangleF(x + 30, cy - 1.5f, w - 30 - 34, 3);
                p.FillRound(track, 1.5f, p.T.Line);
                if (pct > 0) p.FillRound(new RectangleF(track.X, track.Y, Math.Max(3, track.Width * pct / 100f), 3), 1.5f, pct >= 90 ? p.T.Negative : p.T.Progress);
            }
        }
    }
}
