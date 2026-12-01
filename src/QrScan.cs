using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

namespace Tepi
{
    // QR in a snip: sharp and upright, so three finders and an affine grid
    static class QrScan
    {
        public static string Read(Bitmap bmp)
        {
            int w, h;
            var lum = Luma(bmp, out w, out h);
            if (w < 21 || h < 21) return null;
            int cut = Otsu(lum);
            var dark = new bool[lum.Length];
            // Light-on-dark codes too
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < lum.Length; i++) dark[i] = (lum[i] < cut) != (pass == 1);
                var s = Find(dark, w, h);
                if (s != null) return s;
            }
            return null;
        }

        static byte[] Luma(Bitmap bmp, out int w, out int h)
        {
            w = bmp.Width;
            h = bmp.Height;
            var lum = new byte[w * h];
            var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                var row = new byte[w * 4];
                for (int y = 0; y < h; y++)
                {
                    Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, row.Length);
                    for (int x = 0; x < w; x++)
                    {
                        int o = x * 4, a = row[o + 3];
                        int v = (row[o + 2] * 77 + row[o + 1] * 150 + row[o] * 29) >> 8;
                        // Transparent reads as white
                        lum[y * w + x] = (byte)((v * a + 255 * (255 - a)) / 255);
                    }
                }
            }
            finally { bmp.UnlockBits(data); }
            return lum;
        }

        static int Otsu(byte[] lum)
        {
            var hist = new int[256];
            foreach (var v in lum) hist[v]++;
            double sum = 0;
            for (int i = 0; i < 256; i++) sum += i * (double)hist[i];
            double sumB = 0, best = -1;
            int wB = 0, cut = 128;
            for (int t = 0; t < 256; t++)
            {
                wB += hist[t];
                int wF = lum.Length - wB;
                if (wB == 0) continue;
                if (wF == 0) break;
                sumB += t * (double)hist[t];
                double mB = sumB / wB, mF = (sum - sumB) / wF;
                double between = (double)wB * wF * (mB - mF) * (mB - mF);
                if (between > best) { best = between; cut = t + 1; }
            }
            return cut;
        }

        sealed class Finder { public float X, Y, Size; public int Hits; }

        static string Find(bool[] d, int w, int h)
        {
            var all = Finders(d, w, h);
            all.Sort((a, b) => b.Hits.CompareTo(a.Hits));
            var sure = all.FindAll(f => f.Hits >= 2);
            var pool = sure.Count >= 3 ? sure : all;
            if (pool.Count > 10) pool = pool.GetRange(0, 10);
            var tries = new List<KeyValuePair<float, Finder[]>>();
            for (int i = 0; i < pool.Count; i++)
                for (int j = i + 1; j < pool.Count; j++)
                    for (int k = j + 1; k < pool.Count; k++)
                    {
                        var t = Corners(pool[i], pool[j], pool[k]);
                        if (t != null) tries.Add(new KeyValuePair<float, Finder[]>(Skew(t), t));
                    }
            tries.Sort((a, b) => a.Key.CompareTo(b.Key));
            for (int n = 0; n < tries.Count && n < 6; n++)
            {
                var c = tries[n].Value;
                foreach (int dim in Dims(c))
                {
                    var grid = Sample(d, w, h, c[0], c[1], c[2], dim);
                    if (grid == null) continue;
                    string s = null;
                    try { s = Decode(grid, dim); }
                    catch (FormatException) { }
                    if (s != null) return s;
                }
            }
            return null;
        }

        static List<Finder> Finders(bool[] d, int w, int h)
        {
            var found = new List<Finder>();
            var run = new int[5];
            for (int y = 0; y < h; y++)
            {
                int state = 0;
                Array.Clear(run, 0, 5);
                for (int x = 0; x <= w; x++)
                {
                    bool k = x < w && d[y * w + x];
                    if (k)
                    {
                        if ((state & 1) == 1) state++;
                        run[state]++;
                        continue;
                    }
                    if (state == 0) { if (run[0] == 0) continue; state = 1; run[1]++; continue; }
                    if ((state & 1) == 1) { run[state]++; continue; }
                    if (state < 4) { state++; run[state]++; continue; }
                    // Dark, light, dark, light, dark just ended
                    if (Ratio(run)) Confirm(d, w, h, run, x, y, found);
                    run[0] = run[2]; run[1] = run[3]; run[2] = run[4]; run[3] = 1; run[4] = 0;
                    state = 3;
                }
            }
            return found;
        }

        static bool Ratio(int[] r)
        {
            int total = r[0] + r[1] + r[2] + r[3] + r[4];
            if (total < 7) return false;
            float m = total / 7f, v = m / 2f;
            return Math.Abs(m - r[0]) < v && Math.Abs(m - r[1]) < v && Math.Abs(3 * m - r[2]) < 3 * v
                   && Math.Abs(m - r[3]) < v && Math.Abs(m - r[4]) < v;
        }

        static void Confirm(bool[] d, int w, int h, int[] run, int end, int y, List<Finder> found)
        {
            int total = run[0] + run[1] + run[2] + run[3] + run[4];
            float cx = end - run[4] - run[3] - run[2] / 2f;
            float cy = Cross(d, w, h, (int)cx, y, true, run[2], total);
            if (float.IsNaN(cy)) return;
            cx = Cross(d, w, h, (int)cx, (int)cy, false, run[2], total);
            if (float.IsNaN(cx)) return;
            float size = total / 7f;
            foreach (var f in found)
            {
                if (Math.Abs(cx - f.X) > size || Math.Abs(cy - f.Y) > size) continue;
                if (Math.Abs(size - f.Size) > Math.Max(1f, f.Size)) continue;
                int n = f.Hits + 1;
                f.X = (f.X * f.Hits + cx) / n;
                f.Y = (f.Y * f.Hits + cy) / n;
                f.Size = (f.Size * f.Hits + size) / n;
                f.Hits = n;
                return;
            }
            found.Add(new Finder { X = cx, Y = cy, Size = size, Hits = 1 });
        }

        // Same 1:1:3:1:1 run across the other axis
        static float Cross(bool[] d, int w, int h, int fx, int fy, bool vert, int max, int total)
        {
            int n = vert ? h : w, at = vert ? fy : fx;
            Func<int, bool> dark = i => vert ? d[i * w + fx] : d[fy * w + i];
            var r = new int[5];
            int p = at;
            while (p >= 0 && dark(p)) { r[2]++; p--; }
            if (p < 0) return float.NaN;
            while (p >= 0 && !dark(p) && r[1] <= max) { r[1]++; p--; }
            if (p < 0 || r[1] > max) return float.NaN;
            while (p >= 0 && dark(p) && r[0] <= max) { r[0]++; p--; }
            if (r[0] > max) return float.NaN;
            p = at + 1;
            while (p < n && dark(p)) { r[2]++; p++; }
            if (p == n) return float.NaN;
            while (p < n && !dark(p) && r[3] < max) { r[3]++; p++; }
            if (p == n || r[3] >= max) return float.NaN;
            while (p < n && dark(p) && r[4] < max) { r[4]++; p++; }
            if (r[4] >= max) return float.NaN;
            int sum = r[0] + r[1] + r[2] + r[3] + r[4];
            if (5 * Math.Abs(sum - total) >= 2 * total || !Ratio(r)) return float.NaN;
            return p - r[4] - r[3] - r[2] / 2f;
        }

        static float Dist(Finder a, Finder b) { float x = a.X - b.X, y = a.Y - b.Y; return (float)Math.Sqrt(x * x + y * y); }

        // Top-left, top-right, bottom-left; null if not a right angle
        static Finder[] Corners(Finder a, Finder b, Finder c)
        {
            float lo = Math.Min(a.Size, Math.Min(b.Size, c.Size)), hi = Math.Max(a.Size, Math.Max(b.Size, c.Size));
            if (hi > lo * 1.6f) return null;
            float ab = Dist(a, b), bc = Dist(b, c), ca = Dist(c, a);
            Finder tl, p, q;
            if (bc >= ab && bc >= ca) { tl = a; p = b; q = c; }
            else if (ca >= ab) { tl = b; p = c; q = a; }
            else { tl = c; p = a; q = b; }
            float leg = Math.Min(Dist(tl, p), Dist(tl, q));
            if (leg < 10 * (a.Size + b.Size + c.Size) / 3) return null;
            // Screen y points down: top-right sits clockwise
            float z = (q.X - tl.X) * (p.Y - tl.Y) - (q.Y - tl.Y) * (p.X - tl.X);
            return z < 0 ? new[] { tl, p, q } : new[] { tl, q, p };
        }

        static float Skew(Finder[] c)
        {
            float a = Dist(c[0], c[1]), b = Dist(c[0], c[2]), hyp = Dist(c[1], c[2]);
            return Math.Abs(a - b) / Math.Max(a, b) + Math.Abs(hyp - (float)Math.Sqrt(a * a + b * b)) / hyp;
        }

        static IEnumerable<int> Dims(Finder[] c)
        {
            float size = (c[0].Size + c[1].Size + c[2].Size) / 3;
            int dim = ((int)Math.Round(Dist(c[0], c[1]) / size) + (int)Math.Round(Dist(c[0], c[2]) / size)) / 2 + 7;
            var near = new List<int>();
            switch (dim & 3)
            {
                case 0: near.Add(dim + 1); break;
                case 2: near.Add(dim - 1); break;
                case 3: near.Add(dim - 2); near.Add(dim + 2); break;
                default: near.Add(dim); break;
            }
            int first = near[0];
            near.Add(first + 4);
            near.Add(first - 4);
            foreach (int n in near) if (n >= 21 && n <= 177) yield return n;
        }

        // Module centres mapped from finder centres
        static bool[] Sample(bool[] d, int w, int h, Finder tl, Finder tr, Finder bl, int dim)
        {
            float k = dim - 7f;
            float ux = (tr.X - tl.X) / k, uy = (tr.Y - tl.Y) / k, vx = (bl.X - tl.X) / k, vy = (bl.Y - tl.Y) / k;
            var m = new bool[dim * dim];
            for (int y = 0; y < dim; y++)
                for (int x = 0; x < dim; x++)
                {
                    float mx = x - 3f, my = y - 3f;
                    int px = (int)Math.Floor(tl.X + mx * ux + my * vx), py = (int)Math.Floor(tl.Y + mx * uy + my * vy);
                    if (px < 0 || py < 0 || px >= w || py >= h) return null;
                    m[y * dim + x] = d[py * w + px];
                }
            return m;
        }

        // Per version, levels M L H Q: ec << 8 | blocks
        static readonly int[] Blocks = {
            0x0A01, 0x0701, 0x1101, 0x0D01, 0x1001, 0x0A01, 0x1C01, 0x1601, 0x1A01, 0x0F01, 0x1602, 0x1202, 0x1202, 0x1401, 0x1004, 0x1A02,
            0x1802, 0x1A01, 0x1604, 0x1204, 0x1004, 0x1202, 0x1C04, 0x1804, 0x1204, 0x1402, 0x1A05, 0x1206, 0x1604, 0x1802, 0x1A06, 0x1606,
            0x1605, 0x1E02, 0x1808, 0x1408, 0x1A05, 0x1204, 0x1C08, 0x1808, 0x1E05, 0x1404, 0x180B, 0x1C08, 0x1608, 0x1804, 0x1C0B, 0x1A0A,
            0x1609, 0x1A04, 0x1610, 0x180C, 0x1809, 0x1E04, 0x1810, 0x1410, 0x180A, 0x1606, 0x1812, 0x1E0C, 0x1C0A, 0x1806, 0x1E10, 0x1811,
            0x1C0B, 0x1C06, 0x1C13, 0x1C10, 0x1A0D, 0x1E06, 0x1C15, 0x1C12, 0x1A0E, 0x1C07, 0x1A19, 0x1A15, 0x1A10, 0x1C08, 0x1C19, 0x1E14,
            0x1A11, 0x1C08, 0x1E19, 0x1C17, 0x1C11, 0x1C09, 0x1822, 0x1E17, 0x1C12, 0x1E09, 0x1E1E, 0x1E19, 0x1C14, 0x1E0A, 0x1E20, 0x1E1B,
            0x1C15, 0x1A0C, 0x1E23, 0x1E1D, 0x1C17, 0x1C0C, 0x1E25, 0x1C22, 0x1C19, 0x1E0C, 0x1E28, 0x1E22, 0x1C1A, 0x1E0D, 0x1E2A, 0x1E23,
            0x1C1C, 0x1E0E, 0x1E2D, 0x1E26, 0x1C1D, 0x1E0F, 0x1E30, 0x1E28, 0x1C1F, 0x1E10, 0x1E33, 0x1E2B, 0x1C21, 0x1E11, 0x1E36, 0x1E2D,
            0x1C23, 0x1E12, 0x1E39, 0x1E30, 0x1C25, 0x1E13, 0x1E3C, 0x1E33, 0x1C26, 0x1E13, 0x1E3F, 0x1E35, 0x1C28, 0x1E14, 0x1E42, 0x1E38,
            0x1C2B, 0x1E15, 0x1E46, 0x1E3B, 0x1C2D, 0x1E16, 0x1E4A, 0x1E3E, 0x1C2F, 0x1E18, 0x1E4D, 0x1E41, 0x1C31, 0x1E19, 0x1E51, 0x1E44,
        };

        static int[] Align(int v)
        {
            if (v == 1) return new int[0];
            int n = v / 7 + 2, last = 4 * v + 10;
            int step = v == 32 ? 26 : (4 * v + n * 2 + 1) / (2 * n - 2) * 2;
            var r = new int[n];
            r[0] = 6;
            for (int i = n - 1, p = last; i >= 1; i--, p -= step) r[i] = p;
            return r;
        }

        static void Region(bool[] fn, int dim, int left, int top, int width, int height)
        {
            for (int y = top; y < top + height; y++)
                for (int x = left; x < left + width; x++) fn[y * dim + x] = true;
        }

        static bool[] Function(int ver, int dim)
        {
            var fn = new bool[dim * dim];
            Region(fn, dim, 0, 0, 9, 9);
            Region(fn, dim, dim - 8, 0, 8, 9);
            Region(fn, dim, 0, dim - 8, 9, 8);
            var a = Align(ver);
            int max = a.Length;
            for (int x = 0; x < max; x++)
                for (int y = 0; y < max; y++)
                    if ((x != 0 || (y != 0 && y != max - 1)) && (x != max - 1 || y != 0)) Region(fn, dim, a[y] - 2, a[x] - 2, 5, 5);
            Region(fn, dim, 6, 9, 1, dim - 17);
            Region(fn, dim, 9, 6, dim - 17, 1);
            if (ver > 6)
            {
                Region(fn, dim, dim - 11, 0, 3, 6);
                Region(fn, dim, 0, dim - 11, 6, 3);
            }
            return fn;
        }

        static int Pop(int v) { int n = 0; while (v != 0) { v &= v - 1; n++; } return n; }

        // Level and mask as 5 bits, or -1
        static int Format(bool[] m, int dim)
        {
            Func<int, int, int> at = (x, y) => m[y * dim + x] ? 1 : 0;
            int a = 0, b = 0;
            for (int i = 0; i < 6; i++) a = (a << 1) | at(i, 8);
            a = (a << 1) | at(7, 8);
            a = (a << 1) | at(8, 8);
            a = (a << 1) | at(8, 7);
            for (int j = 5; j >= 0; j--) a = (a << 1) | at(8, j);
            for (int j = dim - 1; j >= dim - 7; j--) b = (b << 1) | at(8, j);
            for (int i = dim - 8; i < dim; i++) b = (b << 1) | at(i, 8);
            int best = -1, near = 4;
            for (int data = 0; data < 32; data++)
            {
                int rem = data << 10;
                for (int bit = 14; bit >= 10; bit--) if ((rem >> bit & 1) != 0) rem ^= 0x537 << (bit - 10);
                int code = ((data << 10) | rem) ^ 0x5412;
                int miss = Math.Min(Pop(a ^ code), Pop(b ^ code));
                if (miss < near) { near = miss; best = data; }
            }
            return best;
        }

        static bool Masked(int mask, int i, int j)
        {
            switch (mask)
            {
                case 0: return (i + j) % 2 == 0;
                case 1: return i % 2 == 0;
                case 2: return j % 3 == 0;
                case 3: return (i + j) % 3 == 0;
                case 4: return (i / 2 + j / 3) % 2 == 0;
                case 5: return i * j % 6 == 0;
                case 6: return i * j % 6 < 3;
                default: return ((i + j + i * j % 3) & 1) == 0;
            }
        }

        static string Decode(bool[] m, int dim)
        {
            int ver = (dim - 17) / 4;
            int fmt = Format(m, dim);
            if (fmt < 0) return null;
            int level = fmt >> 3, mask = fmt & 7;
            var fn = Function(ver, dim);
            var raw = new List<byte>();
            int cur = 0, bits = 0;
            bool up = true;
            for (int j = dim - 1; j > 0; j -= 2)
            {
                if (j == 6) j--;
                for (int c = 0; c < dim; c++)
                {
                    int i = up ? dim - 1 - c : c;
                    for (int col = 0; col < 2; col++)
                    {
                        int x = j - col;
                        if (fn[i * dim + x]) continue;
                        cur = (cur << 1) | (m[i * dim + x] != Masked(mask, i, x) ? 1 : 0);
                        if (++bits == 8) { raw.Add((byte)cur); cur = 0; bits = 0; }
                    }
                }
                up = !up;
            }
            int pack = Blocks[(ver - 1) * 4 + level], ec = pack >> 8, nb = pack & 0xFF;
            int total = raw.Count, shortLen = total / nb, shortCount = nb - total % nb, shortData = shortLen - ec;
            var blocks = new byte[nb][];
            for (int b = 0; b < nb; b++) blocks[b] = new byte[b < shortCount ? shortLen : shortLen + 1];
            int k = 0;
            // Codewords are interleaved across blocks
            for (int i = 0; i < shortData; i++) for (int b = 0; b < nb; b++) blocks[b][i] = raw[k++];
            for (int b = shortCount; b < nb; b++) blocks[b][shortData] = raw[k++];
            for (int i = 0; i < ec; i++) for (int b = 0; b < nb; b++) blocks[b][blocks[b].Length - ec + i] = raw[k++];
            var data = new List<byte>();
            foreach (var blk in blocks)
            {
                if (!Fix(blk, ec)) return null;
                for (int i = 0; i < blk.Length - ec; i++) data.Add(blk[i]);
            }
            return Text(data.ToArray(), ver);
        }

        // GF(256), polynomial 0x11D
        static readonly int[] Exp = new int[512], Log = new int[256];

        static QrScan()
        {
            int x = 1;
            for (int i = 0; i < 255; i++) { Exp[i] = x; Log[x] = i; x <<= 1; if (x > 255) x ^= 0x11D; }
            for (int i = 255; i < 512; i++) Exp[i] = Exp[i - 255];
        }

        static int Mul(int a, int b) { return a == 0 || b == 0 ? 0 : Exp[Log[a] + Log[b]]; }
        static int Div(int a, int b) { return a == 0 ? 0 : Exp[Log[a] + 255 - Log[b]]; }
        static int Pow(int a, int n) { return n == 0 ? 1 : a == 0 ? 0 : Exp[Log[a] * n % 255]; }

        static bool Clean(byte[] c, int ec, int[] syn)
        {
            bool ok = true;
            for (int j = 0; j < ec; j++)
            {
                int s = 0;
                foreach (byte v in c) s = Mul(s, Exp[j]) ^ v;
                syn[j] = s;
                if (s != 0) ok = false;
            }
            return ok;
        }

        // Reed-Solomon: Berlekamp-Massey, Chien, Forney
        static bool Fix(byte[] c, int ec)
        {
            var s = new int[ec];
            if (Clean(c, ec, s)) return true;
            var lam = new int[ec + 1];
            var prev = new int[ec + 1];
            lam[0] = prev[0] = 1;
            int len = 0, gap = 1, last = 1;
            for (int r = 0; r < ec; r++)
            {
                int delta = s[r];
                for (int i = 1; i <= len; i++) delta ^= Mul(lam[i], s[r - i]);
                if (delta == 0) { gap++; continue; }
                int coef = Div(delta, last);
                var keep = (int[])lam.Clone();
                for (int i = 0; i + gap <= ec; i++) lam[i + gap] ^= Mul(coef, prev[i]);
                if (2 * len <= r) { len = r + 1 - len; prev = keep; last = delta; gap = 1; }
                else gap++;
            }
            if (2 * len > ec) return false;
            int n = c.Length;
            var where = new List<int>();
            for (int i = 0; i < n; i++)
            {
                int inv = Exp[(255 - i % 255) % 255], v = 0;
                for (int k = len; k >= 0; k--) v = Mul(v, inv) ^ lam[k];
                if (v == 0) where.Add(i);
            }
            if (where.Count != len) return false;
            var om = new int[ec];
            for (int i = 0; i < ec; i++)
                for (int k = 0; k <= Math.Min(i, len); k++) om[i] ^= Mul(lam[k], s[i - k]);
            foreach (int i in where)
            {
                int x = Exp[i % 255], inv = Exp[(255 - i % 255) % 255], o = 0, dl = 0;
                for (int k = ec - 1; k >= 0; k--) o = Mul(o, inv) ^ om[k];
                for (int k = 1; k <= len; k += 2) dl ^= Mul(lam[k], Pow(inv, k - 1));
                if (dl == 0) return false;
                c[n - 1 - i] ^= (byte)Mul(x, Div(o, dl));
            }
            return Clean(c, ec, s);
        }

        sealed class BitIn
        {
            readonly byte[] d;
            int at;
            public BitIn(byte[] d) { this.d = d; }
            public int Left { get { return d.Length * 8 - at; } }
            public int Read(int n)
            {
                if (n > Left) throw new FormatException();
                int v = 0;
                for (int i = 0; i < n; i++, at++) v = (v << 1) | ((d[at >> 3] >> (7 - (at & 7))) & 1);
                return v;
            }
        }

        const string Alnum = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ $%*+-./:";

        static string Text(byte[] data, int ver)
        {
            var r = new BitIn(data);
            var sb = new StringBuilder();
            var bytes = new List<byte>();
            Encoding enc = null;
            int g = ver <= 9 ? 0 : ver <= 26 ? 1 : 2;
            Action flush = delegate
            {
                if (bytes.Count == 0) return;
                sb.Append(Guess(bytes.ToArray(), enc));
                bytes.Clear();
            };
            while (r.Left >= 4)
            {
                int mode = r.Read(4);
                if (mode == 0) break;
                if (mode == 7)
                {
                    flush();
                    int e = r.Read(8);
                    if ((e & 0xC0) == 0x80) e = ((e & 0x3F) << 8) | r.Read(8);
                    else if ((e & 0xE0) == 0xC0) e = ((e & 0x1F) << 16) | r.Read(16);
                    enc = e == 26 ? new UTF8Encoding(false) : e == 20 ? Encoding.GetEncoding(932) : e == 1 || e == 3 ? Encoding.GetEncoding(28591) : null;
                    continue;
                }
                if (mode == 3) { r.Read(16); continue; }
                if (mode == 5) continue;
                if (mode == 9) { r.Read(8); continue; }
                int lenBits = mode == 1 ? 10 + 2 * g : mode == 2 ? 9 + 2 * g : mode == 4 ? (g == 0 ? 8 : 16) : mode == 8 ? 8 + 2 * g : -1;
                if (lenBits < 0) return null;
                int count = r.Read(lenBits);
                if (mode == 1)
                {
                    for (; count >= 3; count -= 3) Ascii(bytes, r.Read(10).ToString("000"));
                    if (count == 2) Ascii(bytes, r.Read(7).ToString("00"));
                    else if (count == 1) Ascii(bytes, r.Read(4).ToString());
                }
                else if (mode == 2)
                {
                    for (; count >= 2; count -= 2) { int v = r.Read(11); if (v >= 45 * 45) return null; bytes.Add((byte)Alnum[v / 45]); bytes.Add((byte)Alnum[v % 45]); }
                    if (count == 1) { int v = r.Read(6); if (v >= 45) return null; bytes.Add((byte)Alnum[v]); }
                }
                else if (mode == 4) for (int i = 0; i < count; i++) bytes.Add((byte)r.Read(8));
                else
                {
                    flush();
                    var sj = new byte[count * 2];
                    for (int i = 0; i < count; i++)
                    {
                        int v = r.Read(13), a = ((v / 0xC0) << 8) | (v % 0xC0);
                        a += a < 0x1F00 ? 0x8140 : 0xC140;
                        sj[i * 2] = (byte)(a >> 8);
                        sj[i * 2 + 1] = (byte)a;
                    }
                    sb.Append(Encoding.GetEncoding(932).GetString(sj));
                }
            }
            flush();
            return sb.Length > 0 ? sb.ToString() : null;
        }

        static void Ascii(List<byte> to, string s) { foreach (char ch in s) to.Add((byte)ch); }

        // UTF-8 when it parses, else Latin-1
        static string Guess(byte[] b, Encoding enc)
        {
            if (enc != null) return enc.GetString(b);
            try { return new UTF8Encoding(false, true).GetString(b); }
            catch (ArgumentException) { return Encoding.GetEncoding(28591).GetString(b); }
        }
    }
}
