using System;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    // Window dimmer with a hole
    sealed class KitRedup : Form
    {
        // False leaves the outline only
        public static readonly bool Aktif = true;

        const float Span = 0.2f;
        readonly Func<float, bool> step;
        // Layer with the last hole, dissolving
        KitRedup lama;
        float t;
        bool leaving, silang, ending;
        string shape = "";
        Size made;

        public KitRedup()
        {
            step = Step;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.Black;
            Opacity = 0;
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        // Layered, click through, never active
        protected override CreateParams CreateParams
        {
            get
            {
                var p = base.CreateParams;
                p.ExStyle |= 0x80000 | 0x20 | 0x08000000 | 0x80;
                return p;
            }
        }

        double Full { get { return Ink.Light ? 0.30 : 0.45; } }

        // Hole and card in owner client coordinates
        public static void Sorot(ref KitRedup now, Form owner, Rectangle hole, Rectangle card, int radius, bool follow)
        {
            if (now == null) now = new KitRedup();
            now = now.Ke(owner, hole, card, radius, follow);
        }

        // Returns the layer now in charge
        KitRedup Ke(Form owner, Rectangle hole, Rectangle card, int radius, bool follow)
        {
            var area = owner.RectangleToScreen(owner.ClientRectangle);
            string want = area.Size + " " + hole + " " + card + " " + radius;
            if (Bounds != area) Bounds = area;
            if (lama != null && lama.Visible) lama.Bounds = area;
            if (Visible && want == shape && !leaving) return this;
            // New hole on the other layer
            if (Visible && want != shape && made == area.Size && !follow && !leaving && !Anim.Reduced)
            {
                Settle();
                var next = lama ?? new KitRedup();
                lama = null;
                next.lama = this;
                next.Cut(area.Size, hole, card, radius, want);
                next.silang = true;
                next.Rise(owner, area);
                return next;
            }
            if (want != shape) { Settle(); Cut(area.Size, hole, card, radius, want); }
            leaving = false;
            if (!Visible) Rise(owner, area);
            else Go();
            return this;
        }

        void Rise(Form owner, Rectangle area)
        {
            t = 0;
            leaving = false;
            Opacity = 0;
            Bounds = area;
            Show(owner);
            Bounds = area;
            Go();
        }

        void Cut(Size size, Rectangle hole, Rectangle card, int radius, string want)
        {
            var cut = new Region(new Rectangle(Point.Empty, size));
            foreach (var r in new[] { hole, card })
                if (r.Width > 0 && r.Height > 0)
                    using (var path = Ink.Round(r, radius)) cut.Exclude(path);
            var old = Region;
            Region = cut;
            if (old != null) old.Dispose();
            shape = want;
            made = size;
        }

        // Ends a running dissolve
        void Settle()
        {
            if (!silang) return;
            silang = false;
            t = 1;
            Opacity = Full;
            if (lama != null && lama.Visible) lama.Hide();
        }

        public void Padam()
        {
            shape = "";
            leaving = silang = false;
            t = 0;
            if (lama != null && lama.Visible) lama.Hide();
            if (Visible) Hide();
        }

        // Fades out; ends with disposal if asked
        public void Redakan(bool buang)
        {
            if (!Visible || Anim.Reduced) { if (buang) Dispose(); else Padam(); return; }
            Settle();
            leaving = true;
            ending |= buang;
            Go();
        }

        void Go()
        {
            if (Anim.Reduced) { t = 1; leaving = false; Opacity = Full; return; }
            KitMotion.Run(step);
        }

        bool Step(float dt)
        {
            if (IsDisposed || !Visible) return false;
            t = Math.Max(0, Math.Min(1, t + (leaving ? -dt : dt) / Span));
            double e = t * t * (3 - 2 * t);
            if (silang)
            {
                // Both layers together stay at Full
                double rest = Full * (1 - e);
                lama.Opacity = rest;
                Opacity = 1 - (1 - Full) / (1 - rest);
                if (t >= 1) Settle();
            }
            else Opacity = Full * e;
            if (leaving && t <= 0)
            {
                if (ending) Dispose(); else Padam();
                return false;
            }
            return leaving || t < 1;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && lama != null) lama.Dispose();
            var cut = Region;
            base.Dispose(disposing);
            if (disposing && cut != null) cut.Dispose();
        }
    }
}
