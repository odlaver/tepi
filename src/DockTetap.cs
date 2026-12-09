namespace Tepi
{
    // Dock zoom: fixed or shifting
    partial class Island
    {
        // Own zoom setting keeps shifting
        void MigrateMagMode()
        {
            if (settings.Has("dockbar.magmode")) return;
            bool own = settings.Has("dockbar.mag") && settings.GetBool("dockbar.magnify", true) && settings.GetInt("dockbar.mag", 150) > 100;
            settings.Set("dockbar.magmode", own ? "geser" : "tetap");
            settings.Save();
        }
    }
}
