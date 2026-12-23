using System;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    // Sleep timer: pause music or lock
    partial class Island
    {
        // Marks the last-minute card
        sealed class SleepCard { }

        static readonly int[] SleepSteps = { 15, 30, 60, 90 };

        // Null means an ordinary timer
        string sleepDo;
        bool sleepAsked;
        // Set by tests; nothing really happens
        internal Action<string> sleepRun = null;
        Action actSleepCancel, actSleepMenu;

        void StartSleep(int minutes, string act)
        {
            StartTimer(TimerKind.Countdown, TimeSpan.FromMinutes(minutes), act == "lock" ? Lang.T("Kunci laptop") : Lang.T("Jeda lagu"));
            sleepDo = act;
            if (act == "pause" && !(mediaInfo.Present && mediaInfo.Playing))
                ShowWarn('\0', Lang.T("Belum ada lagu yang diputar"), Lang.T("Timer tidur tetap berjalan"), true);
        }

        // Any other timer drops it
        void DropSleep()
        {
            sleepDo = null;
            sleepAsked = false;
            CloseSleepCard();
        }

        void CloseSleepCard()
        {
            if (toast != null && toast.Data is SleepCard) DismissToast();
        }

        // Last minute: countdown with cancel
        void SleepWarn(DateTime now)
        {
            var left = timerEndUtc - now;
            if (timerPaused || left.TotalSeconds > 60)
            {
                sleepAsked = false;
                CloseSleepCard();
                return;
            }
            if (sleepAsked)
            {
                if (toast != null && toast.Data is SleepCard) Kick();
                return;
            }
            var t = ShowToast(View.Pray, 75, 3, true, true);
            if (t == null) return;
            sleepAsked = true;
            t.Data = new SleepCard();
            t.Flag = true;
            t.Hold = true;
        }

        void SleepEnd(DateTime now)
        {
            string act = sleepDo;
            // Laptop slept through it: cancel
            bool late = now - timerEndUtc > TimeSpan.FromMinutes(2);
            timerKind = TimerKind.Off;
            DropSleep();
            if (late)
            {
                SleepNews(Lang.T("Timer tidur dibatalkan"), Lang.T("Laptop sempat tidur, jadi tidak ada yang dijalankan"), 30);
                return;
            }
            if (act == "pause" && !(mediaInfo.Present && mediaInfo.Playing))
            {
                SleepNews(Lang.T("Timer tidur selesai"), Lang.T("Tidak ada lagu yang sedang diputar"), 8);
                return;
            }
            if (sleepRun != null) sleepRun(act);
            else if (Settings.TestMode) Log.Write("sleep timer: " + act);
            else if (act == "lock") SessionPower.Lock();
            else media.Pause();
            if (act == "pause") SleepNews(Lang.T("Lagu dijeda"), Lang.T("Timer tidur selesai"), 8);
        }

        // Silent: the person may be asleep
        void SleepNews(string title, string detail, double seconds)
        {
            var t = ShowToast(View.Info, seconds, 3, false, true);
            if (t == null) return;
            t.Glyph = Ink.IcoQuiet;
            t.Title = title;
            t.Detail = detail;
        }

        string SleepTitle() { return sleepDo == "lock" ? Lang.T("Laptop akan dikunci") : Lang.T("Lagu akan dijeda"); }

        string SleepLeft() { return Lang.F("{0} detik", Math.Max(0, (int)Math.Ceiling((timerEndUtc - DateTime.UtcNow).TotalSeconds))); }

        void SleepCancel()
        {
            if (sleepDo != null) StopTimer();
        }

        static readonly System.Text.RegularExpressions.Regex SleepSaid = new System.Text.RegularExpressions.Regex(
            @"^(?:(jeda|pause|matikan|stop)\s+(?:lagu|musik|music|the music)|(kunci|lock)\s+(?:the\s+)?(?:laptop|layar|screen))\s+(?:(?:dalam|in)\s+)?(\d{1,3})\s*(jam|hours?|menit|mnt|minutes?|min)(?:\s+(?:lagi|later))?$");

        // "jeda lagu 30 menit lagi"
        OfflinePlan SleepAsk(string low)
        {
            var m = SleepSaid.Match(low);
            if (!m.Success) return null;
            string act = m.Groups[2].Success ? "lock" : "pause";
            int minutes = int.Parse(m.Groups[3].Value);
            if (m.Groups[4].Value.StartsWith("j") || m.Groups[4].Value.StartsWith("h")) minutes *= 60;
            if (minutes < 1 || minutes > 600) return null;
            string title = act == "lock" ? Lang.F("Kunci laptop dalam {0}", SpanText(TimeSpan.FromMinutes(minutes))) : Lang.F("Jeda lagu dalam {0}", SpanText(TimeSpan.FromMinutes(minutes)));
            return Plan(Ink.IcoTimer, title, delegate
            {
                if (timerKind == TimerKind.Focus) return Said(Lang.T("Fokus sedang berjalan. Hentikan fokus dulu."));
                StartSleep(minutes, act);
                return Did(Ink.IcoTimer, title);
            });
        }

        // Tray submenu and timer card

        void FillSleepMenu(ToolStripItemCollection items)
        {
            foreach (var pair in new[] { new[] { "pause", "Jeda lagu" }, new[] { "lock", "Kunci laptop" } })
            {
                string act = pair[0];
                var group = new ToolStripMenuItem(Lang.T(pair[1]));
                foreach (int step in SleepSteps)
                {
                    int minutes = step;
                    var item = new ToolStripMenuItem(Lang.F("{0} menit", minutes));
                    // A running focus asks first
                    if (timerKind == TimerKind.Focus)
                        item.DropDownItems.Add(Lang.T("Hentikan fokus, lalu mulai"), null, delegate { StopTimer(); StartSleep(minutes, act); });
                    else item.Click += delegate { StartSleep(minutes, act); };
                    group.DropDownItems.Add(item);
                }
                items.Add(group);
            }
        }

        void SleepMenu()
        {
            var at = MenuAt("tmSleep");
            var m = new ContextMenuStrip();
            FillSleepMenu(m.Items);
            StyleMenu(m);
            m.Closed += delegate { BeginInvoke(new Action(m.Dispose)); };
            m.Show(at);
        }

        // Header pill on the empty card
        void DrawSleepPill(RectangleF r)
        {
            if (actSleepMenu == null) actSleepMenu = SleepMenu;
            string label = Lang.T("Timer tidur");
            float w = p.Measure(label, Ink.Semi(13f)) + 32;
            Pill(new RectangleF(r.Right - Ink.ModulePad - w, r.Y + 13, w, 30), "tmSleep", label, PillKind.Secondary, actSleepMenu);
        }
    }
}
