using System;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    // Plain words that act as button
    sealed class TombolTeks : KitControl
    {
        public event Action Fired;

        public TombolTeks() { AccessibleRole = AccessibleRole.PushButton; Cursor = Cursors.Hand; }

        public void Fire() { var h = Fired; if (h != null) h(); }

        protected override bool IsInputKey(Keys k) { return k == Keys.Enter || k == Keys.Space || base.IsInputKey(k); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode != Keys.Enter && e.KeyCode != Keys.Space) return;
            e.Handled = true;
            KitInk.ByMouse = false;
            Fire();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location)) Fire();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            KitInk.Smooth(g);
            g.Clear(KitInk.Under(this));
            float s = Ui;
            var r = new RectangleF(2, 2, Width - 5, Height - 5);
            if (Hovered) Fill(g, r, 8 * s, KitInk.Hover);
            using (var f = new Font(Ink.MenuFamily, 13f * s, GraphicsUnit.Pixel))
                KitInk.Draw(g, Text, f, Hovered ? KitInk.Text : KitInk.Sub, new RectangleF(0, 0, Width, Height), ContentAlignment.MiddleCenter);
            Ring(g, r, 8 * s);
        }

        protected override AccessibleObject CreateAccessibilityInstance() { return new Access(this); }

        class Access : ControlAccessibleObject
        {
            readonly TombolTeks owner;
            public Access(TombolTeks owner) : base(owner) { this.owner = owner; }
            public override AccessibleRole Role { get { return AccessibleRole.PushButton; } }
            public override string Name { get { return owner.Text; } }
            public override void DoDefaultAction() { owner.Fire(); }
        }
    }
}
