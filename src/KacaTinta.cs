namespace Tepi
{
    // Island ink from the glass under it
    partial class Island
    {
        readonly GlassInk.Hold isleHold = new GlassInk.Hold();

        Tone IsleTone()
        {
            return PaneOn ? GlassInk.For(Ink.Base, PaneLook.Worst, isleHold) : Ink.Base;
        }
    }
}
