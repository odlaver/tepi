using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tepi
{
    // Shown while Tepi holds the keyboard: which keys, and the way out
    sealed class KeyHint : Form
    {
        readonly string title, keys, action;
        readonly Action act;
        readonly Painter p = new Painter();
        RectangleF button;
        bool hot;
        float s = 1;

        const float W = 380, H = 64;

        public KeyHint(string title, string keys, string action, Action act)
        {
            this.title = title;
            this.keys = keys;
            this.action = action;
            this.act = act;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            BackColor = Ink.Base.Bg;
            Text = title;
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                // No focus, no taskbar button, above everything
                cp.ExStyle |= 0x08000000 | 0x80 | 0x8;
                return cp;
            }
        }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int value, int size);

        // Centred on the anchor, above or below it
        public void ShowAt(Rectangle anchor, bool above)
        {
            // Same screen as the anchor first
            Location = anchor.Location;
            CreateHandle();
            s = Native.ScaleOf(Handle);
            int w = (int)(W * s), h = (int)(H * s), gap = (int)(10 * s);
            var work = Screen.FromRectangle(anchor).Bounds;
            int x = Math.Max(work.Left + gap, Math.Min(work.Right - w - gap, anchor.Left + anchor.Width / 2 - w / 2));
            int y = above ? anchor.Top - h - gap : anchor.Bottom + gap;
            Bounds = new Rectangle(x, y, w, h);
            int round = 2;
            DwmSetWindowAttribute(Handle, 33, ref round, 4);
            Show();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.ScaleTransform(s, s);
            p.G = g;
            p.HalfPx = 0.5f / s;
            p.T = Ink.Base;
            g.Clear(p.T.Bg);
            g.DrawRectangle(p.P(p.T.Line, 1f), 0.5f, 0.5f, W - 1, H - 1);
            p.Icon((char)0xE765, 18f, p.T.Text, 17 + Ink.IconHalf((char)0xE765, 18f), H / 2);
            var bf = Ink.Semi(12f);
            float bw = p.Measure(action, bf) + 28;
            button = new RectangleF(W - 17 - bw, H / 2 - 15, bw, 30);
            float tw = button.X - 52 - 10;
            p.Text(title, Ink.Semi(13f), p.T.Text, 52, H / 2 - 10, tw, StringAlignment.Near);
            p.Text(keys, Ink.Small(11.5f), p.T.Sub, 52, H / 2 + 10, tw, StringAlignment.Near);
            p.FillRound(button, 8, hot ? p.T.FillHover : p.T.Fill);
            p.TextCenter(action, bf, p.T.Text, button.X + bw / 2, H / 2);
        }

        bool Over(Point pt) { return button.Contains(pt.X / s, pt.Y / s); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool h = Over(e.Location);
            Cursor = h ? Cursors.Hand : Cursors.Default;
            if (h != hot) { hot = h; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e) { if (hot) { hot = false; Invalidate(); } }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Over(e.Location) && act != null) act();
        }

        // Plain typing, not a command: letters, digits, punctuation
        public static bool Typing(Keys keyData)
        {
            if ((keyData & (Keys.Control | Keys.Alt)) != 0) return false;
            Keys k = keyData & Keys.KeyCode;
            return (k >= Keys.A && k <= Keys.Z) || (k >= Keys.D0 && k <= Keys.D9) || (k >= Keys.NumPad0 && k <= Keys.Divide)
                   || (k >= Keys.OemSemicolon && k <= Keys.Oemtilde) || (k >= Keys.OemOpenBrackets && k <= Keys.OemQuotes) || k == Keys.OemBackslash;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }

        [StructLayout(LayoutKind.Explicit, Size = 40)]
        struct INPUT { [FieldOffset(0)] public uint type; [FieldOffset(8)] public KEYBDINPUT ki; }

        [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] inputs, int size);

        // The key that ended the mode reaches the app it was meant for
        public static void Retype(Keys keyData)
        {
            var vk = (ushort)(keyData & Keys.KeyCode);
            var wait = new Timer { Interval = 70 };
            wait.Tick += delegate
            {
                wait.Stop();
                wait.Dispose();
                var keys = new[]
                {
                    new INPUT { type = 1, ki = new KEYBDINPUT { wVk = vk } },
                    new INPUT { type = 1, ki = new KEYBDINPUT { wVk = vk, dwFlags = 2 } },
                };
                SendInput(2, keys, Marshal.SizeOf(typeof(INPUT)));
            };
            wait.Start();
        }
    }
}
