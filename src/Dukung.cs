using System;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    // Support offer, then the QRIS code
    class SupportWindow : KitWindow
    {
        // Same payload as the QRIS image on the Tepi site
        const string Qris = "00020101021126570011ID.DANA.WWW011893600915303507974502090350797450303UMI51440014ID.CO.QRIS.WWW0215ID10265946395970303UMI5204899953033605802ID5907Revaldo6014Kota Palembang6105301656304174E";
        const string SiteUrl = "https://odlaver.github.io/tepi/#kopi";

        readonly Label title = new Label(), detail = new Label();
        readonly KitButton later = new KitButton(), yes = new KitButton(), site = new KitButton(), close = new KitButton();
        Bitmap code;
        Rectangle codeAt;
        bool showCode;
        public event Action Accepted;

        public SupportWindow(bool showCode)
        {
            this.showCode = showCode;
            Text = Lang.T("Traktir Tepi kopi");
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            MinimizeBox = MaximizeBox = false;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            foreach (var l in new[] { title, detail }) { l.UseMnemonic = false; l.AutoSize = false; }
            later.Text = Lang.T("Nanti saja");
            later.Click += delegate { Close(); };
            yes.Text = Lang.T("Mau");
            yes.Primary = true;
            yes.Click += delegate
            {
                this.showCode = true;
                var h = Accepted;
                if (h != null) h();
                Relayout();
                close.Focus();
            };
            site.Text = Lang.T("Buka di situs");
            site.Click += delegate { ShellApp.Open(SiteUrl); };
            close.Text = Lang.T("Tutup");
            close.Primary = true;
            close.Click += delegate { Close(); };
            foreach (Control c in new Control[] { title, detail, later, yes, site, close }) Controls.Add(c);
        }

        // Merchant name: tag 59 of the payload
        static string Merchant()
        {
            for (int i = 0; i + 4 <= Qris.Length;)
            {
                int n = int.Parse(Qris.Substring(i + 2, 2));
                if (Qris.Substring(i, 2) == "59") return Qris.Substring(i + 4, n);
                i += 4 + n;
            }
            return "";
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Relayout();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keys)
        {
            if (keys == Keys.Escape) { Close(); return true; }
            return base.ProcessCmdKey(ref msg, keys);
        }

        public override void Relayout()
        {
            float s = Ui;
            Func<float, int> u = v => (int)Math.Round(v * s);
            BackColor = KitInk.Window;
            Native.DarkFrame(Handle, !Ink.Light);
            int m = u(24), w = u(showCode ? 348 : 420), inner = w - 2 * m, y = u(22);
            title.Font = new Font(Ink.MenuFamily, 17f * s, FontStyle.Bold, GraphicsUnit.Pixel);
            detail.Font = UiFont(13f);
            title.Text = showCode ? "QRIS · " + Merchant() : Lang.T("Mau dukung pembuat Tepi?");
            detail.Text = showCode ? Lang.T("Pindai dari aplikasi bank atau e-wallet yang mendukung QRIS.") : Lang.T("Tepi gratis. Dukungan lewat QRIS, dari bank atau e-wallet mana pun.");
            title.SetBounds(m, y, inner, u(26));
            y = title.Bottom + u(8);
            if (showCode)
            {
                if (code == null)
                {
                    var dark = Qr.Encode(Qris);
                    int px = Math.Max(2, inner / (dark.GetLength(0) + 8));
                    code = Qr.Render(dark, px);
                }
                codeAt = new Rectangle(m + (inner - code.Width) / 2, y + u(6), code.Width, code.Height);
                y = codeAt.Bottom + u(14);
            }
            detail.SetBounds(m, y, inner, u(40));
            foreach (var l in new[] { title, detail }) { l.BackColor = KitInk.Window; l.ForeColor = l == detail ? KitInk.Sub : KitInk.Text; }
            int btnH = u(30), by = detail.Bottom + u(12);
            foreach (var b in new[] { later, yes, site, close })
            {
                b.Font = UiFont(12.5f);
                b.Size = new Size(TextRenderer.MeasureText(b.Text, b.Font).Width + u(32), btnH);
                b.Top = by;
            }
            later.Visible = yes.Visible = !showCode;
            site.Visible = close.Visible = showCode;
            var main = showCode ? close : yes;
            var side = showCode ? site : later;
            main.Left = m + inner - main.Width;
            side.Left = main.Left - u(8) - side.Width;
            ClientSize = new Size(w, by + btnH + u(18));
            // Centred on Settings, kept on its screen
            if (Owner != null)
            {
                var o = Owner.Bounds;
                var area = Screen.FromControl(Owner).WorkingArea;
                int x = o.X + (o.Width - Width) / 2, top = o.Y + (o.Height - Height) / 2;
                Location = new Point(Math.Max(area.X, Math.Min(x, area.Right - Width)), Math.Max(area.Y, Math.Min(top, area.Bottom - Height)));
            }
            Invalidate(true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!showCode || code == null) return;
            // Nearest keeps modules square
            e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            e.Graphics.DrawImage(code, codeAt);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && code != null) code.Dispose();
            base.Dispose(disposing);
        }
    }
}
