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

        const float Out = 0.08f, In = 0.16f;
        readonly Func<float, bool> step;
        float t;
        bool leaving;
        Region next;
        string shape = "";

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
        public void Sorot(Form owner, Rectangle hole, Rectangle card, int radius)
        {
            var area = owner.RectangleToScreen(owner.ClientRectangle);
            string now = area.Size + " " + hole + " " + card + " " + radius;
            if (Bounds != area) Bounds = area;
            if (Visible && now == shape) { if (leaving && next == null) { leaving = false; Go(); } return; }
            shape = now;
            var cut = new Region(new Rectangle(Point.Empty, area.Size));
            foreach (var r in new[] { hole, card })
                using (var path = Ink.Round(r, radius)) cut.Exclude(path);
            if (next != null) next.Dispose();
            next = null;
            if (!Visible)
            {
                Swap(cut);
                t = 0;
                leaving = false;
                Opacity = 0;
                Show(owner);
                Bounds = area;
            }
            else if (Anim.Reduced) Swap(cut);
            else { next = cut; leaving = true; }
            Go();
        }

        public void Padam()
        {
            shape = "";
            if (next != null) next.Dispose();
            next = null;
            leaving = false;
            t = 0;
            if (Visible) Hide();
        }

        void Swap(Region cut)
        {
            var old = Region;
            Region = cut;
            if (old != null) old.Dispose();
        }

        void Go()
        {
            if (Anim.Reduced) { t = 1; leaving = false; Opacity = Full; return; }
            KitMotion.Run(step);
        }

        bool Step(float dt)
        {
            if (IsDisposed || !Visible) return false;
            t = Math.Max(0, Math.Min(1, t + (leaving ? -dt / Out : dt / In)));
            Opacity = Full * t;
            if (leaving && t <= 0 && next != null)
            {
                Swap(next);
                next = null;
                leaving = false;
                return true;
            }
            return leaving || t < 1;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && next != null) next.Dispose();
            var cut = Region;
            base.Dispose(disposing);
            if (disposing && cut != null) cut.Dispose();
        }
    }
}
