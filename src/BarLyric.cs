using System;

namespace Tepi
{
    // One lyric line in the top bar, right of the notch
    partial class Island
    {
        // Auto-hidden bar: the island keeps its lyrics
        internal bool BarLyricOn { get { return TopBarOn && settings.GetBool("bar.lyric", false) && !settings.GetBool("bar.hide", false); } }

        internal float IslandHalfWidth { get { return Math.Max(sw.Value, sw.Target) / 2; } }

        internal bool BarLyricLive { get { return BarLyricOn && LyricsReady && mediaInfo.Playing; } }

        // Index of the sung line, -1 in a break
        internal int BarLyricIndex()
        {
            if (!BarLyricLive) return -1;
            double pos = mediaInfo.Position(DateTime.UtcNow);
            int i = lyrics.IndexAt(pos);
            if (i < 0) return -1;
            if (pos > lyrics.SungUntil(i) + 2500 && lyrics.NextAt(i) - pos > 3000) return -1;
            return i;
        }

        internal string BarLyric()
        {
            int i = BarLyricIndex();
            return i < 0 ? "" : LyricText(i);
        }
    }
}
