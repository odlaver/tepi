namespace Tepi
{
    // Guide hooks into the tour stage
    partial class Island
    {
        partial class PrefsWindow
        {
            // Off until the stage can play
            static readonly bool GuideStage = false;

            // Whether a feature has something to show
            bool CanShow(Fitur f)
            {
                foreach (var step in Naskah.Tur(f.Bab))
                    if (System.Array.IndexOf(step.Fitur, f.Id) >= 0 && !step.Panggung.StartsWith("Row:", System.StringComparison.Ordinal)) return true;
                return false;
            }

            void ShowFeature(string id) { }

            void StartGuideChapter(string id) { }
        }
    }
}
