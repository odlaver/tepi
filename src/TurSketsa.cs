using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Tepi
{
    // Still pictures for held-back features
    partial class Island
    {
        // Real island view as picture, island off
        const string IslandSketch = "island";
        const float SketchW = 340, SketchH = 170;

        internal static readonly string[] Sketches =
        {
            "bar", "cermin", "daya", "dock", "edit", "grup", "hanya-dock", "hp-izin", "letak", "menu-ikon", "menu-lirik",
            "obrolan", "pesan-ganda", "qr", "rapikan", "start", "suruh", "tata", "transkrip", "tumpukan", "urungkan",
        };

        static bool HasSketch(string name) { return name == IslandSketch || Array.IndexOf(Sketches, name) >= 0; }

        // The held view, drawn small
        void PaintOffView(Graphics to, float k)
        {
            if (stage == null) return;
            var oldG = g;
            var oldP = p.G;
            var tone = p.T;
            float half = p.HalfPx;
            bool live = inRender;
            var keep = to.Save();
            bool lent = SampleIn();
            try
            {
                var v = stage.View;
                g = p.G = to;
                inRender = false;
                p.T = Ink.Base;
                p.Alpha = 1;
                var size = ViewSize(v);
                float fit = Math.Min(1, (SketchW - 24) / size.Width);
                p.HalfPx = 0.5f / (k * fit);
                to.TranslateTransform((SketchW - size.Width * fit) / 2, 12);
                to.ScaleTransform(fit, fit);
                using (var path = Ink.Round(new RectangleF(PointF.Empty, size), ViewRadius(v, size)))
                {
                    var whole = to.Save();
                    to.FillPath(p.B(p.T.Bg), path);
                    to.SetClip(path, CombineMode.Intersect);
                    DrawView(v, size.Width, size.Height, DateTime.UtcNow);
                    to.Restore(whole);
                }
                if (turStep == null || turStep.Shown == null || turStep.Shown.Ring != "bubble") return;
                float br = BubbleR, bx = size.Width + BubbleGap + br, cy = size.Height / 2;
                p.Alpha = 1;
                p.Circle(bx, cy, br, p.T.Bg);
                PaintBubble(View.Timer, cy, bx);
                p.StrokeRound(new RectangleF(bx - br + 1, cy - br + 1, br * 2 - 2, br * 2 - 2), br - 1, p.T.Accent, 2f);
            }
            catch (Exception ex) { Log.Write("tour: " + ex.Message); }
            finally
            {
                if (lent) SampleOut();
                to.Restore(keep);
                g = oldG;
                p.G = oldP;
                p.T = tone;
                p.HalfPx = half;
                inRender = live;
            }
        }

        // Drawn at 340 by 170
        sealed class Sketsa
        {
            readonly Painter p;
            readonly Graphics g;
            readonly Tone t;
            readonly string id, ring;

            Sketsa(Painter p, string id, string ring)
            {
                this.p = p;
                this.id = id;
                this.ring = ring;
                g = p.G;
                t = Ink.Base;
            }

            public static void Draw(string name, string id, string ring, Painter p, Action island)
            {
                var s = new Sketsa(p, id ?? "", ring ?? "");
                var box = new RectangleF(0, 0, SketchW, SketchH);
                using (var path = Ink.Round(box, 12))
                {
                    var keep = p.G.Save();
                    s.Wall(path, box);
                    p.G.SetClip(path, CombineMode.Intersect);
                    if (name == IslandSketch && s.id == "tulis-naskah") s.Naskah();
                    else if (name == IslandSketch) { island(); s.IslandMenu(); }
                    else s.Pick(name);
                    p.G.Restore(keep);
                }
                p.StrokeRound(new RectangleF(0.5f, 0.5f, SketchW - 1, SketchH - 1), 11.5f, Ink.Light ? Color.FromArgb(40, 20, 30, 50) : Color.FromArgb(34, 255, 255, 255), 1f);
            }

            void Pick(string name)
            {
                switch (name)
                {
                    case "bar": Bar(); break;
                    case "cermin": Cermin(); break;
                    case "daya": Daya(); break;
                    case "dock": Dock(); break;
                    case "edit": Edit(); break;
                    case "grup": Grup(); break;
                    case "hanya-dock": HanyaDock(); break;
                    case "hp-izin": HpIzin(); break;
                    case "letak": Letak(); break;
                    case "menu-ikon": MenuIkon(); break;
                    case "menu-lirik": MenuLirik(); break;
                    case "obrolan": Obrolan(); break;
                    case "pesan-ganda": PesanGanda(); break;
                    case "qr": Qr(); break;
                    case "rapikan": Rapikan(); break;
                    case "start": Start(); break;
                    case "suruh": if (id == "ingat-sekali") SuruhSekali(); else Suruh(); break;
                    case "tata": Tata(); break;
                    case "transkrip": Transkrip(); break;
                    case "tumpukan": Tumpukan(); break;
                    case "urungkan": Urungkan(); break;
                }
            }

            // Shared pieces

            Color Face { get { return Ink.Mix(t.Bg, t.Text, Ink.Light ? 0f : 0.085f); } }
            Color Well { get { return Ink.Mix(t.Bg, t.Text, Ink.Light ? 0.07f : 0.17f); } }
            Color Edge { get { return Ink.Light ? Color.FromArgb(34, 20, 30, 50) : Color.FromArgb(38, 255, 255, 255); } }
            Color Quiet { get { return Ink.Mix(Face, t.Text, 0.24f); } }
            Color Dim { get { return Ink.Mix(Face, t.Text, 0.66f); } }

            // Calm desktop behind everything
            void Wall(GraphicsPath path, RectangleF r)
            {
                Color high = Ink.Light ? Color.FromArgb(205, 214, 231) : Color.FromArgb(45, 54, 80), low = Ink.Light ? Color.FromArgb(231, 236, 245) : Color.FromArgb(25, 29, 43);
                using (var sky = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), high, low, 90f)) g.FillPath(sky, path);
                var keep = g.Save();
                g.SetClip(path, CombineMode.Intersect);
                Color hill = Ink.Light ? Color.FromArgb(90, 176, 190, 216) : Color.FromArgb(80, 66, 78, 112);
                PaintHill(g, r, hill, 0.98f, 0.24f, 0.62f);
                PaintHill(g, r, hill, 1.08f, 0.8f, 0.7f);
                g.Restore(keep);
            }

            void Drop(RectangleF r, float radius)
            {
                for (int i = 3; i >= 1; i--)
                    p.FillRound(new RectangleF(r.X - i, r.Y - i + 2.5f, r.Width + i * 2, r.Height + i * 2), radius + i, Color.FromArgb(Ink.Light ? 12 : 30, 0, 0, 0));
            }

            // Raised card in the app's colours
            void Card(RectangleF r, float radius)
            {
                Drop(r, radius);
                p.FillRound(r, radius, Face);
                p.StrokeRound(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), radius - 0.5f, Edge, 1f);
            }

            void Window(RectangleF r, string title)
            {
                Card(r, 9);
                p.Text(title, Ink.Semi(11f), t.Text, r.X + 11, r.Y + 11.5f, r.Width - 60, StringAlignment.Near);
                float x = r.Right - 14, y = r.Y + 11.5f;
                var pen = p.P(Dim, 1.1f);
                g.DrawLine(pen, x - 3, y - 3, x + 3, y + 3);
                g.DrawLine(pen, x + 3, y - 3, x - 3, y + 3);
                g.DrawRectangle(pen, x - 17, y - 3, 6, 6);
                g.DrawLine(pen, x - 31, y, x - 25, y);
            }

            static readonly float[] LineLengths = { 1f, 0.84f, 0.94f, 0.58f, 0.9f, 0.7f };

            // Text nobody has to read
            void Lines(float x, float y, float w, int n, float gap)
            {
                for (int i = 0; i < n; i++) p.FillRound(new RectangleF(x, y + i * gap, w * LineLengths[i % LineLengths.Length], 4), 2, Quiet);
            }

            void Isle(float cx, float y, float w, float h, bool eyes)
            {
                var r = new RectangleF(cx - w / 2, y, w, h);
                Drop(r, h / 2);
                p.FillRound(r, h / 2, t.Bg);
                p.StrokeRound(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), h / 2 - 0.5f, Edge, 1f);
                if (eyes) Eyes(cx, y + h / 2, 1);
            }

            void Eyes(float cx, float cy, float k)
            {
                p.FillRound(new RectangleF(cx - 6.6f * k, cy - 4 * k, 3.8f * k, 8 * k), 1.9f * k, t.Text);
                p.FillRound(new RectangleF(cx + 2.8f * k, cy - 4 * k, 3.8f * k, 8 * k), 1.9f * k, t.Text);
            }

            void Capsule(RectangleF r)
            {
                Drop(r, r.Height * 0.36f);
                p.FillRound(r, r.Height * 0.36f, Face);
                p.StrokeRound(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), r.Height * 0.36f - 0.5f, Edge, 1f);
            }

            // Stand-in apps: tile colour and glyph
            static readonly Color[] AppInk =
            {
                Color.FromArgb(66, 110, 190), Color.FromArgb(58, 140, 98), Color.FromArgb(222, 164, 74), Color.FromArgb(188, 82, 108), Color.FromArgb(44, 126, 138),
                Color.FromArgb(120, 100, 184), Color.FromArgb(98, 108, 128), Color.FromArgb(206, 108, 66), Color.FromArgb(58, 66, 84), Color.FromArgb(224, 180, 100),
            };
            const string AppGlyphs = "\uE774\uE8BD\uE70B\uE8D6\uE91B\uE787\uE8EF\uE715\uE756\uE8B7";

            void App(int kind, float cx, float cy, float size)
            {
                var r = new RectangleF(cx - size / 2, cy - size / 2, size, size);
                var ink = AppInk[kind];
                p.FillRound(r, size * 0.25f, ink);
                p.Icon(AppGlyphs[kind], size * 0.54f, kind == 2 || kind == 9 ? Color.FromArgb(46, 34, 14) : Color.White, cx, cy);
            }

            void Dot(float cx, float cy) { p.Circle(cx, cy, 1.6f, t.Text); }

            void Pointer(float x, float y)
            {
                using (var path = new GraphicsPath())
                {
                    path.AddPolygon(new[]
                    {
                        new PointF(x, y), new PointF(x, y + 15), new PointF(x + 3.5f, y + 11.8f), new PointF(x + 6f, y + 17.4f),
                        new PointF(x + 8.6f, y + 16.2f), new PointF(x + 6.1f, y + 10.8f), new PointF(x + 10.8f, y + 10.6f),
                    });
                    g.FillPath(p.B(Color.White), path);
                    g.DrawPath(p.P(Color.FromArgb(24, 26, 34), 1.2f), path);
                }
            }

            void Avatar(float cx, float cy, float r, string letter, Color ink)
            {
                p.Circle(cx, cy, r, ink);
                p.TextCenter(letter, Ink.Semi(r * 1.05f), Color.White, cx, cy);
            }

            static readonly Color RaniInk = Color.FromArgb(120, 100, 184), BayuInk = Color.FromArgb(44, 126, 138);

            // One message: face, sender, words
            void Message(RectangleF r, string who, string words, Color ink, bool gone = false)
            {
                float cy = r.Y + r.Height / 2;
                if (gone) p.Alpha = 0.38f;
                Avatar(r.X + 22, cy, 12, who.Substring(0, 1), ink);
                p.Alpha = 1;
                p.Text(who, Ink.Semi(12f), gone ? Dim : t.Text, r.X + 42, cy - 8, r.Width - 52, StringAlignment.Near);
                p.Text(words, Ink.Text(11.5f), Dim, r.X + 42, cy + 8, r.Width - 52, StringAlignment.Near);
            }

            void Dashed(RectangleF r, float radius, Color c)
            {
                using (var path = Ink.Round(r, radius))
                using (var pen = new Pen(c, 1.3f) { DashPattern = new[] { 3f, 2.4f } }) g.DrawPath(pen, path);
            }

            void Arrow(float x0, float y0, float x1, float y1, Color c)
            {
                double a = Math.Atan2(y1 - y0, x1 - x0);
                using (var pen = new Pen(c, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    g.DrawLine(pen, x0, y0, x1, y1);
                    g.DrawLine(pen, x1, y1, x1 - 6 * (float)Math.Cos(a - 0.6), y1 - 6 * (float)Math.Sin(a - 0.6));
                    g.DrawLine(pen, x1, y1, x1 - 6 * (float)Math.Cos(a + 0.6), y1 - 6 * (float)Math.Sin(a + 0.6));
                }
            }

            Color OnWall { get { return Ink.Light ? Color.FromArgb(62, 74, 104) : Color.FromArgb(206, 214, 234); } }

            void Ring(RectangleF r, float radius) { p.StrokeRound(r, radius, t.Accent, 2f); }

            // Context menu; null draws a line
            float Menu(float x, float y, float w, string[] rows, int lit, int faint)
            {
                float h = 8, row = 18;
                foreach (var s in rows) h += s == null ? 7 : row;
                Card(new RectangleF(x, y, w, h), 8);
                float at = y + 4;
                for (int i = 0; i < rows.Length; i++)
                {
                    if (rows[i] == null)
                    {
                        g.DrawLine(p.P(Edge, 1f), x + 9, at + 3.5f, x + w - 9, at + 3.5f);
                        at += 7;
                        continue;
                    }
                    if (i == lit) p.FillRound(new RectangleF(x + 4, at, w - 8, row), 5, Well);
                    p.Text(rows[i], Ink.Text(11.5f), i == faint ? Dim : t.Text, x + 11, at + row / 2, w - 20, StringAlignment.Near);
                    at += row;
                }
                return y + h;
            }

            void Phone(RectangleF r)
            {
                Drop(r, 14);
                p.FillRound(r, 14, Ink.Light ? Color.FromArgb(56, 62, 78) : Color.FromArgb(98, 106, 128));
                p.FillRound(RectangleF.Inflate(r, -3, -3), 11.5f, Face);
                p.FillRound(new RectangleF(r.X + r.Width / 2 - 9, r.Y + 7, 18, 4), 2, Ink.Light ? Color.FromArgb(56, 62, 78) : Color.FromArgb(98, 106, 128));
            }

            void Laptop(RectangleF r)
            {
                Drop(r, 7);
                Color body = Ink.Light ? Color.FromArgb(56, 62, 78) : Color.FromArgb(98, 106, 128);
                p.FillRound(r, 7, body);
                p.FillRound(RectangleF.Inflate(r, -3, -3), 4.5f, Ink.Light ? Color.FromArgb(222, 228, 240) : Color.FromArgb(30, 35, 52));
                p.FillRound(new RectangleF(r.X - 10, r.Bottom + 1, r.Width + 20, 6), 3, body);
            }

            // A file: sheet with folded corner
            void File(float x, float y, float w, string ext, Color ink)
            {
                float h = w * 1.25f, fold = w * 0.28f;
                using (var path = new GraphicsPath())
                {
                    path.AddPolygon(new[] { new PointF(x, y), new PointF(x + w - fold, y), new PointF(x + w, y + fold), new PointF(x + w, y + h), new PointF(x, y + h) });
                    g.FillPath(p.B(Color.FromArgb(244, 246, 250)), path);
                    g.DrawPath(p.P(Color.FromArgb(120, 90, 100, 124), 1f), path);
                }
                g.FillPolygon(p.B(Color.FromArgb(200, 206, 218)), new[] { new PointF(x + w - fold, y), new PointF(x + w, y + fold), new PointF(x + w - fold, y + fold) });
                p.FillRound(new RectangleF(x - 2, y + h * 0.5f, w + 4, h * 0.34f), 3, ink);
                p.TextCenter(ext, Ink.Semi(w * 0.32f), Color.White, x + w / 2, y + h * 0.67f);
            }

            void Folder(float x, float y, float w)
            {
                float h = w * 0.74f;
                p.FillRound(new RectangleF(x, y, w * 0.46f, h * 0.4f), 2.5f, Color.FromArgb(196, 148, 70));
                p.FillRound(new RectangleF(x, y + h * 0.15f, w, h * 0.85f), 3, Color.FromArgb(196, 148, 70));
                p.FillRound(new RectangleF(x, y + h * 0.3f, w, h * 0.7f), 3, Color.FromArgb(228, 184, 104));
            }

            void Photo(RectangleF r, float radius)
            {
                using (var path = Ink.Round(r, radius))
                {
                    var keep = g.Save();
                    g.SetClip(path, CombineMode.Intersect);
                    PaintPhoto(g, r);
                    g.Restore(keep);
                }
            }

            void Button(RectangleF r, string text, bool main)
            {
                p.FillRound(r, r.Height / 2, main ? t.Accent : Well);
                p.TextCenter(text, Ink.Semi(11f), main ? t.OnAccent : t.Text, r.X + r.Width / 2, r.Y + r.Height / 2);
            }

            // Typed field with caret and send button
            void Field(RectangleF r, string text, bool typed)
            {
                p.FillRound(r, r.Height / 2, Well);
                var f = Ink.Text(12f);
                p.Text(text, f, typed ? t.Text : Dim, r.X + 13, r.Y + r.Height / 2, r.Width - r.Height - 16, StringAlignment.Near);
                if (typed)
                {
                    float at = r.X + 14 + Math.Min(p.Measure(text, f), r.Width - r.Height - 18);
                    p.FillRound(new RectangleF(at, r.Y + r.Height / 2 - 7, 1.4f, 14), 0.7f, t.Text);
                }
                float d = r.Height - 8, cx = r.Right - 4 - d / 2, cy = r.Y + r.Height / 2;
                p.Circle(cx, cy, d / 2, t.Accent);
                using (var pen = new Pen(t.OnAccent, 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    g.DrawLine(pen, cx, cy + 4.5f, cx, cy - 4.5f);
                    g.DrawLine(pen, cx, cy - 4.5f, cx - 3.8f, cy - 0.8f);
                    g.DrawLine(pen, cx, cy - 4.5f, cx + 3.8f, cy - 0.8f);
                }
            }

            void Tick(float cx, float cy, float r)
            {
                p.Circle(cx, cy, r, t.Positive);
                p.Check(cx, cy, r, Ink.Light ? Color.White : Color.FromArgb(16, 20, 16), 1f);
            }

            static string Clock(int h, int m) { return Fmt.Clock(new DateTime(2026, 1, 7, h, m, 0)); }

            // Menu words without their access keys
            static string Plain(string menu)
            {
                string s = Lang.T(menu);
                int at = s.IndexOf("(&", StringComparison.Ordinal);
                return (at > 0 ? s.Substring(0, at).TrimEnd() : s).Replace("&", "");
            }

            // The 21 pictures

            void Letak()
            {
                p.Alpha = 0.55f;
                Card(new RectangleF(96, 50, 148, 98), 9);
                Lines(110, 72, 118, 5, 13);
                p.Alpha = 1;
                foreach (var r in new[] { new RectangleF(10, 9, 60, 21), new RectangleF(270, 9, 60, 21), new RectangleF(10, 60, 21, 60), new RectangleF(309, 60, 21, 60) })
                {
                    p.FillRound(r, 10.5f, Ink.A(t.Bg, 0.45f));
                    Dashed(r, 10.5f, OnWall);
                }
                Isle(170, 9, 84, 24, true);
                Ring(new RectangleF(129, 10, 82, 22), 11);
                Arrow(121, 20, 80, 20, OnWall);
                Arrow(219, 20, 260, 20, OnWall);
                Arrow(121, 36, 42, 74, OnWall);
                Arrow(219, 36, 298, 74, OnWall);
            }

            void HanyaDock()
            {
                Dashed(new RectangleF(132, 8, 76, 20), 10, Ink.A(OnWall, 0.7f));
                var note = new RectangleF(68, 58, 204, 48);
                Card(note, 16);
                Message(note, "Rani", Lang.T("Besok kita mulai jam 9, ya"), RaniInk);
                Capsule(new RectangleF(61, 118, 218, 42));
                for (int i = 0; i < 6; i++)
                {
                    App(i, 82 + i * 35.2f, 137, 26);
                    if (i < 3) Dot(82 + i * 35.2f, 155);
                }
            }

            void Urungkan()
            {
                var box = new RectangleF(36, 12, 268, 146);
                Card(box, 20);
                p.Text(Lang.T("Pesan"), Ink.Semi(13f), t.Text, 54, 30, 120, StringAlignment.Near);
                Message(new RectangleF(44, 42, 252, 36), "Bayu", Lang.T("Catatannya sudah kukirim"), BayuInk);
                Message(new RectangleF(44, 80, 252, 36), "Rani", Lang.T("Besok kita mulai jam 9, ya"), RaniInk, true);
                Dashed(new RectangleF(47, 81, 246, 34), 11, Dim);
                var f = Ink.Semi(12f);
                string gone = Lang.T("Pesan dihapus"), undo = Lang.T("Urungkan");
                float gw = p.Measure(gone, f), uw = p.Measure(undo, f) + 24, w = 18 + gw + 12 + uw + 5;
                var bar = new RectangleF(170 - w / 2, 121, w, 30);
                p.FillRound(bar, 15, Ink.Mix(t.Bg, t.Text, Ink.Light ? 0.1f : 0.24f));
                p.Text(gone, f, t.Text, bar.X + 16, 136, gw + 4, StringAlignment.Near);
                var btn = new RectangleF(bar.Right - uw - 4, 125, uw, 22);
                p.FillRound(btn, 11, t.Accent);
                p.TextCenter(undo, f, t.OnAccent, btn.X + uw / 2, 136);
                Pointer(btn.Right - 12, 139);
            }

            // Script rolling under the camera
            void Naskah()
            {
                p.Circle(170, 9, 3, Dim);
                var r = new RectangleF(34, 18, 272, 116);
                Drop(r, 22);
                p.FillRound(r, 22, t.Bg);
                p.StrokeRound(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), 21.5f, Edge, 1f);
                string all = Lang.T("Halo, ini contoh naskah. Naskah bergerak pelan supaya mudah dibaca.");
                int cut = all.IndexOf(". ", StringComparison.Ordinal) + 1;
                p.TextCenter(all.Substring(0, cut), Ink.Semi(14f), t.Text, 170, 50);
                string rest = all.Substring(cut + 1);
                int mid = rest.IndexOf(' ', rest.Length / 2);
                p.TextCenter(rest.Substring(0, mid), Ink.Semi(14f), Dim, 170, 78);
                p.TextCenter(rest.Substring(mid + 1), Ink.Semi(14f), Dim, 170, 106);
            }

            // Right-click menu under the island
            void IslandMenu()
            {
                if (ring != "screentext" && id != "island-menu") return;
                bool text = ring == "screentext";
                Menu(92, 54, 156, new[] { Lang.T("Mini"), Lang.T("Catatan kilat"), Lang.T("Salin teks dari layar"), null, Lang.T("Pengaturan…") }, text ? 2 : 4, -1);
                Pointer(224, text ? 104 : 129);
            }

            void MenuLirik()
            {
                if (id == "musik-jendela") { LirikGeser(); return; }
                if (id == "musik-bahasa") { LirikBahasa(); return; }
                Card(new RectangleF(12, 10, 256, 150), 14);
                p.Text(Lang.T("Contoh lagu"), Ink.Semi(11f), Dim, 28, 27, 200, StringAlignment.Near);
                p.Text(Lang.T("Baris ini sedang dinyanyikan"), Ink.DisplayBold(14f), t.Text, 28, 53, 228, StringAlignment.Near);
                p.Text(Lang.T("Baris berikutnya menyusul"), Ink.Semi(12.5f), Dim, 28, 75, 228, StringAlignment.Near);
                // Own lyric file, dragged in
                Dashed(new RectangleF(24, 98, 100, 50), 9, Dim);
                File(40, 105, 28, "LRC", Color.FromArgb(188, 82, 108));
                Arrow(104, 123, 80, 123, Dim);
                Menu(156, 92, 172, new[] { Lang.T("Versi lirik") + "  ▸", Lang.T("Huruf latin"), Lang.T("Terjemahan") }, 0, -1);
                Pointer(256, 100);
            }

            // Window stretched by its corner
            void LirikGeser()
            {
                Dashed(new RectangleF(28, 12, 284, 146), 16, OnWall);
                Card(new RectangleF(28, 12, 232, 112), 14);
                p.Text(Lang.T("Contoh lagu"), Ink.Semi(11f), Dim, 44, 30, 200, StringAlignment.Near);
                p.Text(Lang.T("Baris ini sedang dinyanyikan"), Ink.DisplayBold(14f), t.Text, 44, 57, 206, StringAlignment.Near);
                p.Text(Lang.T("Baris berikutnya menyusul"), Ink.Semi(12.5f), Dim, 44, 80, 206, StringAlignment.Near);
                p.Text(Lang.T("Lirik mengikuti lagunya"), Ink.Semi(12.5f), Dim, 44, 101, 206, StringAlignment.Near);
                Arrow(266, 129, 298, 148, OnWall);
                Pointer(256, 120);
            }

            // Own letters, Latin letters, translation
            void LirikBahasa()
            {
                Card(new RectangleF(40, 14, 260, 142), 14);
                p.Text(Lang.T("Contoh lagu"), Ink.Semi(11f), Dim, 58, 33, 200, StringAlignment.Near);
                p.Text("\uC624\uB298\uB3C4 \uCC9C\uCC9C\uD788 \uAC78\uC5B4\uC694", Ink.DisplayBold(16f), t.Text, 58, 64, 226, StringAlignment.Near);
                Tagged(94, Lang.T("Huruf latin"), "oneuldo cheoncheonhi georeoyo");
                Tagged(126, Lang.T("Terjemahan"), Lang.T("Hari ini pun berjalan pelan"));
            }

            void Tagged(float y, string tag, string words)
            {
                p.Text(tag, Ink.Text(11f), Dim, 58, y - 4, 226, StringAlignment.Near);
                p.Text(words, Ink.Semi(12f), t.Text, 58, y + 11, 226, StringAlignment.Near);
            }

            void PesanGanda()
            {
                Phone(new RectangleF(48, 8, 62, 96));
                SmallNote(new RectangleF(54, 30, 50, 26));
                Laptop(new RectangleF(204, 22, 96, 62));
                SmallNote(new RectangleF(227, 41, 50, 24));
                Arrow(118, 82, 136, 103, OnWall);
                Arrow(212, 97, 204, 105, OnWall);
                var one = new RectangleF(60, 112, 220, 48);
                Card(one, 16);
                Message(one, "Rani", Lang.T("Besok kita mulai jam 9, ya"), RaniInk);
                p.Circle(one.Right - 7, one.Y + 4, 9, t.Accent);
                p.TextCenter("1", Ink.Semi(11.5f), t.OnAccent, one.Right - 7, one.Y + 4);
            }

            void SmallNote(RectangleF r)
            {
                p.FillRound(r, 7, Well);
                float cy = r.Y + r.Height / 2;
                p.Circle(r.X + 10, cy, 5, RaniInk);
                p.FillRound(new RectangleF(r.X + 19, cy - 6, 20, 3.5f), 1.7f, t.Text);
                p.FillRound(new RectangleF(r.X + 19, cy + 1.5f, 26, 3.5f), 1.7f, Dim);
            }

            void Qr()
            {
                var tile = new RectangleF(24, 22, 126, 126);
                Drop(tile, 12);
                p.FillRound(tile, 12, Color.White);
                FakeCode(new RectangleF(33, 31, 108, 108));
                var f = Ink.Semi(11f);
                string sample = Lang.T("Contoh");
                float w = p.Measure(sample, f) + 16;
                p.FillRound(new RectangleF(87 - w / 2, 75, w, 20), 6, Color.White);
                p.TextCenter(sample, f, Color.FromArgb(24, 28, 40), 87, 85);
                var phone = new RectangleF(236, 12, 78, 146);
                Phone(phone);
                // What the phone's camera sees
                using (var pen = new Pen(t.Accent, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    foreach (var c in new[] { new[] { 250f, 38f, 1f, 1f }, new[] { 300f, 38f, -1f, 1f }, new[] { 250f, 88f, 1f, -1f }, new[] { 300f, 88f, -1f, -1f } })
                    {
                        g.DrawLine(pen, c[0], c[1], c[0] + 11 * c[2], c[1]);
                        g.DrawLine(pen, c[0], c[1], c[0], c[1] + 11 * c[3]);
                    }
                p.FillRound(new RectangleF(257, 45, 36, 36), 3, Color.White);
                FakeCode(new RectangleF(260, 48, 30, 30));
                using (var beam = new Pen(OnWall, 1.3f) { DashPattern = new[] { 3f, 3f } })
                {
                    g.DrawLine(beam, 156, 34, 230, 52);
                    g.DrawLine(beam, 156, 92, 230, 78);
                }
                Photo(new RectangleF(252, 104, 46, 34), 6);
                Photo(new RectangleF(180, 112, 34, 26), 5);
                Arrow(230, 125, 219, 125, OnWall);
                Arrow(175, 125, 160, 125, OnWall);
            }

            // Looks like a code, leads nowhere
            void FakeCode(RectangleF r)
            {
                const int n = 21;
                float m = r.Width / n;
                var ink = p.B(Color.FromArgb(20, 24, 34));
                uint seed = 0x5EED1234;
                var keep = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.None;
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        seed = seed * 1664525 + 1013904223;
                        bool corner = (x < 8 && y < 8) || (x > 12 && y < 8) || (x < 8 && y > 12);
                        if (!corner && (seed >> 28) % 2 == 0) g.FillRectangle(ink, r.X + x * m, r.Y + y * m, m + 0.2f, m + 0.2f);
                    }
                foreach (var c in new[] { new PointF(0, 0), new PointF(14, 0), new PointF(0, 14) })
                {
                    float x = r.X + c.X * m, y = r.Y + c.Y * m;
                    g.FillRectangle(ink, x, y, 7 * m, 7 * m);
                    g.FillRectangle(p.B(Color.White), x + m, y + m, 5 * m, 5 * m);
                    g.FillRectangle(ink, x + 2 * m, y + 2 * m, 3 * m, 3 * m);
                }
                g.SmoothingMode = keep;
            }

            void Rapikan()
            {
                Window(new RectangleF(12, 10, 316, 150), "Downloads");
                Tilted(48, 66, -9, "PDF", Color.FromArgb(188, 70, 70));
                Tilted(92, 54, 7, "JPG", Color.FromArgb(44, 126, 138));
                Tilted(132, 72, -5, "ZIP", Color.FromArgb(120, 100, 184));
                Tilted(66, 118, 10, "DOC", Color.FromArgb(66, 110, 190));
                Tilted(112, 122, -8, "PNG", Color.FromArgb(44, 126, 138));
                Arrow(158, 88, 188, 88, t.Text);
                string[] names = { Lang.T("Dokumen"), Lang.T("Gambar"), Lang.T("Arsip") };
                for (int i = 0; i < 3; i++)
                {
                    float y = 40 + i * 38;
                    Folder(204, y, 34);
                    p.Text(names[i], Ink.Semi(12f), t.Text, 248, y + 13, 72, StringAlignment.Near);
                }
            }

            void Tilted(float cx, float cy, float angle, string ext, Color ink)
            {
                var keep = g.Save();
                g.TranslateTransform(cx, cy);
                g.RotateTransform(angle);
                File(-15, -18, 30, ext, ink);
                g.Restore(keep);
            }

            void Edit()
            {
                Window(new RectangleF(12, 8, 316, 154), Lang.T("Edit gambar"));
                var pic = new RectangleF(22, 32, 196, 120);
                Photo(pic, 6);
                var cut = new RectangleF(44, 44, 152, 92);
                // Outside the crop goes dark
                using (var region = new Region(pic))
                {
                    region.Exclude(cut);
                    g.FillRegion(p.B(Color.FromArgb(140, 10, 12, 18)), region);
                }
                using (var pen = new Pen(Color.FromArgb(226, 60, 60), 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawBezier(pen, 130, 76, 122, 50, 178, 42, 172, 72);
                // Hidden part, in coarse squares
                Color[] blocks = { Color.FromArgb(94, 122, 134), Color.FromArgb(58, 88, 96), Color.FromArgb(120, 146, 160), Color.FromArgb(76, 104, 114) };
                for (int y = 0; y < 3; y++)
                    for (int x = 0; x < 8; x++) g.FillRectangle(p.B(blocks[(x * 3 + y * 5 + x * y) % 4]), 54 + x * 9, 102 + y * 9, 9, 9);
                g.DrawRectangle(p.P(Color.White, 1.4f), cut.X, cut.Y, cut.Width, cut.Height);
                foreach (var c in new[] { new PointF(cut.X, cut.Y), new PointF(cut.Right, cut.Y), new PointF(cut.X, cut.Bottom), new PointF(cut.Right, cut.Bottom) })
                    p.FillRound(new RectangleF(c.X - 4, c.Y - 4, 8, 8), 2, Color.White);
                string[] tools = { Lang.T("Potong"), Lang.T("Coret"), Lang.T("Samarkan") };
                char[] marks = { '\uE7A8', '\uE70F', '\uE727' };
                for (int i = 0; i < 3; i++)
                {
                    var r = new RectangleF(228, 34 + i * 34, 90, 28);
                    p.FillRound(r, 9, i == 0 ? t.Accent : Well);
                    Color ink = i == 0 ? t.OnAccent : t.Text;
                    p.Icon(marks[i], 13f, ink, r.X + 15, r.Y + 14);
                    p.Text(tools[i], Ink.Semi(11f), ink, r.X + 27, r.Y + 14, 60, StringAlignment.Near);
                }
            }

            void Cermin()
            {
                float cx = 90, cy = 66, rad = 50;
                using (var lens = new GraphicsPath())
                {
                    lens.AddEllipse(cx - rad, cy - rad, rad * 2, rad * 2);
                    p.Circle(cx, cy + 3, rad + 3, Color.FromArgb(50, 0, 0, 0));
                    var keep = g.Save();
                    g.SetClip(lens, CombineMode.Intersect);
                    Color a = Color.FromArgb(236, 160, 84), b = Color.FromArgb(70, 102, 112);
                    const float cell = 11.2f;
                    for (int y = -5; y <= 5; y++)
                        for (int x = -5; x <= 5; x++)
                        {
                            float k = Ease.Clamp01((x + y + 6 + ((x * 7 + y * 3) & 3)) / 14f);
                            g.FillRectangle(p.B(x == 0 && y == 0 ? a : Ink.Mix(a, b, k)), cx + (x - 0.5f) * cell, cy + (y - 0.5f) * cell, cell - 0.6f, cell - 0.6f);
                        }
                    g.Restore(keep);
                    g.DrawPath(p.P(Color.White, 3f), lens);
                    g.DrawPath(p.P(Color.FromArgb(120, 20, 24, 36), 1f), lens);
                }
                g.DrawRectangle(p.P(Color.FromArgb(24, 26, 34), 3.4f), cx - 6.4f, cy - 6.4f, 12.4f, 12.4f);
                g.DrawRectangle(p.P(Color.White, 1.6f), cx - 6.4f, cy - 6.4f, 12.4f, 12.4f);
                var tag = new RectangleF(48, 122, 84, 22);
                Card(tag, 11);
                p.Circle(62, 133, 5.5f, Color.FromArgb(236, 160, 84));
                p.Text("#ECA054", Ink.Mono(11.5f), t.Text, 72, 133, 60, StringAlignment.Near);
                p.TextCenter(Lang.T("Ambil warna"), Ink.Semi(11f), OnWall, 90, 156);
                var view = new RectangleF(184, 16, 134, 128);
                Drop(view, 18);
                using (var frame = Ink.Round(view, 18))
                {
                    using (var room = new LinearGradientBrush(RectangleF.Inflate(view, 1, 1), Color.FromArgb(196, 176, 152), Color.FromArgb(142, 124, 112), 90f)) g.FillPath(room, frame);
                    var keep = g.Save();
                    g.SetClip(frame, CombineMode.Intersect);
                    p.FillRound(new RectangleF(200, 30, 26, 42), 3, Color.FromArgb(214, 226, 236));
                    // Someone looking at the camera
                    using (var body = new GraphicsPath())
                    {
                        body.AddEllipse(203, 114, 96, 90);
                        g.FillPath(p.B(Color.FromArgb(64, 86, 138)), body);
                    }
                    p.FillRound(new RectangleF(242, 96, 18, 26), 8, Color.FromArgb(206, 156, 122));
                    g.FillEllipse(p.B(Color.FromArgb(62, 44, 38)), 226, 42, 50, 54);
                    g.FillEllipse(p.B(Color.FromArgb(226, 178, 142)), 230, 52, 42, 54);
                    p.Circle(243, 78, 2.3f, Color.FromArgb(44, 34, 32));
                    p.Circle(259, 78, 2.3f, Color.FromArgb(44, 34, 32));
                    using (var pen = new Pen(Color.FromArgb(128, 70, 58), 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(pen, 244, 82, 14, 10, 20, 140);
                    g.Restore(keep);
                    g.DrawPath(p.P(Color.FromArgb(180, 255, 255, 255), 1.6f), frame);
                }
                p.TextCenter(Lang.T("Cermin kamera"), Ink.Semi(11f), OnWall, 251, 156);
            }

            void SuruhSekali()
            {
                Card(new RectangleF(12, 20, 316, 130), 18);
                p.Text(Lang.T("Suruh Tepi"), Ink.Semi(12.5f), t.Text, 30, 38, 160, StringAlignment.Near);
                Field(new RectangleF(24, 52, 292, 34), Lang.T("ingetin angkat jemuran jam 4 sore"), true);
                p.Circle(42, 118, 14, Well);
                p.Icon(Ink.IcoBell, 14f, t.Text, 42, 118);
                p.Text(Lang.T("Angkat jemuran"), Ink.Semi(12.5f), t.Text, 66, 110, 190, StringAlignment.Near);
                p.Text(Lang.T("Hari ini") + " · " + Fmt.Hm(new DateTime(2026, 1, 7, 16, 0, 0)), Ink.Text(11.5f), Dim, 66, 127, 190, StringAlignment.Near);
                Tick(298, 118, 9);
            }

            void Suruh()
            {
                Window(new RectangleF(24, 8, 292, 154), Lang.T("Suruh Tepi"));
                float y = 31;
                y = Said(y, Lang.T("timer 10 menit"));
                y = Answer(y, Lang.F("Timer {0}", Lang.F("{0} menit", 10)), Ink.IcoTimer);
                y = Said(y, Lang.T("Tepi, dock di kiri"));
                Answer(y, Lang.T("Dock pindah ke kiri"), '\uE73E');
                Field(new RectangleF(34, 129, 272, 26), Lang.T("Tanya atau suruh Tepi…"), false);
            }

            // Own words on the right
            float Said(float y, string words)
            {
                var f = Ink.Text(11.5f);
                float w = Math.Min(200, p.Measure(words, f) + 22);
                p.FillRound(new RectangleF(304 - w, y, w, 20), 10, t.Accent);
                p.Text(words, f, t.OnAccent, 304 - w + 11, y + 10, w - 18, StringAlignment.Near);
                return y + 24;
            }

            float Answer(float y, string words, char glyph)
            {
                p.Circle(44, y + 10, 9, Well);
                p.Icon(glyph, 9.5f, t.Text, 44, y + 10);
                p.Text(words, Ink.Text(11.5f), t.Text, 60, y + 10, 200, StringAlignment.Near);
                return y + 24;
            }

            void Obrolan()
            {
                Window(new RectangleF(24, 8, 292, 154), Lang.T("Suruh Tepi"));
                Said(34, Lang.T("Kenapa langit biru?"));
                p.Circle(44, 72, 9, Well);
                Eyes(44, 72, 0.62f);
                p.TextBox(Lang.T("Cahaya biru paling banyak dihamburkan udara, jadi langit tampak biru dari semua arah."), Ink.Text(12f), t.Text, new RectangleF(60, 62, 226, 52));
                Field(new RectangleF(34, 128, 272, 27), Lang.T("Tanya atau suruh Tepi…"), false);
            }

            void HpIzin()
            {
                Laptop(new RectangleF(24, 40, 142, 90));
                Isle(95, 45, 74, 16, false);
                p.FillRound(new RectangleF(66, 51, 34, 4), 2, t.Text);
                p.FillRound(new RectangleF(40, 72, 110, 46), 6, Face);
                Lines(50, 82, 88, 3, 11);
                using (var pen = new Pen(OnWall, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    for (int i = 0; i < 3; i++) g.DrawArc(pen, 172 - i * 6, 80 - 7 - i * 6, 14 + i * 12, 14 + i * 12, -38, 76);
                var phone = new RectangleF(214, 6, 104, 158);
                Phone(phone);
                p.Text(Lang.T("Agen contoh"), Ink.Semi(11.5f), t.Text, 225, 30, 86, StringAlignment.Near);
                p.Text(Lang.T("catatan.txt"), Ink.Mono(10.5f), Dim, 225, 46, 86, StringAlignment.Near);
                p.FillRound(new RectangleF(223, 57, 86, 42), 7, Well);
                p.FillRound(new RectangleF(229, 65, 58, 4), 2, Quiet);
                p.FillRound(new RectangleF(229, 76, 66, 5), 2, t.Negative);
                p.FillRound(new RectangleF(229, 87, 70, 5), 2, t.Positive);
                Button(new RectangleF(223, 105, 86, 23), Lang.T("Izinkan"), true);
                Button(new RectangleF(223, 132, 86, 23), Lang.T("Tolak"), false);
            }

            void Transkrip()
            {
                Window(new RectangleF(12, 8, 316, 154), Lang.T("Rapat contoh"));
                Spoken(34, Lang.T("Kamu"), Lang.T("Besok kita mulai jam 9, ya"), RaniInk);
                Spoken(74, Lang.T("Lawan bicara"), Lang.T("Oke, catatannya kukirim"), BayuInk);
                Spoken(114, Lang.T("Kamu"), Lang.T("Aku siapkan ruangannya"), RaniInk);
                p.FillRound(new RectangleF(198, 30, 122, 124), 9, Well);
                p.Text(Lang.T("Ringkasan rapat"), Ink.Semi(11.5f), t.Text, 208, 44, 106, StringAlignment.Near);
                Lines(208, 56, 100, 3, 9);
                p.Text(Lang.T("Daftar tugas"), Ink.Semi(11.5f), t.Text, 208, 98, 106, StringAlignment.Near);
                string[] todo = { Lang.T("Kirim catatan"), Lang.T("Siapkan ruangan") };
                for (int i = 0; i < 2; i++)
                {
                    float y = 116 + i * 20;
                    p.StrokeRound(new RectangleF(208.5f, y - 5.5f, 11, 11), 3, Dim, 1.3f);
                    p.Text(todo[i], Ink.Text(11f), t.Text, 225, y, 92, StringAlignment.Near);
                }
            }

            void Spoken(float y, string who, string words, Color ink)
            {
                p.Circle(30, y + 12, 7, ink);
                p.Text(who, Ink.Semi(11f), Dim, 44, y + 5, 140, StringAlignment.Near);
                p.Text(words, Ink.Text(11.5f), t.Text, 44, y + 20, 150, StringAlignment.Near);
            }

            void Tata()
            {
                Window(new RectangleF(8, 8, 159, 154), Lang.T("Catatan"));
                Lines(22, 38, 130, 3, 13);
                Window(new RectangleF(173, 8, 159, 154), Lang.T("Foto contoh.png"));
                Photo(new RectangleF(183, 34, 139, 118), 6);
                Ring(new RectangleF(7, 7, 161, 156), 10);
                // Where the window came from
                var was = new RectangleF(98, 84, 142, 66);
                for (int i = 0; i < 2; i++)
                {
                    var keep = g.Save();
                    g.SetClip(new RectangleF(i * 170, 0, 170, SketchH), CombineMode.Intersect);
                    Dashed(was, 9, i == 0 ? t.Text : Color.White);
                    g.Restore(keep);
                }
                Arrow(88, 117, 50, 117, t.Text);
            }

            void MenuIkon()
            {
                Capsule(new RectangleF(30, 124, 280, 40));
                for (int i = 0; i < 7; i++)
                {
                    App(new[] { 0, 2, 6, 1, 4, 5, 8 }[i], 54 + i * 38.6f, 142, 25);
                    if (i < 3) Dot(54 + i * 38.6f, 159.5f);
                }
                Ring(new RectangleF(76.6f, 126.5f, 32, 31), 10);
                Menu(70, 4, 190, new[] { Lang.T("Terbaru"), Lang.T("Laporan contoh.pdf"), Lang.T("Foto contoh.png"), null, Lang.T("Lepas dari Dock"), Lang.T("Akhiri tugas") }, 1, 0);
                Pointer(212, 34);
            }

            void Grup()
            {
                Capsule(new RectangleF(34, 118, 272, 44));
                App(0, 60, 138, 28);
                App(5, 98, 138, 28);
                Ring(new RectangleF(81, 121, 34, 34), 11);
                // One icon dragged onto another
                p.Alpha = 0.88f;
                App(3, 114, 104, 28);
                p.Alpha = 1;
                Pointer(118, 104);
                var open = new RectangleF(156, 28, 140, 74);
                Card(open, 16);
                p.TextCenter(Lang.T("Grup contoh"), Ink.Semi(12f), t.Text, 226, 45);
                for (int i = 0; i < 3; i++) App(new[] { 1, 4, 7 }[i], 186 + i * 40, 75, 28);
                Arrow(226, 114, 226, 107, OnWall);
                p.FillRound(new RectangleF(210, 122, 32, 32), 9, Well);
                for (int i = 0; i < 3; i++) App(new[] { 1, 4, 7 }[i], 219 + i % 2 * 14, 131 + i / 2 * 14, 11.5f);
                App(6, 272, 138, 28);
                App(8, 172, 138, 28);
                App(2, 136, 138, 28);
            }

            void Tumpukan()
            {
                Capsule(new RectangleF(60, 122, 220, 40));
                App(0, 84, 140, 25);
                App(1, 118, 140, 25);
                g.DrawLine(p.P(Quiet, 1f), 138, 131, 138, 150);
                Folder(155, 130, 27);
                p.FillRound(new RectangleF(191.5f, 127.5f, 25, 25), 6.3f, AppInk[6]);
                p.Icon('\uE896', 14f, Color.White, 204, 140);
                p.Circle(216, 129, 6.5f, t.Accent);
                p.TextCenter("2", Ink.Semi(9.5f), t.OnAccent, 216, 129);
                App(6, 246, 140, 25);
                Card(new RectangleF(72, 8, 194, 106), 16);
                p.Text(Lang.T("Folder contoh"), Ink.Semi(12f), t.Text, 88, 25, 150, StringAlignment.Near);
                for (int i = 0; i < 8; i++)
                {
                    float x = 88 + i % 4 * 44, y = 38 + i / 4 * 37;
                    if (i % 3 == 1) Photo(new RectangleF(x, y + 3, 32, 25), 4);
                    else File(x + 4, y, 23, i % 2 == 0 ? "PDF" : "DOC", i % 2 == 0 ? Color.FromArgb(188, 70, 70) : Color.FromArgb(66, 110, 190));
                }
            }

            void Start()
            {
                Card(new RectangleF(54, 6, 232, 172), 16);
                var find = new RectangleF(66, 16, 208, 26);
                p.FillRound(find, 13, Well);
                p.Icon('\uE721', 11f, Dim, 80, 29);
                p.Text(Lang.T("Cari aplikasi, berkas, dan pengaturan"), Ink.Text(11f), Dim, 92, 29, 178, StringAlignment.Near);
                p.Text(Lang.T("Disematkan"), Ink.Semi(11.5f), t.Text, 68, 55, 140, StringAlignment.Near);
                for (int i = 0; i < 6; i++) App(i, 82 + i * 35.2f, 79, 25);
                for (int i = 0; i < 4; i++) App(6 + i, 82 + i * 35.2f, 112, 25);
                g.DrawLine(p.P(Edge, 1f), 68, 131, 272, 131);
                p.Text(Lang.T("Semua aplikasi"), Ink.Semi(11.5f), t.Text, 68, 143, 140, StringAlignment.Near);
                App(6, 76, 161, 13);
                p.Text(Lang.T("Aplikasi contoh"), Ink.Text(11f), t.Text, 90, 161, 120, StringAlignment.Near);
            }

            void Daya()
            {
                Card(new RectangleF(10, 60, 158, 120), 16);
                Lines(26, 78, 126, 2, 13);
                g.DrawLine(p.P(Edge, 1f), 22, 128, 156, 128);
                Avatar(34, 147, 11, Lang.T("Kamu").Substring(0, 1), RaniInk);
                p.Text(Lang.T("Kamu"), Ink.Semi(11.5f), t.Text, 51, 147, 60, StringAlignment.Near);
                p.FillRound(new RectangleF(130, 134, 26, 26), 9, Well);
                p.Icon('\uE7E8', 13f, t.Text, 143, 147);
                Ring(new RectangleF(129, 133, 28, 28), 10);
                Menu(48, 58, 116, new[] { Plain("Tidur"), Plain("&Matikan"), Plain("Mulai &ulang") }, 1, -1);
                Capsule(new RectangleF(186, 128, 146, 36));
                for (int i = 0; i < 3; i++) App(i, 246 + i * 33, 145, 23);
                // Start button, right-clicked
                for (int i = 0; i < 4; i++) p.FillRound(new RectangleF(204 + i % 2 * 9, 137 + i / 2 * 9, 7.6f, 7.6f), 1.6f, t.Text);
                Ring(new RectangleF(197, 130.5f, 30, 30), 9);
                Menu(176, 8, 156, new[] { Plain("&Task Manager"), Plain("Term&inal"), Plain("Pengelola Perangkat (&M)"), Plain("Pe&ngaturan"), Plain("File &Explorer") }, 0, -1);
                Pointer(216, 148);
            }

            void Bar()
            {
                p.Alpha = 0.75f;
                Card(new RectangleF(44, 48, 252, 140), 9);
                Lines(62, 72, 212, 6, 15);
                p.Alpha = 1;
                g.FillRectangle(p.B(t.Bg), 0, 0, SketchW, 30);
                g.DrawLine(p.P(Edge, 1f), 0, 30, SketchW, 30);
                Eyes(18, 15, 1);
                float x = 34;
                p.Text(Lang.T("Catatan"), Ink.Semi(11.5f), t.Text, x, 15, 60, StringAlignment.Near);
                x += p.Measure(Lang.T("Catatan"), Ink.Semi(11.5f)) + 11;
                p.Text(Lang.T("Berkas"), Ink.Text(11.5f), t.Text, x, 15, 128 - x, StringAlignment.Near);
                Isle(170, 4, 70, 22, false);
                p.FillRound(new RectangleF(186, 11, 2.4f, 8), 1.2f, t.Accent);
                p.FillRound(new RectangleF(190, 8.5f, 2.4f, 13), 1.2f, t.Accent);
                p.FillRound(new RectangleF(194, 12, 2.4f, 6), 1.2f, t.Accent);
                p.FillRound(new RectangleF(143, 9, 12, 12), 3.5f, AppInk[3]);
                p.FillRound(new RectangleF(159, 13, 21, 4), 2, t.Text);
                p.Icon(Ink.IcoWifi, 12f, t.Text, 232, 15);
                p.Icon(Ink.IcoVol2, 12f, t.Text, 252, 15);
                p.Battery(264, 15, 0.8f, t.Text, false);
                p.TextRight(Clock(9, 41), Ink.Text(11.5f), t.Text, 330, 15);
                Ring(ring == "all" ? new RectangleF(4, 3, SketchW - 8, 24) : ring == "right" ? new RectangleF(220, 3, 116, 24) : new RectangleF(4, 3, 126, 24), 8);
            }

            void Dock()
            {
                if (id == "start-kapsul") { Kapsul(); return; }
                if (id != "start-cepat" && id != "start-kalender")
                {
                    p.Alpha = 0.75f;
                    Card(new RectangleF(70, 14, 200, 82), 9);
                    Lines(86, 34, 166, 4, 14);
                    p.Alpha = 1;
                }
                Capsule(new RectangleF(8, 112, 324, 46));
                p.Icon(Ink.IcoSun, 15f, t.Warning, 28, 135);
                p.Text("29°", Ink.Semi(13f), t.Text, 40, 135, 34, StringAlignment.Near);
                g.DrawLine(p.P(Quiet, 1f), 76, 123, 76, 147);
                for (int i = 0; i < 5; i++)
                {
                    if (i == 4 && id == "isi-rak") { Tray(96 + i * 32, 132); continue; }
                    App(i, 96 + i * 32, 132, 25);
                    if (i == 1 || i == 3) Dot(96 + i * 32, 150);
                }
                g.DrawLine(p.P(Quiet, 1f), 244, 123, 244, 147);
                p.Icon('\uE70E', 9f, t.Text, 256, 135);
                p.Icon(Ink.IcoWifi, 12.5f, t.Text, 273, 135);
                p.TextRight(Clock(9, 41), Ink.Semi(12f), t.Text, 322, 135);
                switch (ring)
                {
                    case "open": Ring(new RectangleF(112, 116, 32, 32), 10); break;
                    case "first": Ring(new RectangleF(80, 116, 32, 32), 10); break;
                    case "widgets": Ring(new RectangleF(13, 117, 58, 36), 12); break;
                    case "chev": Ring(new RectangleF(247, 121, 18, 28), 8); break;
                    case "sheet": Ring(id == "start-kalender" ? new RectangleF(283, 117, 44, 36) : new RectangleF(247, 117, 36, 36), 12); break;
                    case "shelf": Ring(new RectangleF(208, 116, 32, 32), 10); break;
                    default: Ring(new RectangleF(10, 114, 320, 42), 15); break;
                }
                switch (id)
                {
                    case "isi-rak":
                        File(206, 58, 26, "PDF", Color.FromArgb(200, 66, 66));
                        Pointer(224, 78);
                        Arrow(218, 98, 218, 110, OnWall);
                        break;
                    case "dock-volume":
                        Card(new RectangleF(78, 82, 100, 26), 13);
                        p.Icon(Ink.IcoVol2, 12f, t.Text, 94, 95);
                        Bar(108, 95, 58, 0.6f);
                        break;
                    case "dock-kosong":
                        Menu(150, 40, 148, new[] { Lang.T("Pengaturan Dock"), Lang.T("Task Manager"), Lang.T("Tampilkan desktop") }, 0, -1);
                        Pointer(240, 124);
                        break;
                    case "start-cepat": Cepat(); break;
                    case "start-kalender": Bulan(); break;
                }
            }

            void Bar(float x, float cy, float w, float part)
            {
                p.FillRound(new RectangleF(x, cy - 2, w, 4), 2, Quiet);
                p.FillRound(new RectangleF(x, cy - 2, w * part, 4), 2, t.Accent);
                p.Circle(x + w * part, cy, 4.5f, t.Accent);
            }

            void Tray(float cx, float cy)
            {
                using (var pen = new Pen(t.Text, 1.5f) { LineJoin = LineJoin.Round })
                using (var path = Ink.Round(new RectangleF(cx - 8, cy - 6, 16, 12.5f), 3.5f))
                {
                    g.DrawPath(pen, path);
                    g.DrawLines(pen, new[] { new PointF(cx - 8, cy), new PointF(cx - 3.6f, cy), new PointF(cx - 2, cy + 2.8f), new PointF(cx + 2, cy + 2.8f), new PointF(cx + 3.6f, cy), new PointF(cx + 8, cy) });
                }
            }

            // Search capsule with its first hits
            void Kapsul()
            {
                string app = Lang.T("Catatan");
                Card(new RectangleF(36, 14, 268, 40), 20);
                p.Icon('\uE721', 14f, Dim, 58, 34);
                var f = Ink.Text(14f);
                string typed = app.Substring(0, 3).ToLowerInvariant();
                p.Text(typed, f, t.Text, 74, 34, 200, StringAlignment.Near);
                p.FillRound(new RectangleF(75 + p.Measure(typed, f), 26, 1.5f, 16), 0.7f, t.Text);
                Card(new RectangleF(36, 62, 268, 96), 14);
                p.FillRound(new RectangleF(42, 68, 256, 28), 8, Well);
                App(2, 60, 82, 20);
                p.Text(app, Ink.Semi(12.5f), t.Text, 78, 82, 200, StringAlignment.Near);
                File(52, 101, 14, "", Color.FromArgb(66, 110, 190));
                p.Text(Lang.T("catatan.txt"), Ink.Text(12.5f), t.Text, 78, 110, 200, StringAlignment.Near);
                p.Icon('\uE8EF', 15f, Dim, 60, 138);
                p.Text("12 × 8 = 96", Ink.Text(12.5f), t.Text, 78, 138, 200, StringAlignment.Near);
            }

            // Quick settings above the Dock's end
            void Cepat()
            {
                Card(new RectangleF(140, 6, 192, 100), 14);
                Tile(new RectangleF(147, 13, 86, 30), Ink.IcoWifi, "Wi-Fi", true);
                p.Icon('\uE76C', 9f, t.OnAccent, 223, 28);
                Tile(new RectangleF(239, 13, 86, 30), Ink.IcoBluetooth, "Bluetooth", false);
                Tile(new RectangleF(147, 48, 86, 30), Ink.IcoQuiet, Lang.T("Senyap"), false);
                Tile(new RectangleF(239, 48, 86, 30), Ink.IcoSun, Lang.T("Gelap"), !Ink.Light);
                p.Icon(Ink.IcoVol2, 12f, t.Text, 157, 92);
                Bar(172, 92, 146, 0.45f);
            }

            void Tile(RectangleF r, char glyph, string name, bool on)
            {
                p.FillRound(r, 9, on ? t.Accent : Well);
                p.Icon(glyph, 12f, on ? t.OnAccent : t.Text, r.X + 14, r.Y + r.Height / 2);
                p.Text(name, Ink.Semi(11f), on ? t.OnAccent : t.Text, r.X + 26, r.Y + r.Height / 2, r.Width - 30, StringAlignment.Near);
            }

            // Month and weather above the Dock's end
            void Bulan()
            {
                Card(new RectangleF(8, 34, 132, 72), 14);
                for (int i = 0; i < 3; i++)
                {
                    float x = 32 + i * 42;
                    p.TextCenter(new DateTime(2026, 1, 7 + i).ToString("ddd", Fmt.Id), Ink.Text(11f), Dim, x, 50);
                    if (i == 0) p.Icon(Ink.IcoSun, 15f, t.Warning, x, 70);
                    else p.Icon('\uE753', 15f, t.Text, x, i == 1 ? 70 : 67);
                    if (i == 2) for (int d = -1; d <= 1; d++) g.DrawLine(p.P(t.Text, 1.3f), x + d * 4 + 1, 75, x + d * 4 - 0.5f, 79);
                    p.TextCenter(29 - i + "°", Ink.Semi(11.5f), t.Text, x, 92);
                }
                Card(new RectangleF(148, 4, 184, 102), 14);
                p.Text(new DateTime(2026, 1, 7).ToString("MMMM yyyy", Fmt.Id), Ink.Semi(11.5f), t.Text, 160, 18, 150, StringAlignment.Near);
                for (int d = 1; d <= 31; d++)
                {
                    int cell = d + 2;
                    float x = 168 + cell % 7 * 24, y = 36 + cell / 7 * 15.2f;
                    if (d == 7) p.Circle(x, y, 7.6f, t.Accent);
                    p.TextCenter(d.ToString(), d == 7 ? Ink.Semi(11f) : Ink.Text(11f), d == 7 ? t.OnAccent : t.Text, x, y);
                }
            }
        }
    }
}
