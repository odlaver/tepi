using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Windows.UI.Composition;

namespace Tepi
{
    // Live glass right under a content window
    sealed class GlassPane : IDisposable
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hw, int attr, ref int value, int size);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hw, IntPtr after, int x, int y, int w, int h, int flags);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hw, int cmd);
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr hw, int key, byte alpha, int flags);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hw, int cmd);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int GetWindowLong(IntPtr hw, int index);
        const int NoSize = 0x1, NoMove = 0x2, NoZ = 0x4, NoActivate = 0x10, NoOwnerZ = 0x200, TopMost = 0x8;

        // Never hit, never activated
        sealed class Pane : NativeWindow
        {
            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x84) { m.Result = (IntPtr)(-1); return; }
                if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; }
                if (m.Msg == 0x02E0) { m.Result = IntPtr.Zero; return; }
                base.WndProc(ref m);
            }
        }

        // One look on one outline
        sealed class Skin
        {
            public ContainerVisual Root;
            public readonly List<Visual> Leaves = new List<Visual>();
            public CompositionEffectBrush Core;
            public SpriteVisual Veil, Glow;
            public CompositionColorGradientStop SheenEnd, BounceStart;
            public ShapeVisual Lit;
            public CompositionRadialGradientBrush Spot, SpotRim;
            public ContainerVisual Flare;
            public CompositionRadialGradientBrush[] Sparks;
            public InsetClip FlareClip;
            public System.Drawing.Color FlareInk;
        }

        // One outline; its box moves without a redraw
        sealed class Part
        {
            public ContainerVisual Root;
            public CompositionPathGeometry Outer, Inner;
            public Skin Skin;
            public Rectangle Box;
            public ulong Sum;
            public float Alpha = 1, Depth, Blur;
            public bool Shown;
        }

        readonly Compositor comp;
        readonly List<Part> parts = new List<Part>();
        readonly float scale, shine;
        readonly IntPtr above;
        readonly int born;
        GlassHost.ICompositionTarget target;
        ContainerVisual root;
        Pane pane;
        Rectangle bounds;
        GlassLook look;
        int used, focusMs;
        long focusAt;
        float focus = 1;
        bool gone, shown, onTop, lit;
        PointF light;

        public Rectangle Bounds { get { return bounds; } }
        public IntPtr Handle { get { return pane == null ? IntPtr.Zero : pane.Handle; } }

        // Shine scales the rim light
        public GlassPane(IntPtr above, Rectangle at, GlassLook look, float scale, float shine = 1)
        {
            this.above = above;
            this.look = look;
            this.scale = scale;
            this.shine = shine;
            comp = GlassHost.Rent();
            born = GlassHost.Born;
            try
            {
                pane = new Pane();
                pane.CreateHandle(new CreateParams
                {
                    Style = unchecked((int)0x80000000),
                    // Compositor-only, layered, click-through, no taskbar, no focus
                    ExStyle = 0x00200000 | 0x00080000 | 0x20 | 0x80 | 0x08000000,
                    X = at.X, Y = at.Y, Width = at.Width, Height = at.Height
                });
                SetLayeredWindowAttributes(pane.Handle, 0, 255, 2);
                int off = 1, none = unchecked((int)0xFFFFFFFE), square = 1;
                DwmSetWindowAttribute(pane.Handle, 2, ref off, 4);
                DwmSetWindowAttribute(pane.Handle, 34, ref none, 4);
                DwmSetWindowAttribute(pane.Handle, 33, ref square, 4);
                target = GlassHost.Target(pane.Handle);
                root = comp.CreateContainerVisual();
                root.RelativeSizeAdjustment = Vector2.One;
                // Smooth outlines; hard is the default
                root.BorderMode = CompositionBorderMode.Soft;
                target.Root = root;
                bounds = at;
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        // Window

        public void Place(Rectangle at)
        {
            if (gone || at == bounds) return;
            bounds = at;
            SetWindowPos(pane.Handle, IntPtr.Zero, at.X, at.Y, at.Width, at.Height, NoZ | NoActivate);
        }

        public void Show(bool on)
        {
            if (gone || on == shown) return;
            shown = on;
            if (on) Restack();
            ShowWindow(pane.Handle, on ? 4 : 0);
        }

        // Straight under the content, in the same band
        public void Restack()
        {
            if (gone || !shown) return;
            bool top = (GetWindowLong(above, -20) & TopMost) != 0;
            if (top != onTop)
            {
                onTop = top;
                SetWindowPos(pane.Handle, (IntPtr)(top ? -1 : -2), 0, 0, 0, 0, NoMove | NoSize | NoActivate | NoOwnerZ);
            }
            if (GetWindow(above, 2) != pane.Handle) SetWindowPos(pane.Handle, above, 0, 0, 0, 0, NoMove | NoSize | NoActivate | NoOwnerZ);
        }

        // Frame

        public void Begin()
        {
            used = 0;
            if (focusMs == 0) return;
            float k = (float)((Stopwatch.GetTimestamp() - focusAt) * 1000.0 / Stopwatch.Frequency / focusMs);
            if (k >= 1) focusMs = 0;
            focus = k >= 1 ? 1 : 0.2f + 0.8f * Ease.OutCubic(k);
        }

        // Backdrop slides out of focus as glass opens
        public void Condense(int ms)
        {
            if (gone || Anim.Reduced) return;
            focusMs = ms;
            focusAt = Stopwatch.GetTimestamp();
        }

        public bool Moving { get { return focusMs != 0; } }

        // Made before DWM restarted
        public bool Stale { get { return born != GlassHost.Born; } }

        // Glass inside outer; the ring sits between both outlines.
        // A second pair melts into the first. Depth 0 to 1 calms large glass
        public void Add(GraphicsPath outer, GraphicsPath inner, GraphicsPath outer2, GraphicsPath inner2, float k, float dx, float dy, float alpha, float depth)
        {
            if (gone) return;
            if (used == parts.Count) parts.Add(Make());
            var p = parts[used++];
            PathData a = outer.PathData, b = outer2 == null ? null : outer2.PathData;
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            Reach(a, k, dx, dy, ref x0, ref y0, ref x1, ref y1);
            if (b != null) Reach(b, k, dx, dy, ref x0, ref y0, ref x1, ref y1);
            var box = Rectangle.FromLTRB((int)Math.Floor(x0), (int)Math.Floor(y0), (int)Math.Ceiling(x1), (int)Math.Ceiling(y1));
            float ox = dx - box.X, oy = dy - box.Y;
            ulong sum = Sum(a, k, ox, oy, 14695981039346656037);
            if (b != null) sum = Sum(b, k, ox, oy, sum);
            if (p.Box.Location != box.Location) p.Root.Offset = new Vector3(box.X, box.Y, 0);
            if (p.Box.Size != box.Size)
            {
                p.Root.Size = new Vector2(box.Width, box.Height);
                Stops(p.Skin, box.Height);
            }
            p.Box = box;
            if (sum != p.Sum)
            {
                p.Sum = sum;
                Outline(p.Outer, a, b, k, ox, oy);
                if (look.Ring) Outline(p.Inner, inner.PathData, inner2 == null ? null : inner2.PathData, k, ox, oy);
            }
            if (alpha != p.Alpha) { p.Alpha = alpha; foreach (var v in p.Skin.Leaves) v.Opacity = alpha; p.Depth = -1; }
            if (depth != p.Depth) { p.Depth = depth; Deepen(p); }
            float blur = look.Blur * scale * (1 + 0.7f * depth) * focus;
            if (Math.Abs(blur - p.Blur) > (focusMs != 0 ? 0.2f : 0.05f)) { p.Blur = blur; p.Skin.Core.Properties.InsertScalar("Soft.BlurAmount", blur); }
            if (!p.Shown) { p.Shown = true; p.Root.IsVisible = true; }
        }

        // Parts not drawn this frame disappear
        public void End()
        {
            for (int i = used; i < parts.Count; i++)
                if (parts[i].Shown) { parts[i].Shown = false; parts[i].Root.IsVisible = false; }
            if (lit) Aim();
        }

        void Deepen(Part p)
        {
            float v = p.Depth * look.Deep * p.Alpha;
            p.Skin.Veil.IsVisible = v > 0.004f;
            p.Skin.Veil.Opacity = v;
        }

        static void Reach(PathData d, float k, float dx, float dy, ref float x0, ref float y0, ref float x1, ref float y1)
        {
            foreach (var p in d.Points)
            {
                float x = p.X * k + dx, y = p.Y * k + dy;
                if (x < x0) x0 = x;
                if (x > x1) x1 = x;
                if (y < y0) y0 = y;
                if (y > y1) y1 = y;
            }
        }

        // Outline fingerprint, at 1/32 px
        static ulong Sum(PathData d, float k, float dx, float dy, ulong h)
        {
            foreach (var p in d.Points)
            {
                h = (h ^ (uint)(int)Math.Round((p.X * k + dx) * 32)) * 1099511628211;
                h = (h ^ (uint)(int)Math.Round((p.Y * k + dy) * 32)) * 1099511628211;
            }
            return h;
        }

        static void Outline(CompositionPathGeometry into, PathData a, PathData b, float k, float dx, float dy)
        {
            var g = GlassGeo.From(a, k, dx, dy);
            if (b != null) g = GlassGeo.Union(g, GlassGeo.From(b, k, dx, dy));
            into.Path = new CompositionPath(g);
            g.Dispose();
        }

        // Layers

        Part Make()
        {
            var p = new Part { Root = comp.CreateContainerVisual(), Outer = comp.CreatePathGeometry(), Inner = comp.CreatePathGeometry() };
            p.Root.Clip = comp.CreateGeometricClip(p.Outer);
            p.Root.IsVisible = false;
            Dress(p);
            root.Children.InsertAtTop(p.Root);
            return p;
        }

        void Dress(Part p)
        {
            var s = new Skin { Root = comp.CreateContainerVisual() };
            s.Root.RelativeSizeAdjustment = Vector2.One;
            var core = look.Ring ? comp.CreateGeometricClip(p.Inner) : null;
            if (look.Ring) Layer(s, look.Edge(comp, scale), null);
            s.Core = look.Body(comp, scale);
            Layer(s, s.Core, core);
            s.Veil = comp.CreateSpriteVisual();
            s.Veil.RelativeSizeAdjustment = Vector2.One;
            s.Veil.Brush = comp.CreateColorBrush(Windows.UI.Color.FromArgb(255, look.Veil.R, look.Veil.G, look.Veil.B));
            if (core != null) s.Veil.Clip = comp.CreateGeometricClip(p.Inner);
            s.Veil.IsVisible = false;
            s.Root.Children.InsertAtTop(s.Veil);
            // Light from above, a little back from below
            var fall = comp.CreateLinearGradientBrush();
            fall.StartPoint = new Vector2(0, 0);
            fall.EndPoint = new Vector2(0, 1);
            fall.ColorStops.Add(comp.CreateColorGradientStop(0, White(look.Sheen)));
            fall.ColorStops.Add(s.SheenEnd = comp.CreateColorGradientStop(0.5f, White(0)));
            fall.ColorStops.Add(s.BounceStart = comp.CreateColorGradientStop(0.7f, White(0)));
            fall.ColorStops.Add(comp.CreateColorGradientStop(1, White(look.Bounce)));
            Layer(s, fall, null);
            var lines = comp.CreateShapeVisual();
            lines.RelativeSizeAdjustment = Vector2.One;
            s.Root.Children.InsertAtTop(lines);
            s.Leaves.Add(lines);
            if (look.Inner > 0) Stroke(lines, p.Inner, comp.CreateColorBrush(Windows.UI.Color.FromArgb((byte)look.Inner, 0, 0, 0)), 2.4f);
            // Rim: brightest where the light lands
            var rim = comp.CreateLinearGradientBrush();
            rim.StartPoint = new Vector2(0.12f, 0);
            rim.EndPoint = new Vector2(0.88f, 1);
            rim.ColorStops.Add(comp.CreateColorGradientStop(0, White((int)(look.RimTop * shine))));
            rim.ColorStops.Add(comp.CreateColorGradientStop(0.36f, White((int)(look.RimSide * shine))));
            rim.ColorStops.Add(comp.CreateColorGradientStop(0.68f, White((int)(look.RimSide * 0.75f * shine))));
            rim.ColorStops.Add(comp.CreateColorGradientStop(1, White((int)(look.RimLip * shine))));
            // Half the stroke falls outside the clip
            Stroke(lines, p.Outer, rim, 2.3f);
            Stops(s, p.Box.Height);
            p.Skin = s;
            p.Blur = 0;
            p.Root.Children.InsertAtTop(s.Root);
        }

        void Layer(Skin s, CompositionBrush brush, CompositionClip clip)
        {
            var v = comp.CreateSpriteVisual();
            v.RelativeSizeAdjustment = Vector2.One;
            v.Brush = brush;
            if (clip != null) v.Clip = clip;
            s.Root.Children.InsertAtTop(v);
            s.Leaves.Add(v);
        }

        void Stroke(ShapeVisual into, CompositionGeometry shape, CompositionBrush brush, float width)
        {
            var line = comp.CreateSpriteShape(shape);
            line.StrokeThickness = width * scale;
            line.StrokeBrush = brush;
            into.Shapes.Add(line);
        }

        static Windows.UI.Color White(int a) { return Windows.UI.Color.FromArgb((byte)Math.Max(0, Math.Min(255, a)), 255, 255, 255); }

        // Light bands keep their size on any height
        void Stops(Skin s, int h)
        {
            if (h <= 0) return;
            s.SheenEnd.Offset = Math.Min(0.62f, 56 * scale / h);
            s.BounceStart.Offset = 1 - Math.Min(0.36f, 26 * scale / h);
        }

        // Swapped in one frame: the ink on top changes at once too
        public void Relook(GlassLook next)
        {
            if (gone || ReferenceEquals(next, look)) return;
            look = next;
            foreach (var p in parts)
            {
                var old = p.Skin;
                Dress(p);
                foreach (var v in p.Skin.Leaves) v.Opacity = p.Alpha;
                p.Depth = -1;
                p.Sum = 0;
                p.Root.Children.Remove(old.Root);
                old.Root.Dispose();
            }
            if (lit) foreach (var p in parts) Fade(p, true);
        }

        // Pointer light

        // Window pixels; the compositor draws it alone
        public void Light(PointF at)
        {
            if (gone || !GlassHost.CanLight || (lit && at == light)) return;
            light = at;
            if (!lit) { lit = true; foreach (var p in parts) Fade(p, true); }
            Aim();
        }

        public void Dim()
        {
            if (gone || !lit) return;
            lit = false;
            foreach (var p in parts) Fade(p, false);
        }

        void Aim()
        {
            foreach (var p in parts)
            {
                if (!p.Shown) continue;
                if (p.Skin.Glow == null) Fade(p, true);
                var at = new Vector2(light.X - p.Box.X, light.Y - p.Box.Y);
                p.Skin.Spot.EllipseCenter = at;
                p.Skin.SpotRim.EllipseCenter = at;
            }
        }

        void Fade(Part p, bool on)
        {
            var s = p.Skin;
            if (s.Glow == null)
            {
                if (!on) return;
                s.Glow = comp.CreateSpriteVisual();
                s.Glow.RelativeSizeAdjustment = Vector2.One;
                s.Glow.Brush = s.Spot = Lamp(look.Glow, 120);
                s.Glow.Opacity = 0;
                s.Root.Children.InsertAtTop(s.Glow);
                s.Lit = comp.CreateShapeVisual();
                s.Lit.RelativeSizeAdjustment = Vector2.One;
                s.Lit.Opacity = 0;
                Stroke(s.Lit, p.Outer, s.SpotRim = Lamp(235, 84), 2.8f);
                s.Root.Children.InsertAtTop(s.Lit);
            }
            var ease = comp.CreateScalarKeyFrameAnimation();
            ease.InsertKeyFrame(1, on ? 1 : 0);
            ease.Duration = TimeSpan.FromMilliseconds(on ? 140 : 260);
            s.Glow.StartAnimation("Opacity", ease);
            s.Lit.StartAnimation("Opacity", ease);
        }

        CompositionRadialGradientBrush Lamp(int alpha, float reach) { return Lamp(System.Drawing.Color.White, alpha, reach); }

        CompositionRadialGradientBrush Lamp(System.Drawing.Color c, int alpha, float reach)
        {
            var g = comp.CreateRadialGradientBrush();
            g.MappingMode = CompositionMappingMode.Absolute;
            g.EllipseRadius = new Vector2(reach * scale, reach * scale);
            Func<int, Windows.UI.Color> ink = a => Windows.UI.Color.FromArgb((byte)Math.Max(0, Math.Min(255, a)), c.R, c.G, c.B);
            g.ColorStops.Add(comp.CreateColorGradientStop(0, ink(alpha)));
            g.ColorStops.Add(comp.CreateColorGradientStop(0.45f, ink(alpha * 2 / 5)));
            g.ColorStops.Add(comp.CreateColorGradientStop(1, ink(0)));
            return g;
        }

        // Travelling light

        bool flaring;

        // Two lights inside the first outline's rim; strength 0 ends it.
        // Off: the sides resting on the screen edge stay dark
        public void Flare(PointF a, PointF b, System.Drawing.Color c, float strength, Padding off)
        {
            if (gone || parts.Count == 0 || (strength <= 0 && !flaring)) return;
            flaring = strength > 0;
            var p = parts[0];
            var s = p.Skin;
            if (s.Flare == null || s.FlareInk != c)
            {
                if (!flaring) return;
                if (s.Flare != null) { s.Root.Children.Remove(s.Flare); s.Flare.Dispose(); }
                Kindle(p, c);
            }
            s.Flare.Opacity = strength;
            s.Flare.IsVisible = flaring;
            s.FlareClip.LeftInset = off.Left;
            s.FlareClip.TopInset = off.Top;
            s.FlareClip.RightInset = off.Right;
            for (int i = 0; i < s.Sparks.Length; i++)
            {
                var at = i % 2 == 0 ? a : b;
                s.Sparks[i].EllipseCenter = new Vector2(at.X - p.Box.X, at.Y - p.Box.Y);
            }
        }

        // Spill on the body, colour in the ring, white heart
        void Kindle(Part p, System.Drawing.Color c)
        {
            var s = p.Skin;
            s.FlareInk = c;
            s.Flare = comp.CreateContainerVisual();
            s.Flare.RelativeSizeAdjustment = Vector2.One;
            s.Sparks = new[] { Lamp(c, 60, 90), Lamp(c, 60, 90), Lamp(c, 255, 84), Lamp(c, 255, 84), Lamp(230, 34), Lamp(230, 34) };
            for (int i = 0; i < 2; i++)
            {
                var spill = comp.CreateSpriteVisual();
                spill.RelativeSizeAdjustment = Vector2.One;
                spill.Brush = s.Sparks[i];
                s.Flare.Children.InsertAtTop(spill);
            }
            var lines = comp.CreateShapeVisual();
            lines.RelativeSizeAdjustment = Vector2.One;
            for (int i = 2; i < 6; i++) Stroke(lines, p.Outer, s.Sparks[i], i < 4 ? 9 : 4);
            lines.Clip = s.FlareClip = comp.CreateInsetClip();
            s.Flare.Children.InsertAtTop(lines);
            s.Root.Children.InsertAtTop(s.Flare);
        }

        public void Dispose()
        {
            if (gone) return;
            gone = true;
            if (target != null)
            {
                try { target.Root = null; } catch (Exception) { }
                Marshal.ReleaseComObject(target);
                target = null;
            }
            // Visuals of a dead DWM may refuse
            try
            {
                foreach (var p in parts) p.Root.Dispose();
                if (root != null) root.Dispose();
            }
            catch (Exception ex) { Log.Write("glass: " + ex.Message); }
            parts.Clear();
            root = null;
            if (pane != null) { pane.DestroyHandle(); pane = null; }
            GlassHost.Return(born);
        }
    }
}
