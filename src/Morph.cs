using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Tepi
{
    // Morph: bubble necks and growing cards
    partial class Island
    {
        static bool morphOn;
        // Smooth-min reach, DIPs
        const float MorphK = 12f, MorphSnap = 8f;

        // Field inputs for this frame
        float mCapR, mUb, mBr, mK;
        readonly List<PointF> mPts = new List<PointF>();
        readonly List<float> mUs = new List<float>(), mTs = new List<float>();

        // Bubble joined by a smooth-min union
        bool MorphBubble(float cy, float bx, float br, out RectangleF bounds)
        {
            bounds = RectangleF.Empty;
            if (!morphOn || Anim.Reduced || bubble.Settled || shell.Height > CapR * 2 + 1) return false;
            bool lefty = RightHanded;
            float capR = CapR, capX = lefty ? shell.Left + capR : shell.Right - capR, dir = lefty ? -1 : 1;
            mCapR = capR;
            mBr = br;
            mUb = (bx - capX) * dir;
            float gap = mUb - br - capR;
            float ramp = Ease.Clamp01(bubble.Value / 0.3f);
            ramp = ramp * ramp * (3 - 2 * ramp);
            // Neck holds to the snap, then lets go
            mK = gap < MorphSnap ? Math.Max(MorphK * ramp, 2.2f * gap) : 2.2f * MorphSnap * Ease.Clamp01((BubbleGap - gap) / (BubbleGap - MorphSnap));
            mK = Math.Max(0.01f, mK);
            float end = Math.Max(capR, mUb + br) + mK / 2 + 1;
            float maxT, maxU;
            if (!Trace(bridge, capX, dir, cy, end, out maxT, out maxU)) { bridge.Reset(); return false; }
            float x0 = capX, x1 = capX + dir * maxU;
            bounds = new RectangleF(Math.Min(x0, x1), cy - maxT, Math.Abs(x1 - x0), maxT * 2);
            bridgeOn = true;
            if (!paneFrame) return true;
            // Same field, both circles smaller: an even inset
            float d = RingInset(br * 2, br * 2), t, u;
            mCapR = capR - d;
            mBr = br - d;
            dropIn.Reset();
            if (!Trace(dropIn, capX, dir, cy, end, out t, out u)) dropIn.AddEllipse(bx - mBr, cy - mBr, mBr * 2, mBr * 2);
            return true;
        }

        // Union outline as mirrored half thicknesses
        bool Trace(GraphicsPath into, float capX, float dir, float cy, float end, out float maxT, out float maxU)
        {
            // Axis samples, refined where steep
            var us = mUs;
            var ts = mTs;
            us.Clear();
            ts.Clear();
            float pu = 0, pt = Half(0);
            us.Add(pu);
            ts.Add(pt);
            for (float u = 1; ; u += 1)
            {
                float cu = Math.Min(u, end), ct = Half(cu);
                Refine(pu, pt, cu, ct, 7, us, ts);
                us.Add(cu);
                ts.Add(ct);
                pu = cu;
                pt = ct;
                if (cu >= end) break;
            }
            // Each inside run is one figure
            maxT = maxU = 0;
            int i = 0, n = us.Count;
            while (i < n)
            {
                if (ts[i] < 0) { i++; continue; }
                int j = i;
                while (j + 1 < n && ts[j + 1] >= 0) j++;
                mPts.Clear();
                // Rounded ends meet on the axis
                if (i > 0) mPts.Add(new PointF(capX + dir * (us[i - 1] + us[i]) / 2, cy));
                for (int k = i; k <= j; k++) mPts.Add(new PointF(capX + dir * us[k], cy - ts[k]));
                if (j + 1 < n) mPts.Add(new PointF(capX + dir * (us[j] + us[j + 1]) / 2, cy));
                for (int k = j; k >= i; k--) mPts.Add(new PointF(capX + dir * us[k], cy + ts[k]));
                into.AddPolygon(mPts.ToArray());
                for (int k = i; k <= j; k++) { maxT = Math.Max(maxT, ts[k]); maxU = Math.Max(maxU, us[k]); }
                i = j + 1;
            }
            return maxT > 0;
        }

        // Adds midpoints between two samples
        void Refine(float u0, float t0, float u1, float t1, int depth, List<float> us, List<float> ts)
        {
            if (depth == 0) return;
            bool edge = (t0 < 0) != (t1 < 0);
            if (!edge && (t0 < 0 || (Math.Abs(t1 - t0) < 0.45f && u1 - u0 <= 1.01f))) return;
            if (edge && u1 - u0 < 0.02f) return;
            float um = (u0 + u1) / 2, tm = Half(um);
            Refine(u0, t0, um, tm, depth - 1, us, ts);
            us.Add(um);
            ts.Add(tm);
            Refine(um, tm, u1, t1, depth - 1, us, ts);
        }

        // Half thickness at u, -1 outside
        float Half(float u)
        {
            if (Field(u, 0) >= 0) return -1;
            float lo = 0, hi = Math.Max(mCapR, mBr) + mK / 4 + 2;
            for (int it = 0; it < 12; it++)
            {
                float mid = (lo + hi) / 2;
                if (Field(u, mid) < 0) lo = mid; else hi = mid;
            }
            return lo;
        }

        // Cap and bubble, smooth union
        float Field(float u, float y)
        {
            float a = (float)Math.Sqrt(u * u + y * y) - mCapR, du = u - mUb;
            float b = (float)Math.Sqrt(du * du + y * y) - mBr;
            float h = Ease.Clamp01(0.5f + 0.5f * (b - a) / mK);
            return b + (a - b) * h - mK * h * (1 - h);
        }

        abstract partial class GlassSheet
        {
            Rectangle growFrom;

            // Card outline grows from its button
            bool GrowShape(ref RectangleF r, ref float radius)
            {
                if (!morphOn || Anim.Reduced || growFrom.Width < 4 || growFrom.Height < 4 || r.Width < 4 || r.Height < 4) return false;
                float k = Ease.Clamp01(open.Value);
                if (k >= 0.999f) return false;
                float aw = Math.Min(r.Width, growFrom.Width / scale), ah = Math.Min(r.Height, growFrom.Height / scale);
                float ax = (growFrom.X - Left) / scale;
                ax = Math.Max(r.X, Math.Min(r.Right - aw, ax));
                float ay = down ? r.Y : r.Bottom - ah;
                // Across first, then along: a drop stretching
                float kx = 1 - (1 - k) * (1 - k), ky = k;
                var from = new RectangleF(ax, ay, aw, ah);
                r = RectangleF.FromLTRB(Ease.Lerp(from.Left, r.Left, kx), Ease.Lerp(from.Top, r.Top, ky), Ease.Lerp(from.Right, r.Right, kx), Ease.Lerp(from.Bottom, r.Bottom, ky));
                radius = Math.Min(Ease.Lerp(Math.Min(aw, ah) * 0.3f, radius, k), Math.Min(r.Width, r.Height) / 2);
                return true;
            }
        }

        partial class PrefsWindow
        {
            void MorphRows(Action<KitRow> add)
            {
                add(Row(Lang.T("Bentuk cair"), Lang.T("Gelembung samping menyatu dan lepas dari island seperti tetesan, kartu tumbuh dari tombolnya; mati saat Kurangi gerak"), Switch("glass.morph", false, on =>
                {
                    settings.Set("glass.morph", on);
                    settings.Save();
                    morphOn = on;
                })));
            }
        }
    }
}
