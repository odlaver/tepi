using System;

namespace Tepi
{
    // Mini eyes hop on the beat while a song plays
    partial class Island
    {
        bool EyesBeatOn { get { return settings.GetBool("eyes.beat", false); } }

        // Only the Mini sliver: elsewhere the cover and bars show the music
        bool EyesBeatLive() { return EyesBeatOn && EyesOn && !Anim.Reduced && mediaInfo.Playing && current == View.Mini && !fullscreen && !islandOff; }

        readonly float[] beatBands = new float[Spectrum.Bands];
        readonly System.Windows.Forms.Timer beatTimer = new System.Windows.Forms.Timer { Interval = 33 };
        float beatAvg;
        long beatStep;
        DateTime beatUtc = DateTime.MinValue;
        const double HopSeconds = 0.2;

        // Listens only; the eyes redraw when a hop starts
        void SyncBeat()
        {
            bool want = EyesBeatLive() && spectrum.Active;
            if (want == beatTimer.Enabled) return;
            if (want)
            {
                if (beatStep == 0) beatTimer.Tick += delegate { BeatSense(); };
                beatStep = Environment.TickCount;
                beatAvg = 0;
                beatTimer.Start();
            }
            else beatTimer.Stop();
        }

        // Bass well above its recent level: one hop, at most ~3.5 a second
        void BeatSense()
        {
            if (!EyesBeatLive() || !spectrum.Active) { beatTimer.Stop(); return; }
            long t = Environment.TickCount;
            float dt = Math.Min(0.25f, (t - beatStep) / 1000f);
            beatStep = t;
            spectrum.CopyBands(beatBands);
            float bass = (beatBands[0] + beatBands[1] + beatBands[2]) / 3;
            bool rise = bass > beatAvg * 1.3f + 0.04f && bass > 0.12f;
            beatAvg += (bass - beatAvg) * Math.Min(1, dt * 2.5f);
            var now = DateTime.UtcNow;
            if (!rise || (now - beatUtc).TotalSeconds <= 0.28) return;
            beatUtc = now;
            if (eyePaint != null) LiveWake(eyePaint);
        }

        // Offset now, 0 once the hop is over
        float BeatHop(DateTime now)
        {
            double t = (now - beatUtc).TotalSeconds;
            return t >= 0 && t < HopSeconds ? -(float)Math.Sin(t / HopSeconds * Math.PI) * 1.8f : 0;
        }
    }
}
