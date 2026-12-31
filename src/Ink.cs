using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace Tepi
{
    // Monochrome tokens; Base/Flip swap inverts
    class Tone
    {
        // Labels: primary, secondary, tertiary; fills and separator
        public Color Bg, Text, Sub, Faint, Fill, FillHover, Line;
        // Disabled ink and tracks; held module
        public Color Quaternary, FillPressed;
        // Quiet but readable text: 4.5:1 on Bg, unlike Faint
        public Color Hint;
        // Module light: top glow, bottom lip
        public Color Highlight, Lip;
        // Accent: pill, bars, progress; ink on top of it
        public Color Accent, OnAccent, Progress;
        // Accent as text or icon: 4.5:1
        public Color AccentText;
        // Semantic: done, failed, heads-up
        public Color Positive, Negative, Warning;

        public bool IsDark { get { return Bg.R + Bg.G + Bg.B < 384; } }

        // Least ink reading 4.5:1 here
        static Color Readable(Color text, Color bg, Color fill)
        {
            bg = Color.FromArgb(255, bg.R, bg.G, bg.B);
            var module = Ink.Over(fill, bg);
            int a = 100;
            for (; a < 255; a += 6)
            {
                var ink = Color.FromArgb(a, text.R, text.G, text.B);
                if (AppTint.Ratio(Ink.Over(ink, bg), bg) >= TextLook.GlassNeed && AppTint.Ratio(Ink.Over(ink, module), module) >= TextLook.GlassNeed) break;
            }
            return Color.FromArgb(Math.Min(255, a), text.R, text.G, text.B);
        }

        // Accent pulled toward text until legible
        public static Color Legible(Color accent, Color text, Color bg, Color fill)
        {
            bg = Color.FromArgb(255, bg.R, bg.G, bg.B);
            var module = Ink.Over(fill, bg);
            var c = Color.FromArgb(255, accent.R, accent.G, accent.B);
            for (int i = 1; i <= 10 && (AppTint.Ratio(c, bg) < 4.5 || AppTint.Ratio(c, module) < 4.5); i++) c = Ink.Mix(Color.FromArgb(255, accent.R, accent.G, accent.B), Color.FromArgb(255, text.R, text.G, text.B), i / 10f);
            return c;
        }

        public Tone Copy() { return (Tone)MemberwiseClone(); }

        public static Tone Dark()
        {
            return Defaults(new Tone
            {
                Bg = Color.FromArgb(255, 0, 0, 0),
                Text = Color.FromArgb(255, 245, 245, 247),
                Sub = Color.FromArgb(TextLook.SubAlpha, 245, 245, 247),
                Faint = Color.FromArgb(TextLook.FaintAlpha, 245, 245, 247),
                Fill = Color.FromArgb(18, 255, 255, 255),
                FillHover = Color.FromArgb(28, 255, 255, 255),
                Line = Color.FromArgb(23, 255, 255, 255),
            });
        }

        static Tone Defaults(Tone t)
        {
            t.Accent = t.Text;
            t.OnAccent = t.Bg;
            t.Progress = t.Sub;
            bool dark = t.IsDark;
            t.Positive = dark ? Color.FromArgb(255, 110, 200, 140) : Color.FromArgb(255, 28, 128, 70);
            t.Negative = dark ? Color.FromArgb(255, 240, 120, 120) : Color.FromArgb(255, 190, 50, 50);
            t.Warning = dark ? Color.FromArgb(255, 236, 184, 92) : Color.FromArgb(255, 150, 96, 0);
            Derive(t);
            return t;
        }

        // Inks that follow text and fill
        public static void Derive(Tone t)
        {
            bool dark = t.IsDark;
            var sub = TextLook.Lift(t.Sub, t.Text, t.Bg, t.FillHover, TextLook.Need);
            if (t.Progress == t.Sub) t.Progress = sub;
            t.Sub = sub;
            t.Quaternary = Ink.A(t.Text, 0.18f);
            t.Hint = Readable(t.Text, t.Bg, t.FillHover);
            t.AccentText = Legible(t.Accent, t.Text, t.Bg, t.FillHover);
            t.FillPressed = Ink.A(t.Fill, dark ? 0.57f : 2.2f);
            t.Highlight = dark ? Color.FromArgb(23, 255, 255, 255) : Color.FromArgb(110, 255, 255, 255);
            t.Lip = dark ? Color.FromArgb(16, 255, 255, 255) : Color.FromArgb(150, 255, 255, 255);
        }

        public static Tone Paper()
        {
            return Defaults(new Tone
            {
                Bg = Color.FromArgb(255, 245, 245, 245),
                Text = Color.FromArgb(255, 12, 12, 14),
                Sub = Color.FromArgb(TextLook.SubAlpha, 12, 12, 14),
                Faint = Color.FromArgb(TextLook.FaintAlpha, 12, 12, 14),
                Fill = Color.FromArgb(14, 0, 0, 0),
                FillHover = Color.FromArgb(24, 0, 0, 0),
                Line = Color.FromArgb(24, 0, 0, 0),
            });
        }
    }

    // Vector symbols drawn as cached paths
    enum Sym { Play, Pause, Next, Prev, Stop, Check, Plus, Minus, Xmark, ChevronDown, ChevronUp, ChevronRight }

    static class Ink
    {
        public static Tone Base = Tone.Dark(), Flip = Tone.Paper();
        public static bool Light;

        static Color? accent;
        // Theme pack colors; "card." keys style the light cards
        static Dictionary<string, string> pack = new Dictionary<string, string>();

        public static void SetPack(Dictionary<string, string> colors) { pack = colors ?? new Dictionary<string, string>(); }

        // Pack sets this colour itself
        public static bool Packed(string key) { return pack.ContainsKey(key); }

        static void Override(Tone t, string prefix)
        {
            Color c;
            if (Hex(prefix + "bg", out c)) t.Bg = c;
            if (Hex(prefix + "text", out c)) t.Text = c;
            if (Hex(prefix + "sub", out c)) t.Sub = c;
            if (Hex(prefix + "faint", out c)) t.Faint = c;
            if (Hex(prefix + "fill", out c)) t.Fill = c;
            if (Hex(prefix + "fillHover", out c)) t.FillHover = c;
            if (Hex(prefix + "line", out c)) t.Line = c;
            if (Hex(prefix + "accent", out c)) t.Accent = t.Progress = c;
            if (Hex(prefix + "onAccent", out c)) t.OnAccent = c;
            if (Hex(prefix + "progress", out c)) t.Progress = c;
            if (Hex(prefix + "positive", out c)) t.Positive = c;
            if (Hex(prefix + "negative", out c)) t.Negative = c;
            if (Hex(prefix + "warning", out c)) t.Warning = c;
            Tone.Derive(t);
            if (Hex(prefix + "quaternary", out c)) t.Quaternary = c;
            if (Hex(prefix + "fillPressed", out c)) t.FillPressed = c;
            if (Hex(prefix + "highlight", out c)) t.Highlight = c;
            if (Hex(prefix + "lip", out c)) t.Lip = c;
        }

        // "#RRGGBB" or "#AARRGGBB"
        static bool Hex(string key, out Color c)
        {
            c = Color.Empty;
            string v;
            if (!pack.TryGetValue(key, out v) || v.Length < 7 || v[0] != '#') return false;
            uint n;
            if (!uint.TryParse(v.Substring(1), System.Globalization.NumberStyles.HexNumber, null, out n)) return false;
            c = v.Length == 9 ? Color.FromArgb((int)(n >> 24), (int)((n >> 16) & 255), (int)((n >> 8) & 255), (int)(n & 255)) : Color.FromArgb(255, (int)((n >> 16) & 255), (int)((n >> 8) & 255), (int)(n & 255));
            return true;
        }

        // Bumped on look change; caches compare
        public static int Epoch;

        public static void Apply(bool light)
        {
            Epoch++;
            Light = light;
            // Built whole, then published: other threads read
            var b = light ? Tone.Paper() : Tone.Dark();
            var f = light ? Tone.Dark() : Tone.Paper();
            foreach (var t in new[] { b, f }) { t.Accent = t.Text; t.OnAccent = t.Bg; t.Progress = t.Sub; }
            if (accent.HasValue)
            {
                var c = accent.Value;
                b.Accent = b.Progress = c;
                // Dark ink on light accents
                b.OnAccent = c.R * 0.299 + c.G * 0.587 + c.B * 0.114 > 150 ? Color.FromArgb(255, 10, 10, 10) : Color.FromArgb(255, 250, 250, 250);
            }
            Override(b, "");
            Override(f, "card.");
            Base = b;
            Flip = f;
        }

        // "#RRGGBB", or empty for monochrome
        public static void SetAccent(string hex)
        {
            accent = null;
            if (hex != null && hex.Length == 7 && hex[0] == '#')
            {
                int v;
                if (int.TryParse(hex.Substring(1), System.Globalization.NumberStyles.HexNumber, null, out v))
                    accent = Color.FromArgb(255, (v >> 16) & 255, (v >> 8) & 255, v & 255);
            }
            Apply(Light);
        }

        // Segoe Fluent Icons code points
        public const char IcoMic = '\uE720', IcoCam = '\uE714', IcoWifi = '\uE701', IcoBolt = '\uE945', IcoBell = '\uEA8F';
        public const char IcoVol0 = '\uE992', IcoVol1 = '\uE993', IcoVol2 = '\uE994', IcoVol3 = '\uE995', IcoMute = '\uE74F';
        public const char IcoCalendar = '\uE787', IcoRefresh = '\uE72C', IcoLock = '\uE72E', IcoGlobe = '\uE774', IcoPlug = '\uE83E';
        public const char IcoNoNet = '\uF384', IcoTerminal = '\uE756', IcoOpen = '\uE8A7';
        public const char IcoBluetooth = '\uE702', IcoQuiet = '\uE708', IcoHide = '\uED1A', IcoSun = '\uE706', IcoTimer = '\uE916';

        // GDI+ samples gradients at build size
        public const float GradientSpan = 1024;
        // Lifts text so caps centre on cy
        public const float CapLift = 0.05f;

        // Spacing scale, 1x px
        public const float Sp4 = 4, Sp8 = 8, Sp12 = 12, Sp16 = 16, Sp20 = 20, Sp24 = 24, Sp32 = 32;
        // Concentric radii: shell, module, control
        public const float RadiusShell = 32, RadiusModule = 20, RadiusControl = 12;
        // Module grid: shell inset, gap, inner padding
        public const float ModuleInset = 12, ModuleGap = 10, ModulePad = 16;

        const int FDisplay = 0, FText = 1, FSemi = 2, FSmall = 3, FMono = 4, FIcons = 5, FSmallSemi = 6, FBold = 7, FTextBold = 8, FSmallBold = 9;
        static readonly string[] families = new string[10];

        public static string MenuFamily { get { return families[TextLook.Bold ? FSemi : FText]; } }
        public static string IconFamily { get { return families[FIcons]; } }
        // Integer keys: no string per lookup
        static readonly Dictionary<int, Font> fonts = new Dictionary<int, Font>();

        public static void Init()
        {
            HashSet<string> have;
            using (var installed = new InstalledFontCollection())
                have = new HashSet<string>(Array.ConvertAll(installed.Families, fam => fam.Name), StringComparer.OrdinalIgnoreCase);
            families[FDisplay] = Pick(have, "Segoe UI Variable Display Semib", "Segoe UI Semibold", "Segoe UI");
            families[FText] = Pick(have, "Segoe UI Variable Text", "Segoe UI");
            families[FSemi] = Pick(have, "Segoe UI Variable Text Semibold", "Segoe UI Semibold", "Segoe UI");
            families[FSmall] = Pick(have, "Segoe UI Variable Small", "Segoe UI");
            families[FMono] = Pick(have, "Cascadia Mono", "Consolas", "Courier New");
            families[FIcons] = Pick(have, "Segoe Fluent Icons", "Segoe MDL2 Assets", "Segoe UI Symbol");
            families[FSmallSemi] = Pick(have, "Segoe UI Variable Small Semibol", "Segoe UI Semibold", "Segoe UI");
            families[FBold] = Pick(have, "Segoe UI Variable Display", "Segoe UI");
            families[FTextBold] = families[FText];
            families[FSmallBold] = families[FSmall];
        }

        // First installed, else the system UI font
        static string Pick(HashSet<string> have, params string[] names)
        {
            int i = Array.FindIndex(names, have.Contains);
            return i >= 0 ? names[i] : System.Drawing.SystemFonts.MessageBoxFont.FontFamily.Name;
        }

        public static Font Display(float px) { return Get(FDisplay, px); }
        public static Font Text(float px) { return Get(FText, px); }
        public static Font Semi(float px) { return Get(FSemi, px); }
        public static Font DisplayBold(float px) { return Get(FBold, px); }
        public static Font Small(float px) { return Get(FSmall, px); }
        public static Font SmallSemi(float px) { return Get(FSmallSemi, px); }
        public static Font Mono(float px) { return Get(FMono, px); }
        public static Font Icons(float px) { return Get(FIcons, px); }

        // Type scale roles
        public static Font Hero { get { return Get(FDisplay, 40f); } }
        public static Font Title1 { get { return Get(FDisplay, 22f); } }
        public static Font Title2 { get { return Get(FSemi, 17f); } }
        public static Font Headline { get { return Get(FSemi, 14.5f); } }
        public static Font Body { get { return Get(FText, 13.5f); } }
        public static Font Callout { get { return Get(FText, 12.5f); } }
        public static Font Caption { get { return Get(FSmall, 11f); } }

        // One step heavier
        static int Heavier(int family)
        {
            switch (family)
            {
                case FText: return FSemi;
                case FSmall: return FSmallSemi;
                case FSemi: return FTextBold;
                case FSmallSemi: return FSmallBold;
                default: return family;
            }
        }

        static Font Get(int family, float px)
        {
            // Small text only; headings keep their size
            if (px <= 15 && family != FIcons && family != FMono && family != FDisplay && family != FBold) px *= TextLook.Size;
            if (TextLook.Bold) family = Heavier(family);
            int key = family * 100000 + (int)Math.Round(px * 10);
            Font made;
            if (fonts.TryGetValue(key, out made)) return made;
            made = new Font(families[family] ?? "Segoe UI", px, family >= FBold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
            fonts.Add(key, made);
            return made;
        }

        // One-char strings, made once
        static readonly Dictionary<char, string> chars = new Dictionary<char, string>();

        public static string Str(char c)
        {
            string s;
            if (!chars.TryGetValue(c, out s)) { s = c.ToString(); chars[c] = s; }
            return s;
        }

        // Glyph ink centred, not its em box
        static readonly Dictionary<long, PointF> nudges = new Dictionary<long, PointF>();
        static readonly Dictionary<long, SizeF> halves = new Dictionary<long, SizeF>();
        static StringFormat nudgeFormat;

        // Half a glyph's ink
        public static float IconHalf(char glyph, float px) { return HalfInk(glyph, px).Width; }
        public static float IconHalfTall(char glyph, float px) { return HalfInk(glyph, px).Height; }

        static SizeF HalfInk(char glyph, float px)
        {
            IconNudge(glyph, px);
            SizeF half;
            return halves.TryGetValue(IconKey(glyph, px), out half) ? half : new SizeF(px / 2, px / 2);
        }

        // Speaker glyphs share one centre: no jump
        static char IconShape(char glyph) { return (glyph >= IcoVol0 && glyph <= IcoVol3) || glyph == IcoMute ? IcoVol3 : glyph; }

        static long IconKey(char glyph, float px) { return ((long)IconShape(glyph) << 24) | (long)Math.Round(px * 8); }

        public static PointF IconNudge(char glyph, float px)
        {
            char shape = IconShape(glyph);
            long key = IconKey(glyph, px);
            PointF n;
            if (nudges.TryGetValue(key, out n)) return n;
            if (nudgeFormat == null)
            {
                nudgeFormat = (StringFormat)StringFormat.GenericTypographic.Clone();
                nudgeFormat.FormatFlags |= StringFormatFlags.NoWrap;
                nudgeFormat.Alignment = StringAlignment.Center;
                nudgeFormat.LineAlignment = StringAlignment.Center;
            }
            try
            {
                using (var fam = new FontFamily(IconFamily))
                using (var path = new GraphicsPath())
                {
                    path.AddString(Str(shape), fam, 0, px, new RectangleF(-px, -px, px * 2, px * 2), nudgeFormat);
                    var r = path.GetBounds();
                    n = r.Width > 0 ? new PointF(-(r.X + r.Width / 2), -(r.Y + r.Height / 2)) : PointF.Empty;
                    if (r.Width > 0) halves[key] = new SizeF(r.Width / 2, r.Height / 2);
                }
            }
            catch (Exception) { n = PointF.Empty; }
            nudges[key] = n;
            return n;
        }

        // Fonts are cached: compare by reference, skip GDI+ name lookups
        internal sealed class SameFont : IEqualityComparer<Font>
        {
            public bool Equals(Font a, Font b) { return ReferenceEquals(a, b); }
            public int GetHashCode(Font f) { return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(f); }
        }

        static readonly Dictionary<Font, float> capShifts = new Dictionary<Font, float>(new SameFont()), capHalves = new Dictionary<Font, float>(new SameFont()), ascents = new Dictionary<Font, float>(new SameFont());

        // Half a capital's height
        public static float CapHalf(Font f)
        {
            CapShift(f);
            float half;
            return capHalves.TryGetValue(f, out half) ? half : f.Size * 0.35f;
        }

        // Offset that puts a capital's middle on the line centre
        public static float CapShift(Font f)
        {
            float shift;
            if (capShifts.TryGetValue(f, out shift)) return shift;
            if (nudgeFormat == null) IconNudge(' ', 1);
            var fmt = (StringFormat)nudgeFormat.Clone();
            fmt.Alignment = StringAlignment.Near;
            float h = f.Size * 2;
            try
            {
                using (var fam = new FontFamily(f.Name))
                using (var path = new GraphicsPath())
                {
                    path.AddString("H", fam, (int)f.Style, f.Size, new RectangleF(0, -h / 2, 1000, h), fmt);
                    var r = path.GetBounds();
                    shift = r.Height > 0 ? -(r.Y + r.Height / 2) : -f.Size * CapLift;
                    if (r.Height > 0) capHalves[f] = r.Height / 2;
                    ascents[f] = f.Size * fam.GetCellAscent(f.Style) / fam.GetEmHeight(f.Style);
                }
            }
            catch (Exception) { shift = -f.Size * CapLift; }
            finally { fmt.Dispose(); }
            capShifts[f] = shift;
            return shift;
        }

        // GDI+ rounds the ascent to whole px
        public static float AscentSlip(Font f, float scale)
        {
            float a;
            CapShift(f);
            if (!ascents.TryGetValue(f, out a)) return 0;
            a *= scale;
            return ((float)Math.Floor(a + 0.5f) - a) / scale;
        }

        // Gaps around one letter's ink
        static readonly Dictionary<Font, Dictionary<char, PointF>> bearings = new Dictionary<Font, Dictionary<char, PointF>>(new SameFont());

        static PointF Bearing(Font f, char c)
        {
            Dictionary<char, PointF> of;
            if (!bearings.TryGetValue(f, out of)) bearings[f] = of = new Dictionary<char, PointF>();
            PointF b;
            if (of.TryGetValue(c, out b)) return b;
            if (nudgeFormat == null) IconNudge(' ', 1);
            var fmt = (StringFormat)nudgeFormat.Clone();
            fmt.Alignment = StringAlignment.Near;
            var box = new RectangleF(0, 0, 1000, f.Size * 3);
            try
            {
                using (var fam = new FontFamily(f.Name))
                using (var path = new GraphicsPath())
                {
                    path.AddString(Str(c), fam, (int)f.Style, f.Size, box, fmt);
                    var ink = path.GetBounds();
                    path.Reset();
                    path.AddString("H", fam, (int)f.Style, f.Size, box, fmt);
                    float bar = path.GetBounds().Right;
                    path.Reset();
                    path.AddString(Str(c) + "H", fam, (int)f.Style, f.Size, box, fmt);
                    if (ink.Width > 0) b = new PointF(ink.X, path.GetBounds().Right - bar - ink.Right);
                }
            }
            catch (Exception) { b = PointF.Empty; }
            finally { fmt.Dispose(); }
            of[c] = b;
            return b;
        }

        // One digit bearing: running numbers hold still
        static char EndChar(string s, int at) { return s.Length > 2 && char.IsDigit(s[at]) ? '0' : s[at]; }

        public static float BearLeft(string s, Font f) { return string.IsNullOrEmpty(s) ? 0 : Bearing(f, EndChar(s, 0)).X; }
        public static float BearRight(string s, Font f) { return string.IsNullOrEmpty(s) ? 0 : Bearing(f, EndChar(s, s.Length - 1)).Y; }

        static readonly string[] percents = new string[101];

        public static string Percent(int v)
        {
            v = Math.Max(0, Math.Min(100, v));
            return percents[v] ?? (percents[v] = v + "%");
        }

        // Alpha scaled by a, RGB kept
        public static Color A(Color c, float a)
        {
            int alpha = (int)(c.A * a);
            if (alpha > 255) alpha = 255;
            if (alpha < 0) alpha = 0;
            return Color.FromArgb(alpha, c);
        }

        // Channel-wise blend, t clamped
        public static Color Mix(Color a, Color b, float t)
        {
            float k = Ease.Clamp01(t);
            return Color.FromArgb(Toward(a.A, b.A, k), Toward(a.R, b.R, k), Toward(a.G, b.G, k), Toward(a.B, b.B, k));
        }

        static int Toward(int from, int to, float k) { return (int)(from + (to - from) * k); }

        // Top over under, straight alpha
        public static Color Over(Color top, Color under)
        {
            float at = top.A / 255f, au = under.A / 255f;
            float a = at + au * (1 - at);
            if (a < 0.002f) return Color.FromArgb(0, under);
            float k = au * (1 - at);
            return Color.FromArgb((int)(a * 255 + 0.5f), (int)((top.R * at + under.R * k) / a + 0.5f), (int)((top.G * at + under.G * k) / a + 0.5f), (int)((top.B * at + under.B * k) / a + 0.5f));
        }

        // Edge notch: flared shoulders, continuous corners
        public static GraphicsPath Notch(RectangleF r, float radius, float shoulder)
        {
            var path = new GraphicsPath();
            AddNotch(path, r, radius, shoulder);
            return path;
        }

        public static void AddNotch(GraphicsPath path, RectangleF r, float radius, float shoulder)
        {
            float top = r.Y - 2, left = r.Left, right = r.Right, bottom = r.Bottom;
            float s = Math.Max(0.5f, Math.Min(shoulder, r.Height / 3));
            radius = Math.Max(0.5f, Math.Min(radius, Math.Min(r.Width / 2, bottom - top - s)));
            var k = CornerOf(radius, Smoothing, Math.Min(r.Width / 2, bottom - top - s));
            // Flare wider than tall
            float fw = s * 1.35f;
            path.AddLine(left - fw, top, right + fw, top);
            path.AddBezier(right + fw, top, right + fw * 0.4f, top, right, top + s * 0.45f, right, top + s);
            AddCorner(path, k, right, bottom, 1);
            AddCorner(path, k, left, bottom, 2);
            path.AddBezier(left, top + s, left, top + s * 0.45f, left - fw * 0.4f, top, left - fw, top);
            path.CloseFigure();
        }

        // Notch on a side edge: the top notch, axes swapped
        public static GraphicsPath SideNotch(RectangleF r, float radius, float shoulder, bool right)
        {
            var path = new GraphicsPath();
            AddNotch(path, new RectangleF(r.Y, 0, r.Height, r.Width), radius, shoulder);
            using (var m = right ? new Matrix(0, 1, -1, 0, r.Right, 0) : new Matrix(0, 1, 1, 0, r.Left, 0)) path.Transform(m);
            return path;
        }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            AddRound(p, r, radius);
            return p;
        }

        // Corner smoothing; 0.6 matches iOS
        public const float Smoothing = 0.6f;

        // Corner curve length along each edge
        public static float CornerExtent(float radius) { return (1 + Smoothing) * radius; }

        // Squircle into a caller's reusable path
        public static void AddRound(GraphicsPath p, RectangleF r, float radius)
        {
            float budget = Math.Min(r.Width, r.Height) / 2f;
            radius = Math.Min(radius, budget);
            if (radius < 0.5f) { p.AddRectangle(r); return; }
            var k = CornerOf(radius, Smoothing, budget);
            AddCorner(p, k, r.Right, r.Top, 0);
            AddCorner(p, k, r.Right, r.Bottom, 1);
            AddCorner(p, k, r.Left, r.Bottom, 2);
            AddCorner(p, k, r.Left, r.Top, 3);
            p.CloseFigure();
        }

        struct Corner { public float R, P, A, B, C, D, Arc, Alpha; }

        static double Rad(double deg) { return deg * Math.PI / 180; }

        // figma-squircle parameters; smoothing yields to space
        static Corner CornerOf(float radius, float smoothing, float budget)
        {
            float s = smoothing, len = (1 + s) * radius;
            if (len > budget) { s = Math.Max(0, budget / radius - 1); len = Math.Max(radius, budget); }
            float arcMeasure = 90 * (1 - s);
            float arc = (float)(Math.Sin(Rad(arcMeasure / 2)) * radius * Math.Sqrt(2));
            float alpha = (90 - arcMeasure) / 2;
            float p34 = radius * (float)Math.Tan(Rad(alpha / 2));
            float beta = 45 * s;
            float c = p34 * (float)Math.Cos(Rad(beta));
            float d = c * (float)Math.Tan(Rad(beta));
            float b = Math.Max(0, (len - arc - c - d) / 3);
            return new Corner { R = radius, P = len, A = 2 * b, B = b, C = c, D = d, Arc = arc, Alpha = alpha };
        }

        // q clockwise from 0 top-right
        static void AddCorner(GraphicsPath p, Corner k, float cx, float cy, int q)
        {
            // u along incoming edge, v outgoing
            float ux = q == 0 ? 1 : q == 2 ? -1 : 0, uy = q == 1 ? 1 : q == 3 ? -1 : 0;
            float vx = -uy, vy = ux;
            float sx = cx - ux * k.P, sy = cy - uy * k.P;
            float ex = cx - ux * (k.D + k.Arc) + vx * k.D, ey = cy - uy * (k.D + k.Arc) + vy * k.D;
            if (k.A + k.B + k.C > 0.01f)
                p.AddBezier(sx, sy, sx + ux * k.A, sy + uy * k.A, sx + ux * (k.A + k.B), sy + uy * (k.A + k.B), ex, ey);
            float ox = cx - ux * k.R + vx * k.R, oy = cy - uy * k.R + vy * k.R;
            p.AddArc(ox - k.R, oy - k.R, 2 * k.R, 2 * k.R, 270 + 90 * q + k.Alpha, 90 - 2 * k.Alpha);
            float ax = cx - ux * k.D + vx * (k.D + k.Arc), ay = cy - uy * k.D + vy * (k.D + k.Arc);
            if (k.A + k.B + k.C > 0.01f)
                p.AddBezier(ax, ay, ax + ux * k.D + vx * k.C, ay + uy * k.D + vy * k.C, ax + ux * k.D + vx * (k.B + k.C), ay + uy * k.D + vy * (k.B + k.C), cx + vx * k.P, cy + vy * k.P);
        }

        sealed class SymbolShape { public GraphicsPath Path; public float Stroke; }
        static readonly Dictionary<int, SymbolShape> symbols = new Dictionary<int, SymbolShape>();

        // Centred on 0,0; stroke 0 means filled
        public static GraphicsPath SymbolPath(Sym kind, float size, out float stroke)
        {
            int key = (int)kind * 100000 + (int)Math.Round(size * 8);
            SymbolShape s;
            if (!symbols.TryGetValue(key, out s))
            {
                if (symbols.Count > 256)
                {
                    foreach (var old in symbols.Values) old.Path.Dispose();
                    symbols.Clear();
                }
                s = BuildSymbol(kind, (float)Math.Round(size * 8) / 8);
                symbols[key] = s;
            }
            stroke = s.Stroke;
            return s.Path;
        }

        // SF Symbols weight: filled, rounded joins
        static SymbolShape BuildSymbol(Sym kind, float s)
        {
            var path = new GraphicsPath(FillMode.Winding);
            float stroke = 0;
            switch (kind)
            {
                case Sym.Play:
                    // Shifted right: optical centre
                    Rounded(path, new[] { new PointF(-0.30f * s, -0.43f * s), new PointF(0.51f * s, 0), new PointF(-0.30f * s, 0.43f * s) }, 0.1f * s);
                    break;
                case Sym.Pause:
                    AddRound(path, new RectangleF(-0.36f * s, -0.42f * s, 0.26f * s, 0.84f * s), 0.085f * s);
                    AddRound(path, new RectangleF(0.10f * s, -0.42f * s, 0.26f * s, 0.84f * s), 0.085f * s);
                    break;
                case Sym.Next:
                case Sym.Prev:
                    int dir = kind == Sym.Next ? 1 : -1;
                    for (int i = 0; i < 2; i++)
                    {
                        float x0 = dir * (-0.5f * s + i * 0.5f * s), x1 = x0 + dir * 0.53f * s;
                        Rounded(path, new[] { new PointF(x0, -0.31f * s), new PointF(x1, 0), new PointF(x0, 0.31f * s) }, 0.07f * s);
                    }
                    break;
                case Sym.Stop:
                    AddRound(path, new RectangleF(-0.36f * s, -0.36f * s, 0.72f * s, 0.72f * s), 0.17f * s);
                    break;
                case Sym.Check:
                    stroke = 0.15f * s;
                    path.AddLines(new[] { new PointF(-0.36f * s, 0.02f * s), new PointF(-0.11f * s, 0.27f * s), new PointF(0.37f * s, -0.29f * s) });
                    break;
                case Sym.Plus:
                    stroke = 0.13f * s;
                    path.AddLine(-0.36f * s, 0, 0.36f * s, 0);
                    path.StartFigure();
                    path.AddLine(0, -0.36f * s, 0, 0.36f * s);
                    break;
                case Sym.Minus:
                    stroke = 0.13f * s;
                    path.AddLine(-0.36f * s, 0, 0.36f * s, 0);
                    break;
                case Sym.Xmark:
                    stroke = 0.13f * s;
                    path.AddLine(-0.3f * s, -0.3f * s, 0.3f * s, 0.3f * s);
                    path.StartFigure();
                    path.AddLine(0.3f * s, -0.3f * s, -0.3f * s, 0.3f * s);
                    break;
                case Sym.ChevronDown:
                case Sym.ChevronUp:
                    stroke = 0.12f * s;
                    float f = kind == Sym.ChevronDown ? 1 : -1;
                    path.AddLines(new[] { new PointF(-0.3f * s, -0.13f * s * f), new PointF(0, 0.15f * s * f), new PointF(0.3f * s, -0.13f * s * f) });
                    break;
                default:
                    stroke = 0.12f * s;
                    path.AddLines(new[] { new PointF(-0.13f * s, -0.3f * s), new PointF(0.15f * s, 0), new PointF(-0.13f * s, 0.3f * s) });
                    break;
            }
            return new SymbolShape { Path = path, Stroke = stroke };
        }

        // Polygon with circular corners of radius r
        static void Rounded(GraphicsPath path, PointF[] pts, float r)
        {
            int n = pts.Length;
            path.StartFigure();
            for (int i = 0; i < n; i++)
            {
                PointF a = pts[(i + n - 1) % n], b = pts[i], c = pts[(i + 1) % n];
                float ux = a.X - b.X, uy = a.Y - b.Y, la = (float)Math.Sqrt(ux * ux + uy * uy);
                float vx = c.X - b.X, vy = c.Y - b.Y, lc = (float)Math.Sqrt(vx * vx + vy * vy);
                ux /= la; uy /= la; vx /= lc; vy /= lc;
                double theta = Math.Acos(Math.Max(-1, Math.Min(1, ux * vx + uy * vy)));
                double phi = Math.PI - theta;
                float d = Math.Min((float)(r / Math.Tan(theta / 2)), Math.Min(la, lc) * 0.45f);
                // Bezier handle as a share of d
                float k = phi < 0.01 ? 0 : (float)(4.0 / 3.0 * Math.Tan(phi / 4) / Math.Tan(phi / 2));
                var t1 = new PointF(b.X + ux * d, b.Y + uy * d);
                var t2 = new PointF(b.X + vx * d, b.Y + vy * d);
                path.AddBezier(t1, new PointF(t1.X + (b.X - t1.X) * k, t1.Y + (b.Y - t1.Y) * k), new PointF(t2.X + (b.X - t2.X) * k, t2.Y + (b.Y - t2.Y) * k), t2);
            }
            path.CloseFigure();
        }

        // Covers stay monochrome: luminance-only copy
        // Centre square at size, colours kept
        public static Bitmap Square(Image src, int size)
        {
            var bmp = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                int side = Math.Min(src.Width, src.Height);
                g.DrawImage(src, new Rectangle(0, 0, size, size), (src.Width - side) / 2, (src.Height - side) / 2, side, side, GraphicsUnit.Pixel);
            }
            var tone = ContentTone(src);
            if (tone.A > 0) bmp.Tag = tone;
            return bmp;
        }

        // Same square, drained of colour
        public static Bitmap Drain(Bitmap src)
        {
            var bmp = Grayscale(src, src.Width);
            if (src.Tag is Color) bmp.Tag = src.Tag;
            return bmp;
        }

        public static Bitmap Grayscale(Image src, int size)
        {
            var bmp = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
            var m = new ColorMatrix(new[]
            {
                new[] { 0.2126f, 0.2126f, 0.2126f, 0, 0 },
                new[] { 0.7152f, 0.7152f, 0.7152f, 0, 0 },
                new[] { 0.0722f, 0.0722f, 0.0722f, 0, 0 },
                new[] { 0f, 0, 0, 1, 0 },
                new[] { 0f, 0, 0, 0, 1 },
            });
            using (var attr = new ImageAttributes())
            using (var g = Graphics.FromImage(bmp))
            {
                attr.SetColorMatrix(m);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                int side = Math.Min(src.Width, src.Height);
                var from = new Rectangle((src.Width - side) / 2, (src.Height - side) / 2, side, side);
                g.DrawImage(src, new Rectangle(0, 0, size, size), from.X, from.Y, from.Width, from.Height, GraphicsUnit.Pixel, attr);
            }
            // Content colour rides along with the copy
            var tone = ContentTone(src);
            if (tone.A > 0) bmp.Tag = tone;
            return bmp;
        }

        // Colour kept by Grayscale, else Empty
        public static Color ToneOf(Image img)
        {
            return img != null && img.Tag is Color ? (Color)img.Tag : Color.Empty;
        }

        // Most saturated mid-luminance hue; Empty when grey
        public static Color ContentTone(Image src)
        {
            const int N = 24, Bins = 18;
            var weight = new float[Bins];
            var sum = new float[Bins * 3];
            try
            {
                using (var tiny = new Bitmap(N, N, PixelFormat.Format32bppArgb))
                {
                    using (var tg = Graphics.FromImage(tiny))
                    {
                        tg.InterpolationMode = InterpolationMode.HighQualityBilinear;
                        tg.DrawImage(src, new Rectangle(0, 0, N, N));
                    }
                    var data = tiny.LockBits(new Rectangle(0, 0, N, N), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    var px = new byte[data.Stride * N];
                    Marshal.Copy(data.Scan0, px, 0, px.Length);
                    tiny.UnlockBits(data);
                    for (int y = 0; y < N; y++)
                        for (int x = 0; x < N; x++)
                        {
                            int i = y * data.Stride + x * 4;
                            if (px[i + 3] < 128) continue;
                            float b = px[i] / 255f, g = px[i + 1] / 255f, r = px[i + 2] / 255f;
                            float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), chroma = max - min;
                            if (chroma < 0.1f) continue;
                            float l = (max + min) / 2, mid = Math.Max(0, 1 - Math.Abs(l - 0.5f) * 1.7f);
                            float w = chroma * mid;
                            float h = max == r ? (g - b) / chroma : max == g ? 2 + (b - r) / chroma : 4 + (r - g) / chroma;
                            int bin = ((int)Math.Floor((h < 0 ? h + 6 : h) / 6 * Bins)) % Bins;
                            weight[bin] += w;
                            sum[bin * 3] += r * w; sum[bin * 3 + 1] += g * w; sum[bin * 3 + 2] += b * w;
                        }
                }
            }
            catch (Exception ex) { Log.Write("tone: " + ex.Message); return Color.Empty; }
            int best = 0;
            for (int i = 1; i < Bins; i++) if (weight[i] + 0.5f * (weight[(i + 1) % Bins] + weight[(i + Bins - 1) % Bins]) > weight[best] + 0.5f * (weight[(best + 1) % Bins] + weight[(best + Bins - 1) % Bins])) best = i;
            // Grey covers: no content colour
            if (weight[best] < N * N * 0.012f) return Color.Empty;
            float wb = weight[best];
            return Color.FromArgb(255, (int)(sum[best * 3] / wb * 255), (int)(sum[best * 3 + 1] / wb * 255), (int)(sum[best * 3 + 2] / wb * 255));
        }

        // Content colour readable on the glass
        public static Color Readable(Color c, bool light)
        {
            float r = c.R / 255f, g = c.G / 255f, b = c.B / 255f;
            float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), chroma = max - min;
            float l = (max + min) / 2, s = chroma < 0.001f ? 0 : chroma / (1 - Math.Abs(2 * l - 1));
            float h = chroma < 0.001f ? 0 : max == r ? (g - b) / chroma : max == g ? 2 + (b - r) / chroma : 4 + (r - g) / chroma;
            if (h < 0) h += 6;
            // Sky blues stay calm
            float cap = h > 2.9f && h < 3.6f ? 0.5f : 0.78f;
            s = Math.Max(0.42f, Math.Min(cap, s));
            l = light ? Math.Max(0.34f, Math.Min(0.46f, l)) : Math.Max(0.66f, Math.Min(0.78f, l));
            float q = (1 - Math.Abs(2 * l - 1)) * s, x = q * (1 - Math.Abs(h % 2 - 1)), m = l - q / 2;
            float rr = 0, gg = 0, bb = 0;
            if (h < 1) { rr = q; gg = x; } else if (h < 2) { rr = x; gg = q; } else if (h < 3) { gg = q; bb = x; }
            else if (h < 4) { gg = x; bb = q; } else if (h < 5) { rr = x; bb = q; } else { rr = q; bb = x; }
            return Color.FromArgb(255, (int)((rr + m) * 255 + 0.5f), (int)((gg + m) * 255 + 0.5f), (int)((bb + m) * 255 + 0.5f));
        }
    }

    // One-image .ico, premultiplied like GetHicon
    static class IconFile
    {
        public static Icon From(Bitmap art)
        {
            int w = art.Width, h = art.Height, maskRow = ((w + 31) / 32) * 4;
            var argb = new byte[w * h * 4];
            var data = art.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try
            {
                for (int y = 0; y < h; y++) Marshal.Copy(new IntPtr(data.Scan0.ToInt64() + (long)y * data.Stride), argb, y * w * 4, w * 4);
            }
            finally { art.UnlockBits(data); }
            int image = 40 + argb.Length + maskRow * h;
            using (var ms = new System.IO.MemoryStream())
            using (var o = new System.IO.BinaryWriter(ms))
            {
                // ICONDIR, one ICONDIRENTRY
                o.Write((short)0); o.Write((short)1); o.Write((short)1);
                o.Write((byte)w); o.Write((byte)h); o.Write((byte)0); o.Write((byte)0);
                o.Write((short)1); o.Write((short)32); o.Write(image); o.Write(6 + 16);
                // BITMAPINFOHEADER; height counts the mask
                o.Write(40); o.Write(w); o.Write(h * 2); o.Write((short)1); o.Write((short)32);
                o.Write(0); o.Write(argb.Length + maskRow * h); o.Write(0); o.Write(0); o.Write(0); o.Write(0);
                // Rows bottom-up: colour, then AND mask
                for (int y = h - 1; y >= 0; y--) o.Write(argb, y * w * 4, w * 4);
                var mask = new byte[maskRow];
                for (int y = h - 1; y >= 0; y--)
                {
                    Array.Clear(mask, 0, maskRow);
                    for (int x = 0; x < w; x++)
                        if (argb[(y * w + x) * 4 + 3] == 0) mask[x >> 3] |= (byte)(0x80 >> (x & 7));
                    o.Write(mask);
                }
                o.Flush();
                ms.Position = 0;
                return new Icon(ms);
            }
        }
    }

    // Spring presets: response seconds, damping ratio
    static class Springs
    {
        public const float SnappyResponse = 0.26f, SnappyDamping = 0.86f;
        public const float SmoothResponse = 0.42f, SmoothDamping = 1f;
        public const float BouncyResponse = 0.42f, BouncyDamping = 0.75f;
        public const float InteractiveResponse = 0.16f, InteractiveDamping = 0.86f;

        public static void Tune(Spring s, float response, float damping)
        {
            float w = (float)(2 * Math.PI / Math.Max(0.05f, Anim.Response(response)));
            s.K = w * w;
            s.D = 2 * Anim.Damping(damping) * w;
        }

        public static void Snappy(Spring s) { Tune(s, SnappyResponse, SnappyDamping); }
        public static void Smooth(Spring s) { Tune(s, SmoothResponse, SmoothDamping); }
        public static void Bouncy(Spring s) { Tune(s, BouncyResponse, BouncyDamping); }
        public static void Interactive(Spring s) { Tune(s, InteractiveResponse, InteractiveDamping); }

        // Step response after t seconds
        public static float Progress(float t, float response, float damping)
        {
            if (t <= 0) return 0;
            damping = Anim.Damping(damping);
            double w = 2 * Math.PI / Math.Max(0.05f, Anim.Response(response));
            if (damping >= 1) return (float)(1 - (1 + w * t) * Math.Exp(-w * t));
            double wd = w * Math.Sqrt(1 - damping * damping), e = Math.Exp(-damping * w * t);
            return (float)(1 - e * (Math.Cos(wd * t) + damping * w / wd * Math.Sin(wd * t)));
        }

        // Settled within a hair
        public static bool Done(float t, float response) { return t > response * 1.6f; }
    }

    // Drawing helpers: global alpha, active tone
    class Painter : IDisposable
    {
        public Graphics G;
        // Text and glyphs snap to whole pixels; shapes sit half a pixel off
        public float HalfPx;
        public float Alpha = 1f;
        public Tone T = Ink.Base;
        public bool Shadow; // legibility on see-through glass
        // Reused per call: no per-frame allocations
        readonly SolidBrush fill = new SolidBrush(Color.White);
        readonly Pen stroke = new Pen(Color.White, 1f);
        readonly StringFormat line = Format(StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces), wrap = Format(StringFormatFlags.LineLimit);
        readonly ImageAttributes fade = new ImageAttributes();
        readonly ColorMatrix fadeMatrix = new ColorMatrix();
        // One path reset per shape
        readonly GraphicsPath shape = new GraphicsPath();
        // Gradients remapped per use, never rebuilt
        readonly LinearGradientBrush glow, lip, split;
        readonly Blend glowBlend = new Blend(3), lipBlend = new Blend(4), splitBlend = new Blend(4);
        readonly Color[] pair = new Color[2];
        // Widths per font, cleared when G changes
        readonly Dictionary<Font, Dictionary<string, float>> widths = new Dictionary<Font, Dictionary<string, float>>(new Ink.SameFont());
        Graphics widthsFor;
        int widthCount;

        public void Dispose()
        {
            fill.Dispose();
            stroke.Dispose();
            line.Dispose();
            wrap.Dispose();
            fade.Dispose();
            shape.Dispose();
            glow.Dispose();
            lip.Dispose();
            split.Dispose();
            if (ring != null) ring.Dispose();
        }

        // Typographic layout, ellipsis trimming
        static StringFormat Format(StringFormatFlags extra)
        {
            var f = (StringFormat)StringFormat.GenericTypographic.Clone();
            f.FormatFlags |= extra;
            f.Trimming = StringTrimming.EllipsisCharacter;
            return f;
        }

        public Painter()
        {
            stroke.SetLineCap(LineCap.Round, LineCap.Round, DashCap.Flat);
            stroke.LineJoin = LineJoin.Round;
            line.LineAlignment = StringAlignment.Center;
            var unit = new RectangleF(0, 0, Ink.GradientSpan, Ink.GradientSpan);
            glow = new LinearGradientBrush(unit, Color.White, Color.White, LinearGradientMode.Horizontal) { WrapMode = WrapMode.TileFlipXY };
            lip = new LinearGradientBrush(unit, Color.White, Color.White, LinearGradientMode.Horizontal) { WrapMode = WrapMode.TileFlipXY };
            split = new LinearGradientBrush(unit, Color.White, Color.White, LinearGradientMode.Horizontal) { WrapMode = WrapMode.TileFlipXY };
            glowBlend.Positions = new[] { 0f, 0.45f, 1f };
            glowBlend.Factors = new[] { 0f, 1f, 1f };
            glow.Blend = glowBlend;
            lipBlend.Positions = new[] { 0f, 0.3f, 0.7f, 1f };
            lipBlend.Factors = new[] { 1f, 0f, 0f, 1f };
            lip.Blend = lipBlend;
            splitBlend.Positions = new[] { 0f, 0.5f, 0.51f, 1f };
            splitBlend.Factors = new[] { 0f, 0f, 1f, 1f };
        }

        public Brush B(Color c)
        {
            fill.Color = Ink.A(c, Alpha);
            return fill;
        }

        public Pen P(Color c, float width)
        {
            stroke.Width = width;
            stroke.Color = Ink.A(c, Alpha);
            return stroke;
        }

        public void FillRound(RectangleF r, float radius, Color c)
        {
            shape.Reset();
            Ink.AddRound(shape, r, radius);
            G.FillPath(B(c), shape);
        }

        public void FillRound(RectangleF r, float radius, Brush b)
        {
            shape.Reset();
            Ink.AddRound(shape, r, radius);
            G.FillPath(b, shape);
        }

        public void StrokeRound(RectangleF r, float radius, Color c, float width)
        {
            shape.Reset();
            Ink.AddRound(shape, r, radius);
            G.DrawPath(P(c, width), shape);
        }

        public void Circle(float cx, float cy, float r, Color c) { G.FillEllipse(B(c), cx - r, cy - r, r * 2, r * 2); }

        static void MapV(LinearGradientBrush b, float y, float h)
        {
            b.ResetTransform();
            b.TranslateTransform(0, y);
            b.ScaleTransform(1, Math.Max(0.01f, h) / Ink.GradientSpan);
            b.RotateTransform(90);
        }

        static void MapH(LinearGradientBrush b, float x, float w)
        {
            b.ResetTransform();
            b.TranslateTransform(x, 0);
            b.ScaleTransform(Math.Max(0.01f, w) / Ink.GradientSpan, 1);
        }

        // Module: fill, top inner light, faint lip
        public void Module(RectangleF r, float radius, Color fill)
        {
            shape.Reset();
            Ink.AddRound(shape, r, radius);
            pair[0] = Ink.A(Ink.Over(T.Highlight, fill), Alpha);
            pair[1] = Ink.A(fill, Alpha);
            glow.LinearColors = pair;
            MapV(glow, r.Y, r.Height);
            G.FillPath(glow, shape);
            if (T.Lip.A == 0) return;
            float e = Ink.CornerExtent(Math.Min(radius, Math.Min(r.Width, r.Height) / 2)), w = r.Width - 2 * e;
            if (w < 8) return;
            pair[0] = Ink.A(T.Lip, Alpha);
            pair[1] = Color.FromArgb(0, T.Lip);
            lip.LinearColors = pair;
            MapH(lip, r.X + e, w);
            G.FillRectangle(lip, r.X + e, r.Bottom - 1.4f, w, 0.9f);
        }

        // Hard colour step at x, no clip
        public Brush Split(float x, float w, float at, Color left, Color right)
        {
            if (at <= x + 0.05f) return B(right);
            if (at >= x + w - 0.05f) return B(left);
            float e = Math.Min(0.02f, 0.9f / Math.Max(1, w));
            float f = Math.Max(0.001f, Math.Min(0.998f - e, (at - x) / w));
            splitBlend.Positions[1] = f;
            splitBlend.Positions[2] = f + e;
            split.Blend = splitBlend;
            pair[0] = Ink.A(left, Alpha);
            pair[1] = Ink.A(right, Alpha);
            split.LinearColors = pair;
            MapH(split, x, w);
            return split;
        }

        // Semibold that shrinks to fit
        public Font SemiFit(string s, float px, float room)
        {
            while (px > 10 && Measure(s, Ink.Semi(px)) > room) px -= 0.5f;
            return Ink.Semi(px);
        }

        public float Measure(string s, Font f)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            if (!ReferenceEquals(widthsFor, G) || widthCount > 4096) { widths.Clear(); widthsFor = G; widthCount = 0; }
            Dictionary<string, float> byText;
            if (!widths.TryGetValue(f, out byText)) widths[f] = byText = new Dictionary<string, float>();
            float w;
            if (byText.TryGetValue(s, out w)) return w;
            w = G.MeasureString(s, f, PointF.Empty, line).Width;
            byText[s] = w;
            widthCount++;
            return w;
        }

        // Drawn width after an ellipsis
        public float Fitted(string s, Font f, float max)
        {
            float w = Measure(s, f);
            if (w <= max || max < 4) return w;
            line.Alignment = StringAlignment.Near;
            return Math.Min(max, G.MeasureString(s, f, new SizeF(max, f.Size * 2), line).Width);
        }

        // Line shift per font at this scale
        Dictionary<Font, float> lifts;
        float liftsFor;

        float Lift(Font f)
        {
            float d;
            if (lifts == null) lifts = new Dictionary<Font, float>(new Ink.SameFont());
            if (liftsFor != HalfPx) { lifts.Clear(); liftsFor = HalfPx; }
            if (lifts.TryGetValue(f, out d)) return d;
            d = Ink.CapShift(f) + HalfPx;
            if (HalfPx > 0) d -= Ink.AscentSlip(f, 0.5f / HalfPx);
            lifts[f] = d;
            return d;
        }

        // Capital height centred on cy
        RectangleF LineBox(string s, Font f, float x, float cy, float maxWidth, StringAlignment align)
        {
            float tall = 2f * f.Size, left = x;
            if (align == StringAlignment.Far) left -= maxWidth;
            else if (align == StringAlignment.Center) left += (Ink.BearRight(s, f) - Ink.BearLeft(s, f) - maxWidth) / 2;
            return new RectangleF(left + HalfPx, cy - tall / 2 + Lift(f), maxWidth, tall);
        }

        // One line, centred on cy, ellipsized
        public void Text(string s, Font f, Color c, float x, float cy, float maxWidth, StringAlignment align)
        {
            if (string.IsNullOrEmpty(s) || maxWidth < 4) return;
            line.Alignment = align;
            var box = LineBox(s, f, x, cy, maxWidth, align);
            if (Shadow && c.R > 128 && c.A > 60)
                G.DrawString(s, f, B(Color.FromArgb((int)(90 * c.A / 255f), 0, 0, 0)), new RectangleF(box.X, box.Y + 1f, box.Width, box.Height), line);
            G.DrawString(s, f, B(c), box, line);
        }

        // Same line with any brush, like Split
        // One line whose ink flips at splitX: two clipped draws, no gradient edge
        public void SplitText(string s, Font f, float x, float cy, float maxWidth, StringAlignment align, float splitX, Color left, Color right)
        {
            if (string.IsNullOrEmpty(s) || maxWidth < 4) return;
            float w = Math.Min(maxWidth, Measure(s, f));
            float x0 = align == StringAlignment.Near ? x : align == StringAlignment.Far ? x - w : x - w / 2;
            if (splitX <= x0 + 0.5f) { Text(s, f, right, x, cy, maxWidth, align); return; }
            if (splitX >= x0 + w + 0.5f) { Text(s, f, left, x, cy, maxWidth, align); return; }
            float h = f.Size * 3f;
            var st = G.Save();
            G.IntersectClip(new RectangleF(x0 - 4, cy - h, splitX - x0 + 4, h * 2));
            Text(s, f, left, x, cy, maxWidth, align);
            G.Restore(st);
            st = G.Save();
            G.IntersectClip(new RectangleF(splitX, cy - h, x0 + w + 8 - splitX, h * 2));
            Text(s, f, right, x, cy, maxWidth, align);
            G.Restore(st);
        }

        public void Text(string s, Font f, Brush b, float x, float cy, float maxWidth, StringAlignment align)
        {
            if (string.IsNullOrEmpty(s) || maxWidth < 4) return;
            line.Alignment = align;
            G.DrawString(s, f, b, LineBox(s, f, x, cy, maxWidth, align), line);
        }

        public void Text(string s, Font f, Color c, float x, float cy) { Text(s, f, c, x, cy, 2000, StringAlignment.Near); }
        public void TextRight(string s, Font f, Color c, float right, float cy) { Text(s, f, c, right, cy, 2000, StringAlignment.Far); }
        public void TextCenter(string s, Font f, Color c, float cx, float cy) { Text(s, f, c, cx, cy, 2000, StringAlignment.Center); }

        public void TextBox(string s, Font f, Color c, RectangleF r) { TextBox(s, f, c, r, StringAlignment.Near); }

        // Height of s wrapped to width
        public float WrapHeight(string s, Font f, float width)
        {
            if (string.IsNullOrEmpty(s) || G == null) return 0;
            wrap.Alignment = StringAlignment.Near;
            return G.MeasureString(s, f, new SizeF(Math.Max(10, width), 100000), wrap).Height;
        }

        public void TextBox(string s, Font f, Color c, RectangleF r, StringAlignment align)
        {
            if (string.IsNullOrEmpty(s)) return;
            wrap.Alignment = align;
            G.DrawString(s, f, B(c), r, wrap);
        }

        // Wrapped text centred both ways in r
        public void TextBoxCenter(string s, Font f, Color c, RectangleF r)
        {
            if (string.IsNullOrEmpty(s)) return;
            wrap.Alignment = StringAlignment.Center;
            wrap.LineAlignment = StringAlignment.Center;
            G.DrawString(s, f, B(c), new RectangleF(r.X, r.Y - f.Size * Ink.CapLift, r.Width, r.Height), wrap);
            wrap.LineAlignment = StringAlignment.Near;
        }

        public void Icon(char glyph, float px, Color c, float cx, float cy) { Icon(glyph, px, B(c), cx, cy); }

        public void Icon(char glyph, float px, Brush b, float cx, float cy)
        {
            line.Alignment = StringAlignment.Center;
            var n = Ink.IconNudge(glyph, px);
            G.DrawString(Ink.Str(glyph), Ink.Icons(px), b, new RectangleF(cx - px + n.X + HalfPx, cy - px + n.Y + HalfPx, px * 2, px * 2), line);
        }

        // Cached vector symbol at cx, cy
        public void Symbol(Sym kind, float cx, float cy, float size, Color c)
        {
            float stroke;
            var path = Ink.SymbolPath(kind, size, out stroke);
            G.TranslateTransform(cx, cy);
            if (stroke > 0) G.DrawPath(P(c, stroke), path);
            else G.FillPath(B(c), path);
            G.TranslateTransform(-cx, -cy);
        }

        readonly PointF[] picPts = new PointF[3];

        // Plain image that honours Alpha
        public void Picture(Image img, RectangleF r)
        {
            if (Alpha >= 0.999f) { G.DrawImage(img, r); return; }
            if (Alpha <= 0.004f) return;
            Fade();
            picPts[0] = new PointF(r.Left, r.Top); picPts[1] = new PointF(r.Right, r.Top); picPts[2] = new PointF(r.Left, r.Bottom);
            G.DrawImage(img, picPts, new RectangleF(0, 0, img.Width, img.Height), GraphicsUnit.Pixel, fade);
        }

        // Image attributes carrying Alpha
        void Fade()
        {
            fadeMatrix.Matrix33 = Alpha;
            fade.SetColorMatrix(fadeMatrix);
        }

        // Image stretched into r, clipped to a squircle
        public void Image(Image img, RectangleF r, float radius)
        {
            Fade();
            shape.Reset();
            Ink.AddRound(shape, r, radius);
            using (var texture = new TextureBrush(img, new Rectangle(0, 0, img.Width, img.Height), fade) { WrapMode = WrapMode.Clamp })
            using (var place = new Matrix(r.Width / img.Width, 0, 0, r.Height / img.Height, r.X, r.Y))
            {
                texture.Transform = place;
                G.FillPath(texture, shape);
            }
        }

        Bitmap ring;
        int[] ringRow = new int[0];

        // Comet ring, worked out per pixel
        public void Orbit(float cx, float cy, float r, float phase, Color c)
        {
            float s, ox, oy;
            using (var m = G.Transform)
            {
                var e = m.Elements;
                s = (float)Math.Sqrt(Math.Abs(e[0] * e[3] - e[1] * e[2]));
                ox = cx * e[0] + cy * e[2] + e[4];
                oy = cx * e[1] + cy * e[3] + e[5];
            }
            const float tail = 0.72f, track = 0.2f;
            float rad = r * s, half = 1.1f * s, full = c.A / 255f * Alpha;
            double head = (phase - 0.25) * 2 * Math.PI;
            float hx = rad * (float)Math.Cos(head), hy = rad * (float)Math.Sin(head);
            int n = (int)Math.Ceiling(2 * (rad + half)) + 2, left = (int)Math.Round(ox - n / 2f), top = (int)Math.Round(oy - n / 2f);
            if (full <= 0.004f || n > 512) return;
            if (ring == null || ring.Width < n)
            {
                if (ring != null) ring.Dispose();
                ring = new Bitmap(n + 8, n + 8, PixelFormat.Format32bppPArgb);
            }
            if (ringRow.Length < n) ringRow = new int[n];
            var bits = ring.LockBits(new Rectangle(0, 0, n, n), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            for (int y = 0; y < n; y++)
            {
                float v = top + y + 0.5f - oy;
                for (int x = 0; x < n; x++)
                {
                    float u = left + x + 0.5f - ox, on = half + 0.5f - Math.Abs((float)Math.Sqrt(u * u + v * v) - rad);
                    if (on <= 0) { ringRow[x] = 0; continue; }
                    // Turns behind the head
                    float back = (float)((head - Math.Atan2(v, u)) / (2 * Math.PI));
                    float k = Math.Max(0, 1 - (back - (float)Math.Floor(back)) / tail), du = u - hx, dv = v - hy;
                    float arc = Math.Max(Ease.Clamp01(on) * k * (float)Math.Sqrt(k), Ease.Clamp01(half + 0.5f - (float)Math.Sqrt(du * du + dv * dv)));
                    float lane = Ease.Clamp01(on - 0.2f * s) * track, a = (lane + (1 - lane) * arc) * full;
                    ringRow[x] = (int)(a * 255 + 0.5f) << 24 | (int)(a * c.R + 0.5f) << 16 | (int)(a * c.G + 0.5f) << 8 | (int)(a * c.B + 0.5f);
                }
                Marshal.Copy(ringRow, 0, new IntPtr(bits.Scan0.ToInt64() + (long)y * bits.Stride), n);
            }
            ring.UnlockBits(bits);
            var st = G.Save();
            G.ResetTransform();
            G.InterpolationMode = InterpolationMode.NearestNeighbor;
            G.PixelOffsetMode = PixelOffsetMode.Half;
            G.DrawImage(ring, new Rectangle(left, top, n, n), 0, 0, n, n, GraphicsUnit.Pixel);
            G.Restore(st);
        }

        public void Check(float cx, float cy, float s, Color c, float progress)
        {
            var a = new PointF(cx - s * 0.42f, cy + s * 0.02f);
            var b = new PointF(cx - s * 0.12f, cy + s * 0.32f);
            var d = new PointF(cx + s * 0.46f, cy - s * 0.32f);
            float p1 = Ease.Clamp01(progress / 0.4f), p2 = Ease.Clamp01((progress - 0.4f) / 0.6f);
            var pen = P(c, s * 0.16f);
            G.DrawLine(pen, a, new PointF(a.X + (b.X - a.X) * p1, a.Y + (b.Y - a.Y) * p1));
            if (p2 > 0) G.DrawLine(pen, b, new PointF(b.X + (d.X - b.X) * p2, b.Y + (d.Y - b.Y) * p2));
        }

        public void Cross(float cx, float cy, float s, Color c)
        {
            var pen = P(c, s * 0.15f);
            G.DrawLine(pen, cx - s * 0.36f, cy - s * 0.36f, cx + s * 0.36f, cy + s * 0.36f);
            G.DrawLine(pen, cx + s * 0.36f, cy - s * 0.36f, cx - s * 0.36f, cy + s * 0.36f);
        }

        // Legacy sizes mapped onto the symbols
        public void Play(float cx, float cy, float s, Color c) { Symbol(Sym.Play, cx, cy, 1.22f * s, c); }

        public void Pause(float cx, float cy, float s, Color c) { Symbol(Sym.Pause, cx, cy, 1.19f * s, c); }

        public void Skip(float cx, float cy, float s, Color c, bool forward) { Symbol(forward ? Sym.Next : Sym.Prev, cx, cy, 1.1f * s, c); }

        public void Battery(float x, float cy, float level, Color c, bool charging)
        {
            var body = new RectangleF(x, cy - 7f, 28, 14);
            StrokeRound(body, 4f, Ink.A(c, 0.55f), 1.4f);
            FillRound(new RectangleF(body.Right + 1.6f, cy - 2.6f, 2.2f, 5.2f), 1f, Ink.A(c, 0.55f));
            float w = Math.Max(2f, (body.Width - 5) * Ease.Clamp01(level));
            FillRound(new RectangleF(body.X + 2.5f, body.Y + 2.5f, w, body.Height - 5), 2f, charging ? T.Positive : c);
            if (!charging) return;
            // Dark rim reads on fill and on glass
            float bx = body.X + body.Width / 2;
            Bolt(bx, cy, 1.4f, Ink.A(Color.FromArgb(12, 12, 14), 0.82f));
            Bolt(bx, cy, 1f, Color.White);
        }

        static readonly float[] BoltShape = { 1.1f, -4.6f, -2.9f, 0.8f, -0.4f, 0.8f, -1.1f, 4.6f, 2.9f, -0.8f, 0.4f, -0.8f };

        void Bolt(float cx, float cy, float k, Color c)
        {
            var pts = new PointF[6];
            for (int i = 0; i < 6; i++) pts[i] = new PointF(cx + BoltShape[i * 2] * k, cy + BoltShape[i * 2 + 1] * k);
            G.FillPolygon(B(c), pts);
        }
    }

    // Odometer digits that roll on change
    class Roller
    {
        string shown = "", prev = "";
        DateTime changedUtc = DateTime.MinValue;
        const double Duration = 0.42;

        public void Set(string s)
        {
            if (s == shown) return;
            prev = shown;
            shown = s;
            changedUtc = DateTime.UtcNow;
        }

        // At once, without rolling
        public void Snap(string s)
        {
            shown = prev = s;
            changedUtc = DateTime.MinValue;
        }

        public string Value { get { return shown; } }

        public bool Moving(DateTime now) { return (now - changedUtc).TotalSeconds < Duration; }

        public float Width(Painter p, Font f) { return CharsWidth(p, f, shown); }

        static float CharW(Painter p, Font f, char c)
        {
            return char.IsDigit(c) ? p.Measure("0", f) : p.Measure(Ink.Str(c), f);
        }

        static float CharsWidth(Painter p, Font f, string s)
        {
            float w = 0;
            foreach (char c in s) w += CharW(p, f, c);
            return w;
        }

        public void Draw(Painter p, Font f, Color c, float x, float cy, StringAlignment align, DateTime now)
        {
            float total = CharsWidth(p, f, shown);
            float left = align == StringAlignment.Near ? x : align == StringAlignment.Far ? x - total : x - total / 2;
            float raw = (float)((now - changedUtc).TotalSeconds / Duration);
            float t = Anim.Reduced ? Ease.OutCubic(raw) : Ease.OutBack(raw);
            float lineH = f.Size * 1.05f;
            int offset = prev.Length - shown.Length;
            float cx = left;
            bool rolling = raw < 1;
            var state = rolling ? p.G.Save() : null;
            if (rolling) p.G.IntersectClip(new RectangleF(left - 2, cy - lineH * 0.62f, total + 4, lineH * 1.24f));
            float alpha = p.Alpha;
            for (int i = 0; i < shown.Length; i++)
            {
                char now_c = shown[i];
                int j = i + offset;
                char old_c = j >= 0 && j < prev.Length ? prev[j] : ' ';
                float cw = CharW(p, f, now_c);
                string s = Ink.Str(now_c);
                if (old_c != now_c && t < 1f)
                {
                    p.Alpha = alpha * Ease.Clamp01(t * 1.4f);
                    p.Text(s, f, c, cx, cy + (1 - t) * lineH, cw + 6, StringAlignment.Near);
                    p.Alpha = alpha * Ease.Clamp01(1 - t * 1.6f);
                    p.Text(Ink.Str(old_c), f, c, cx, cy - t * lineH, cw + 6, StringAlignment.Near);
                    p.Alpha = alpha;
                }
                else p.Text(s, f, c, cx, cy, cw + 6, StringAlignment.Near);
                cx += cw;
            }
            if (rolling) p.G.Restore(state);
        }
    }
}
