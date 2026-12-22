using System;

namespace Tepi
{
    // Nearest exam as a day count: island slot and Ringkasan
    partial class Island
    {
        static readonly string[] ExamWords = { "UTS", "UAS", "UTP", "Kuis", "Quiz", "Ujian", "Midterm", "Final" };

        sealed class ExamCount { public string Short = ""; public int Days; }

        // Nearer of exam and own date
        ExamCount NextExam()
        {
            var exam = ClassExam();
            int days;
            var own = NearestDate(Tanggals(), HomeClock.Now, out days);
            if (own == null || (exam != null && exam.Days <= days)) return exam;
            string name = DateName(own);
            return new ExamCount { Days = days, Short = !Sharing && name.Length > 12 ? name.Substring(0, 11).TrimEnd() + "…" : name };
        }

        ExamCount ClassExam()
        {
            var today = DateTime.Now.Date;

            DateTime best = DateTime.MaxValue;
            string title = null;
            bool fromClass = false;
            if (tasks != null)
                foreach (var t in tasks)
                {
                    if (t.Kind != "ujian" || t.DeadlineUtc <= DateTime.UtcNow) continue;
                    var at = t.DeadlineUtc.ToLocalTime();
                    if (at < best) { best = at; title = t.Title; fromClass = false; }
                    break;
                }
            if (classes != null)
                foreach (var c in classes)
                {
                    if (!c.Exam || c.Cancelled || c.Start <= DateTime.Now) continue;
                    if (c.Start < best) { best = c.Start; title = c.Title; fromClass = true; }
                    break;
                }
            if (title == null || (best.Date - today).TotalDays > 60) return null;
            string word = ExamWord(title);
            string name = title.Length > 12 ? title.Substring(0, 11).TrimEnd() + "…" : title;
            return new ExamCount { Days = (int)(best.Date - today).TotalDays, Short = word ?? (fromClass ? Lang.T("Ujian") : name) };
        }

        static string ExamWord(string title)
        {
            foreach (var part in title.Split(new[] { ' ', '-', ':', '·', '(' }, StringSplitOptions.RemoveEmptyEntries))
                foreach (var w in ExamWords)
                    if (string.Equals(part, w, StringComparison.OrdinalIgnoreCase)) return part.Length <= 3 ? part.ToUpperInvariant() : w;
            return null;
        }

        // "5 hari", "besok", "hari ini"
        static string DaysLeft(int days, bool more)
        {
            if (days <= 0) return Lang.T("hari ini");
            if (days == 1) return Lang.T("besok");
            return more ? Lang.F("{0} hari lagi", days) : Lang.F("{0} hari", days);
        }
    }
}
