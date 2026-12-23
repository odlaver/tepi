using System;
using System.Collections.Generic;

namespace Tepi
{
    // Chapters of the full tour, and progress
    partial class Island
    {
        // Chapters in play, one on stage
        sealed class BabMain
        {
            public List<string> Ids;
            public int At;
            public List<TurIsi> Steps;
            // A card follows the last step
            public bool Card;
            // This chapter counts as finished
            public bool Done;
        }

        // Switches the stage itself shows, on or off
        static readonly string[] ShownLive = { "dnd", "drink", "eyes", "stretch", "pray" };

        // Progress: finished ids, and "chapter:step" where stopped

        internal bool ChapterDone(string id) { return Array.IndexOf(settings.Get("tour.bab", "").Split(','), id) >= 0; }

        // Step id, or null at the start
        internal string ChapterStop(string id)
        {
            foreach (var one in settings.Get("tour.di", "").Split(','))
                if (one.StartsWith(id + ":", StringComparison.Ordinal)) return one.Substring(id.Length + 1);
            return null;
        }

        // Step number to go on from, 0 when none
        internal int ChapterAt(string id)
        {
            string stop = ChapterStop(id);
            return stop == null ? 0 : ChapterScript(id).FindIndex(s => s.Id == stop) + 1;
        }

        internal int ChaptersLeft
        {
            get
            {
                int n = 0;
                foreach (var id in PrefsWindow.ChapterIds()) if (!ChapterDone(id)) n++;
                return n;
            }
        }

        void KeepChapter(string id, string step)
        {
            var list = new List<string>();
            foreach (var one in settings.Get("tour.di", "").Split(','))
                if (one.IndexOf(':') > 0 && !one.StartsWith(id + ":", StringComparison.Ordinal)) list.Add(one);
            if (step != null) list.Add(id + ":" + step);
            if (list.Count > 0) settings.Set("tour.di", string.Join(",", list.ToArray()));
            else settings.Remove("tour.di");
        }

        void FinishChapter(string id)
        {
            KeepChapter(id, null);
            if (!ChapterDone(id)) settings.Set("tour.bab", (settings.Get("tour.bab", "") + "," + id).Trim(','));
            settings.Save();
        }

        // Playing

        internal void PlayChapter(string id, Action<bool> closed) { PlayChapters(new List<string> { id }, 0, closed); }

        // Finished ones left out, unless all are
        List<string> ChaptersToGo(out int at, out bool midway)
        {
            Fitur.Muat();
            var all = Fitur.Babak.ConvertAll(b => b.Id);
            Fitur.Lepas();
            var ids = all.FindAll(id => !ChapterDone(id));
            at = 0;
            if (ids.Count == 0)
            {
                ids = all;
                at = Math.Max(0, all.FindIndex(id => ChapterStop(id) != null));
            }
            // Not the very first step
            midway = ids[at] != all[0] || ChapterStop(ids[at]) != null;
            return ids;
        }

        internal bool ChaptersMidway { get { int at; bool midway; ChaptersToGo(out at, out midway); return midway; } }

        internal void PlayAllChapters(Action<bool> closed)
        {
            int at;
            bool midway;
            var ids = ChaptersToGo(out at, out midway);
            PlayChapters(ids, at, closed);
        }

        // One step alone, for the guide
        internal void PlayFeature(string id, Action<bool> closed)
        {
            Fitur.Muat();
            Naskah.Buka();
            var f = Fitur.Cari(id);
            var s = f == null ? null : StepShowing(f);
            var isi = s == null ? null : StepOf(s, ChapterName(f.Bab));
            Naskah.Lepas();
            Fitur.Lepas();
            if (isi == null) closed(false);
            else PlayStep(isi, delegate { closed(false); });
        }

        // Null when only a Settings row shows it
        static NaskahLangkah StepShowing(Fitur f)
        {
            return Naskah.Tur(f.Bab).Find(s => !OnRow(s) && Array.IndexOf(s.Fitur, f.Id) >= 0);
        }

        // closed gets true after "Atur"
        void PlayChapters(List<string> ids, int at, Action<bool> closed)
        {
            CloseTour();
            Fitur.Muat();
            Naskah.Buka();
            var main = new BabMain { Ids = ids, At = at };
            var say = new TurKabar
            {
                Next = i => { if (main.Card && i == main.Steps.Count - 1) ChapterPassed(main); },
                More = () => NextChapter(main),
                Left = i => { if (!main.Done) KeepChapter(main.Ids[main.At], i > 0 ? main.Steps[i].Id : null); settings.Save(); }
            };
            say.Closed = (i, ranOut) =>
            {
                Naskah.Lepas();
                Fitur.Lepas();
                if (closed != null) closed(say.SetUp);
                if (!main.Done && !say.SetUp && !turLate) Announce(Lang.T("Bab berhenti di sini. Lanjutkan dari Bantuan kapan saja."));
            };
            int from = LoadChapter(main);
            PlaySteps(main.Steps, from, say, false);
        }

        void ChapterPassed(BabMain main)
        {
            if (main.Done) return;
            main.Done = true;
            FinishChapter(main.Ids[main.At]);
        }

        // Past the last step: true when one follows
        bool NextChapter(BabMain main)
        {
            ChapterPassed(main);
            if (!main.Card) return false;
            main.At++;
            main.Done = false;
            int from = LoadChapter(main);
            PlayOn(main.Steps, from);
            return true;
        }

        // Returns the step to start from
        int LoadChapter(BabMain main)
        {
            string id = main.Ids[main.At], stop = ChapterStop(id);
            main.Steps = ChapterSteps(id);
            int from = Math.Max(0, main.Steps.FindIndex(s => s.Id == stop));
            main.Card = main.At + 1 < main.Ids.Count;
            if (main.Card)
                main.Steps.Add(new TurIsi
                {
                    Title = Lang.T("Bab ini selesai"), Body = Lang.F("Bab berikutnya: {0}.", ChapterName(main.Ids[main.At + 1])),
                    Chapter = ChapterName(id), Next = Lang.T("Lanjut"), Close = Lang.T("Cukup dulu")
                });
            return from;
        }

        // Script to steps

        static string ChapterName(string id)
        {
            var bab = Fitur.Babak.Find(b => b.Id == id);
            return bab == null ? "" : bab.Nama;
        }

        static bool OnRow(NaskahLangkah s) { return s.Panggung.StartsWith("Row:", StringComparison.Ordinal); }

        // Settings rows last: the window opens once
        internal static List<NaskahLangkah> ChapterScript(string id)
        {
            var all = Naskah.Tur(id);
            var list = all.FindAll(s => !OnRow(s));
            list.AddRange(all.FindAll(OnRow));
            return list;
        }

        List<TurIsi> ChapterSteps(string id)
        {
            string name = ChapterName(id);
            var list = ChapterScript(id).ConvertAll(s => StepOf(s, name));
            for (int i = 0; i < list.Count; i++) { list[i].At = i + 1; list[i].Of = list.Count; }
            return list;
        }

        TurIsi StepOf(NaskahLangkah s, string chapter)
        {
            var isi = new TurIsi
            {
                Id = s.Id, Stage = s.Panggung, Ring = s.Cincin, Title = IsiNaskah(s.Judul), Body = IsiNaskah(s.Teks),
                Chapter = chapter, Act = TurIsi.ActFor(s.Coba)
            };
            // Off once everything it shows is off
            FiturKeadaan goal = null, off = null;
            bool on = false;
            foreach (var id in s.Fitur)
            {
                var f = Fitur.Cari(id);
                if (f == null) continue;
                var now = CekFitur(f);
                if (now.Nyala || Array.IndexOf(ShownLive, now.Key) >= 0) on = true;
                else if (off == null) off = now;
                if (goal == null && now.Page.Length > 0) goal = now;
            }
            if (!on && off != null)
            {
                goal = off;
                isi.Off = off.Kalimat;
                isi.Lent = off.Key != null && off.Key != "phone";
            }
            if (OnRow(s)) isi.Do = delegate { if (prefs != null && !prefs.IsDisposed) prefs.StageLanded(); };
            else if (goal != null) isi.Do = delegate { OpenSetting(goal.Page, goal.Row); };
            return isi;
        }

        // Read before the tour frees its data
        Action OpenPart(string key)
        {
            var k = Fitur.Kunci(key);
            if (k == null) return null;
            string page = k.Page, row = k.Row;
            return delegate { OpenSetting(page, row); };
        }

        // "Atur": the row, or what turns it on
        void OpenSetting(string page, string row)
        {
            string title = row.Length > 0 ? Lang.T(row) : "";
            OpenPrefsRow(page, title);
            prefs.StageLanded();
            if (title.Length > 0) prefs.BeginInvoke(new Action(delegate { prefs.LandNear(title); }));
        }
    }
}
