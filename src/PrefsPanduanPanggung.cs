using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    // Settings steps aside for the stage
    partial class Island
    {
        partial class PrefsWindow
        {
            static readonly bool GuideStage = true;

            // Page, place and focus to return to
            sealed class Tempat
            {
                public string Section, Query, Feature, Focus;
                public int Shown, Scroll;
            }

            // Hidden for a tour; left through "Atur"
            Tempat away, landing;

            public bool StageAway { get { return away != null; } }

            // Known without loading the guide
            internal static List<string> ChapterIds()
            {
                var ids = new List<string>();
                foreach (var set in GuideGroups)
                    for (int i = 1; i < set.Length; i++) ids.Add(set[i]);
                return ids;
            }

            // Whether a feature has something to show
            static bool CanShow(Fitur f) { return StepShowing(f) != null; }

            void ShowFeature(string id) { StepAside("show", back => island.PlayFeature(id, back)); }

            void StartGuideChapter(string id) { StepAside("start", back => island.PlayChapter(id, back)); }

            // Hidden, not closed: everything stays as it was
            void StepAside(string focus, Action<Action<bool>> play)
            {
                EndJelas(false, false);
                var at = away = new Tempat
                {
                    Section = section, Query = guideQuery, Feature = guideFeature, Focus = focus,
                    Shown = guideShown, Scroll = -content.AutoScrollPosition.Y
                };
                play(setUp => StepBack(at, setUp));
                // First step on a row: stays in view
                if (away == at && !island.RowWinShown) Hide();
            }

            void StepBack(Tempat at, bool setUp)
            {
                away = null;
                if (IsDisposed) return;
                if (setUp) { landing = at; return; }
                section = at.Section;
                guideQuery = at.Query;
                guideFeature = at.Feature;
                guideShown = at.Shown;
                Fill(Visible ? Slide : Instant);
                side.RevealSelected();
                var place = new Point(0, at.Scroll);
                content.AutoScrollPosition = place;
                if (!Visible) Show();
                Activate();
                Control c;
                if (tabFocus.TryGetValue(at.Focus, out c) && !c.IsDisposed) c.Focus();
                content.AutoScrollPosition = place;
            }

            // Alt+Left returns from where "Atur" led
            internal void StageLanded()
            {
                var at = landing;
                landing = null;
                if (at != null) guideFrom = new GuideOrigin { Target = section, Back = at.Section, Id = at.Feature, Scroll = at.Scroll };
            }
        }
    }
}
