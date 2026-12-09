namespace Tepi
{
    // Island ink from the glass under it
    partial class Island
    {
        int isleWorst = -1;
        readonly GlassInk.Hold isleHold = new GlassInk.Hold();

        Tone IsleTone()
        {
            if (!GlassOn) return Ink.Base;
            var pl = plate;
            if (pl != null) isleWorst = pl.Worst;
            return GlassInk.For(Ink.Base, isleWorst, isleHold);
        }
    }
}
