using System;
using System.Collections.Generic;

namespace Tepi
{
    // Settings › Bantuan › Tur
    partial class Island
    {
        partial class PrefsWindow
        {
            void TourRows(Action<string> cap, Action<KitRow> add)
            {
                var brief = TepiTourRow();
                Retitle(brief, "Tur singkat", null);
                add(brief);
                var ids = ChapterIds();
                int left = island.ChaptersLeft;
                bool midway = left > 0 && (left < ids.Count || ids.Exists(id => island.ChapterStop(id) != null));
                var full = Button(Lang.T(midway ? "Lanjutkan" : "Mulai"), false, delegate { StepAside("full", island.PlayAllChapters); });
                tabFocus["full"] = full;
                add(Row(Lang.T("Tur lengkap"), Lang.F("{0} bab, bisa berhenti kapan saja", ids.Count), full));
                var pages = JelasRow();
                Retitle(pages, "Semua halaman", null);
                add(pages);
                // Search lists the three tours only
                if (listing) return;
                cap(Lang.T("Bab tur"));
                GuideData();
                guideRows.Clear();
                guideField = null;
                foreach (var b in Fitur.Babak)
                {
                    var row = TourChapterRow(b.Id, b.Nama);
                    tabFocus["bab-" + b.Id] = row;
                    guideRows.Add(row);
                    add(row);
                }
            }

            NavRow TourChapterRow(string id, string name)
            {
                int at = island.ChapterAt(id);
                string state = at > 0 ? Lang.F("Lanjut dari langkah {0}", at) : island.ChapterDone(id) ? Lang.T("Selesai") : Lang.F("{0} langkah", ChapterScript(id).Count);
                var row = new NavRow { Title = name, Height = (int)(40 * Ui) };
                row.SetAside(state, Ui);
                row.AccessibleName = name + ", " + state;
                row.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
                row.Open += delegate { StepAside("bab-" + id, back => island.PlayChapter(id, back)); };
                return row;
            }
        }
    }
}
