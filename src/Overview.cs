using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    // Overview: the user's cards, live ones first
    partial class Island
    {
        const float HomeCardH = 92, HomeMusicH = 76, HomeGap = 10;

        class Sender
        {
            public NotifItem Latest;
            public int Count;
        }

        enum HomeCard { Quota, Media, Agents, Timer, Class, Messages, Shelf, Weather, Battery, Clips, Pray }

        // Enum order: settings ids, names, settings notes
        static readonly string[] HomeIds = { "quota", "media", "agents", "timer", "class", "messages", "shelf", "weather", "battery", "clips", "pray" };
        static readonly string[] HomeNames = { "Kuota AI", "Musik", "Agen", "Timer", "Kuliah", "Pesan", "Rak", "Cuaca", "Baterai", "Clipboard", "Sholat" };
        static readonly string[] HomeNotes =
        {
            "Saat pemakaian 70% ke atas", "Saat musik diputar", "Sesi agen dan izin yang menunggu", "Saat timer berjalan", "Kelas dan tenggat terdekat",
            "Pesan yang belum dibuka", "Berkas di Rak", "Suhu dan peringatan hujan", "Laptop dan perangkat Bluetooth", "Teks terakhir yang disalin", "Waktu sholat berikutnya"
        };
        static readonly char[] HomeGlyphs = { '\uEC4A', '\uE8D6', '\uE756', '\uE916', '\uE7BE', '\uE8BD', '\uE7B8', '\uE753', '\uE83F', '\uE77F', '\uE708' };
        const string DefaultHome = "quota,media,agents,timer,class,messages,shelf";

        HomeCard[] homeCards = new HomeCard[0];
        readonly Spring homeScroll = new Spring(0, 300, 34, 0.2f);
        readonly List<HomeCard> homeShown = new List<HomeCard>();
        readonly List<KeyValuePair<HomeCard, RectangleF>> homeSlots = new List<KeyValuePair<HomeCard, RectangleF>>();
        float homeContentH;
        // Visible list area; hits stay inside
        RectangleF homeClip;
        Action[] homeMenus;
        static readonly Action noAct = delegate { };

        bool HomeHasMedia { get { return mediaInfo.Present && mediaInfo.Title.Length > 0; } }

        // Auto: running things rise; list: as ordered
        bool HomeAuto { get { return settings.Get("home.sort", "auto") != "list"; } }

        void LoadHome()
        {
            var list = new List<HomeCard>();
            foreach (var part in settings.Get("home.cards", DefaultHome).Split(','))
            {
                int v = Array.IndexOf(HomeIds, part.Trim());
                if (v >= 0 && !list.Contains((HomeCard)v)) list.Add((HomeCard)v);
            }
            homeCards = list.ToArray();
        }

        void SetHomeCards(List<HomeCard> cards)
        {
            var ids = new List<string>();
            foreach (var c in cards) ids.Add(HomeIds[(int)c]);
            settings.Set("home.cards", string.Join(",", ids.ToArray()));
            settings.Save();
            LoadHome();
            Kick();
        }

        void HideHomeCard(HomeCard c)
        {
            var list = new List<HomeCard>(homeCards);
            list.Remove(c);
            SetHomeCards(list);
            if (prefs != null && !prefs.IsDisposed) prefs.Relayout();
        }

        // Warm JIT and fonts offscreen
        void WarmUp()
        {
            if (g == null || current == View.Panel) return;
            var keepG = g;
            int keepPage = page;
            bool keepHits = hitsOn;
            var keepT = p.T;
            var now = DateTime.UtcNow;
            try
            {
                using (var bmp = new Bitmap(canvasW, canvasH, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
                using (var wg = Graphics.FromImage(bmp))
                {
                    wg.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    wg.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                    wg.ScaleTransform(scale, scale);
                    g = wg;
                    p.G = wg;
                    hitsOn = false;
                    p.T = Ink.Base;
                    for (int pg = 0; pg < PageNames.Length; pg++)
                    {
                        page = pg;
                        DrawPage(pg, PanelW, 340, now);
                    }
                    DrawAlbumLayout(PanelW, 340, now, 0);
                    DrawLyricsLayout(PanelW, 340, now, 0);
                    // Warm every font size used
                    const string sample = "abcdefghijklmnopqrstuvwxyz ABCDEFGHIJKLMNOPQRSTUVWXYZ 0123456789 .,:;·…%+-'\"!?()";
                    foreach (var px in new[] { 12f, 12.5f, 13f, 13.5f, 14f, 14.5f, 15f, 15.5f, 17f, 18f, 20f, 22f, 26f, 34f }) p.Text(sample, Ink.Display(px), p.T.Text, 0, 20);
                    foreach (var px in new[] { 10.5f, 11f, 11.5f, 12f, 12.5f, 13f, 13.5f, 14f, 14.5f, 15f }) p.Text(sample, Ink.Semi(px), p.T.Text, 0, 20);
                    foreach (var px in new[] { 9.5f, 10.5f, 11f, 11.5f, 12f }) p.Text(sample, Ink.Small(px), p.T.Text, 0, 20);
                    foreach (var px in new[] { 11.5f, 12f, 12.5f, 13f, 13.5f, 14f, 15f }) p.Text(sample, Ink.Text(px), p.T.Text, 0, 20);
                    foreach (var px in new[] { 11.5f, 12f }) p.Text(sample, Ink.Mono(px), p.T.Text, 0, 20);
                    char[] glyphs = { Ink.IcoVol0, Ink.IcoVol1, Ink.IcoVol2, Ink.IcoVol3, Ink.IcoMute, Ink.IcoBolt, Ink.IcoWifi, Ink.IcoGlobe, Ink.IcoCam, Ink.IcoMic,
                                      Ink.IcoTerminal, Ink.IcoCalendar, Ink.IcoRefresh, Ink.IcoLock, Ink.IcoBell, IcoMicOff, '\uE73E', '\uE711', '\uE74D', '\uE8D6', '\uE7BE' };
                    foreach (var px in new[] { 10f, 12f, 13f, 14f, 15f, 16f, 20f })
                        foreach (var c in glyphs) p.Icon(c, px, p.T.Text, 20, 20);
                }
                SliceShadow(30, 1f);
            }
            catch (Exception ex) { Log.Write("warmup: " + ex.Message); }
            finally
            {
                g = keepG;
                p.G = keepG;
                page = keepPage;
                hitsOn = keepHits;
                p.T = keepT;
                tabSnap = true;
            }
        }

        // Messages grouped by sender, newest first
        List<Sender> Senders()
        {
            var list = new List<Sender>();
            var index = new Dictionary<string, Sender>();
            foreach (var n in notifs)
            {
                string key = n.AppId + "|" + (n.Title.Length > 0 ? n.Title : n.AppName);
                Sender s;
                if (!index.TryGetValue(key, out s))
                {
                    s = new Sender { Latest = n };
                    index[key] = s;
                    list.Add(s);
                }
                s.Count++;
            }
            return list;
        }

        // Something to show, or a setup step the user asked for
        bool HomeHas(HomeCard c)
        {
            switch (c)
            {
                case HomeCard.Quota: return QuotaCount(true) > 0;
                case HomeCard.Media: return HomeHasMedia;
                case HomeCard.Agents: return approvals.Count > 0 || sessions.Count > 0;
                case HomeCard.Timer: return TimerOn;
                case HomeCard.Class: return ClassCardOn() || HasOwnDate();
                case HomeCard.Messages: return notifs.Count > 0 && NotifOn;
                case HomeCard.Shelf: return shelf.Count > 0;
                case HomeCard.Battery: return hasBattery || btBattery.Count > 0;
                case HomeCard.Clips: return !ClipsOn || clips.Count > 0;
            }
            return true;
        }

        // 0 pinned, 1 running now, 2 the rest, 3 quiet leftovers
        int HomeRank(HomeCard c)
        {
            switch (c)
            {
                case HomeCard.Quota:
                case HomeCard.Media: return 0;
                case HomeCard.Agents: return approvals.Count > 0 || BusyCount() > 0 ? 1 : 3;
                case HomeCard.Timer: return 1;
            }
            return 2;
        }

        bool ClassCardOn()
        {
            var next = NextClass();
            return (next != null && (next.Start - DateTime.Now).TotalHours < 24) || (tasks != null && tasks.Count > 0);
        }

        static bool WideCard(HomeCard c) { return c == HomeCard.Quota || c == HomeCard.Media; }

        float CardHeight(HomeCard c)
        {
            if (c == HomeCard.Quota) return QuotaGlanceH() - HomeGap;
            return c == HomeCard.Media ? HomeMusicH : HomeCardH;
        }

        // Wide cards fill a row; halves pair up, a lone one widens
        void HomeLayout(float full)
        {
            homeShown.Clear();
            foreach (var c in homeCards) if (HomeHas(c)) homeShown.Add(c);
            // Stable by rank: insertion keeps user order
            if (HomeAuto)
                for (int i = 1; i < homeShown.Count; i++)
                {
                    var c = homeShown[i];
                    int rank = HomeRank(c), j = i - 1;
                    while (j >= 0 && HomeRank(homeShown[j]) > rank) { homeShown[j + 1] = homeShown[j]; j--; }
                    homeShown[j + 1] = c;
                }
            homeSlots.Clear();
            // Wide panels fit three to a row
            int cols = full >= 544 ? 3 : 2, open = -1;
            float y = 0;
            foreach (var c in homeShown)
            {
                if (!WideCard(c))
                {
                    if (open < 0) open = homeSlots.Count;
                    homeSlots.Add(new KeyValuePair<HomeCard, RectangleF>(c, new RectangleF(0, y, 0, HomeCardH)));
                    if (homeSlots.Count - open == cols) { CloseRow(open, full); open = -1; y += HomeCardH + HomeGap; }
                    continue;
                }
                if (open >= 0) { CloseRow(open, full); open = -1; y += HomeCardH + HomeGap; }
                float h = CardHeight(c);
                homeSlots.Add(new KeyValuePair<HomeCard, RectangleF>(c, new RectangleF(0, y, full, h)));
                y += h + HomeGap;
            }
            if (open >= 0) { CloseRow(open, full); y += HomeCardH + HomeGap; }
            homeContentH = Math.Max(0, y - HomeGap);
        }

        // Cards in a row share its width
        void CloseRow(int from, float full)
        {
            int n = homeSlots.Count - from;
            float w = (full - (n - 1) * HomeGap) / n;
            for (int i = 0; i < n; i++)
            {
                var s = homeSlots[from + i];
                homeSlots[from + i] = new KeyValuePair<HomeCard, RectangleF>(s.Key, new RectangleF(i * (w + HomeGap), s.Value.Y, w, s.Value.Height));
            }
        }

        // Only the quota line: the resting scene below it
        bool HomeQuiet { get { return homeSlots.Count == 0 || (homeSlots.Count == 1 && homeSlots[0].Key == HomeCard.Quota); } }

        float HomeHeroH { get { return EyesOn ? 182 : 150; } }

        float HomeHeight()
        {
            HomeLayout(PanelW - 2 * PageEdge);
            if (HomeQuiet) return PanelTop + HomeHeroH + (homeSlots.Count > 0 ? homeContentH + HomeGap : 0);
            return Math.Min(MaxH, PanelTop + 2 + homeContentH + PageEdge);
        }

        float HomeView() { return PanelHeight() - PanelTop - 2 - PageEdge; }

        void DrawHome(float w, float h, DateTime now)
        {
            float x0 = PageEdge, full = w - 2 * x0, top = PanelTop + 2;
            HomeLayout(full);
            if (HomeQuiet)
            {
                float shift = 0;
                if (homeSlots.Count > 0)
                {
                    var q = homeSlots[0].Value;
                    DrawQuotaGlance(x0, top + q.Y, full);
                    shift = homeContentH + HomeGap + 4;
                }
                DrawHomeHero(w, PanelTop + shift, now);
                return;
            }
            float max = Math.Max(0, homeContentH - (h - top - PageEdge));
            if (homeScroll.Target > max) homeScroll.Target = max;
            homeClip = new RectangleF(0, PanelTop - 2, w, h - PanelTop - 4);
            var st = g.Save();
            g.IntersectClip(homeClip);
            float off = top - homeScroll.Value;
            // Not drawn a moment ago: land in place
            bool snap = (now - homeDrawnUtc).TotalSeconds > 0.2;
            homeDrawnUtc = now;
            DropGone();
            for (int i = 0; i < homeSlots.Count; i++)
            {
                float born;
                var r = GlideCard(homeSlots[i].Key, homeSlots[i].Value, snap, now, out born);
                r.Offset(x0, off);
                if (r.Bottom < homeClip.Top || r.Top > homeClip.Bottom) continue;
                float dy, a = RowIn(i, now, out dy) * born, keep = p.Alpha;
                p.Alpha = keep * a;
                r.Offset(0, dy);
                if (homeSlots[i].Key == HomeCard.Quota) DrawQuotaGlance(r.X, r.Y, r.Width);
                else DrawHomeCard(homeSlots[i].Key, r, now);
                p.Alpha = keep;
            }
            g.Restore(st);
            homeClip = RectangleF.Empty;
        }

        // Cards glide to new slots when ranks change
        sealed class CardGlide
        {
            public readonly Spring X = new Spring(0, 1, 1, 0.05f), Y = new Spring(0, 1, 1, 0.05f), W = new Spring(0, 1, 1, 0.05f), H = new Spring(0, 1, 1, 0.05f);
            public DateTime Born;
            public bool Settled { get { return X.Settled && Y.Settled && W.Settled && H.Settled; } }
        }

        readonly Dictionary<HomeCard, CardGlide> homeGlide = new Dictionary<HomeCard, CardGlide>();
        DateTime homeDrawnUtc;

        RectangleF GlideCard(HomeCard c, RectangleF to, bool snap, DateTime now, out float born)
        {
            CardGlide m;
            if (!homeGlide.TryGetValue(c, out m))
            {
                m = new CardGlide();
                foreach (var s in new[] { m.X, m.Y, m.W, m.H }) Springs.Tune(s, 0.34f, 0.9f);
                // A card that turns up later fades in
                m.Born = snap ? DateTime.MinValue : now;
                homeGlide[c] = m;
                snap = true;
            }
            m.X.Target = to.X; m.Y.Target = to.Y; m.W.Target = to.Width; m.H.Target = to.Height;
            if (snap || Anim.Reduced) { m.X.Snap(to.X); m.Y.Snap(to.Y); m.W.Snap(to.Width); m.H.Snap(to.Height); }
            born = Anim.Reduced ? 1 : Ease.OutCubic((float)(now - m.Born).TotalSeconds / 0.28f);
            return new RectangleF(m.X.Value, m.Y.Value, m.W.Value, m.H.Value);
        }

        // Gone cards start fresh if they return
        void DropGone()
        {
            if (homeGlide.Count == 0) return;
            List<HomeCard> gone = null;
            foreach (var c in homeGlide.Keys)
            {
                bool shown = false;
                foreach (var s in homeSlots) if (s.Key == c) { shown = true; break; }
                if (!shown) (gone ?? (gone = new List<HomeCard>())).Add(c);
            }
            if (gone != null) foreach (var c in gone) homeGlide.Remove(c);
        }

        void StepHome(float dt)
        {
            foreach (var m in homeGlide.Values) { m.X.Step(dt); m.Y.Step(dt); m.W.Step(dt); m.H.Step(dt); }
        }

        bool HomeMoving()
        {
            var now = DateTime.UtcNow;
            foreach (var m in homeGlide.Values) if (!m.Settled || (now - m.Born).TotalSeconds < 0.3) return true;
            return false;
        }

        // Nothing going on: the eyes, the time, today
        void DrawHomeHero(float w, float top, DateTime now)
        {
            var local = DateTime.Now;
            float cy = top + 43;
            if (EyesOn)
            {
                DrawEyes(w / 2, top + 30, 1.9f);
                cy = top + 84;
            }
            p.TextCenter(Fmt.Clock(local), Ink.Display(34f), p.T.Text, w / 2, cy);
            string wl = WeatherLine(), day = local.ToString("dddd, d MMMM", Fmt.Id);
            p.TextCenter(wl == null ? day : day + "  ·  " + wl, Ink.Text(13f), p.T.Sub, w / 2, cy + 34);
            p.TextCenter(Lang.T("Tidak ada yang menunggu"), Ink.Small(11.5f), p.T.Hint, w / 2, cy + 56);
        }

        // Right click: hide it, or tune the list
        Action HomeMenuAct(HomeCard c)
        {
            if (homeMenus == null) homeMenus = new Action[HomeIds.Length];
            int i = (int)c;
            if (homeMenus[i] == null) homeMenus[i] = delegate { HomeMenu(c); };
            return homeMenus[i];
        }

        void HomeMenu(HomeCard c)
        {
            var m = new ContextMenuStrip();
            m.Items.Add(new ToolStripMenuItem(Lang.T(HomeNames[(int)c])) { Enabled = false });
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(Lang.T("Sembunyikan dari Ringkasan"), null, delegate { HideHomeCard(c); });
            m.Items.Add(Lang.T("Atur Ringkasan…"), null, delegate { BeginInvoke(new Action(delegate { OpenPrefs("home"); })); });
            StyleMenu(m);
            m.Closed += delegate { BeginInvoke(new Action(m.Dispose)); };
            m.Show(Control.MousePosition);
        }

        // Card shell: hover lifts, press sinks; null act means look only
        void CardBase(RectangleF r, string id, HomeCard card, Action act)
        {
            var hit = homeClip.IsEmpty ? r : RectangleF.Intersect(r, homeClip);
            if (hit.Height > 6) AddHit(hit, id, act ?? noAct, null, HomeMenuAct(card));
            bool live = act != null, down = live && Pressed(id);
            float sink = live ? PressK(id) : 0;
            r.Inflate(-1.5f * sink, -1.5f * sink);
            p.FillRound(r, 20, down ? p.T.FillHover : live ? Ink.Mix(p.T.Fill, p.T.FillHover, 0.6f * HoverK(id)) : p.T.Fill);
        }

        void DrawHomeMusic(RectangleF r, DateTime now)
        {
            CardBase(r, "homeMusic", HomeCard.Media, delegate { SetPage(PageMusic, false); });
            DrawCover(new RectangleF(r.X + 12, r.Y + 12, 52, 52), 12);
            float tx = r.X + 76, bx = r.Right - 110.6f, right = bx - 16;
            p.Text(mediaInfo.Title, Ink.Semi(14f), p.T.Text, tx, r.Y + 28, right - tx, StringAlignment.Near);
            p.Text(mediaInfo.Artist.Length > 0 ? mediaInfo.Artist : mediaInfo.App, Ink.Text(12f), p.T.Sub, tx, r.Y + 48, right - tx, StringAlignment.Near);
            // Transport on the right
            float cy = r.Y + 38;
            var prev = new RectangleF(bx, cy - 15, 30, 30);
            var play = new RectangleF(bx + 36, cy - 18, 36, 36);
            var next = new RectangleF(bx + 78, cy - 15, 30, 30);
            DrawControl(prev, "homePrev", delegate { media.Previous(); }, (b, c) => p.Skip(b.X + b.Width / 2, b.Y + b.Height / 2, 11, c, false));
            AddHit(play, "homePlay", delegate { media.TogglePlay(); });
            p.Circle(play.X + 18, play.Y + 18, 17 + HoverK("homePlay") - 2.5f * PressK("homePlay"), p.T.Text);
            if (mediaInfo.Playing) p.Pause(play.X + 18, play.Y + 18, 11.5f, p.T.Bg);
            else p.Play(play.X + 18, play.Y + 18, 12, p.T.Bg);
            DrawControl(next, "homeNext", delegate { media.Next(); }, (b, c) => p.Skip(b.X + b.Width / 2, b.Y + b.Height / 2, 11, c, true));
            // Thin progress along the bottom
            if (mediaInfo.DurationMs > 0)
            {
                var track = new RectangleF(tx, r.Bottom - 15, r.Right - 12 - tx, 3);
                LiveRect(track, ProgressFps(track.Width), t =>
                {
                    float f = Ease.Clamp01((float)(mediaInfo.Position(t) / mediaInfo.DurationMs));
                    p.FillRound(track, 1.5f, p.T.Line);
                    p.FillRound(new RectangleF(track.X, track.Y, Math.Max(3, track.Width * f), 3), 1.5f, p.T.Progress);
                });
            }
        }

        void DrawHomeCard(HomeCard kind, RectangleF r, DateTime now)
        {
            switch (kind)
            {
                case HomeCard.Media: DrawHomeMusic(r, now); break;
                case HomeCard.Agents: DrawAgentsCard(r, now); break;
                case HomeCard.Class: DrawClassCard(r); break;
                case HomeCard.Messages: DrawMessagesCard(r); break;
                case HomeCard.Timer: DrawTimerCard(r, now); break;
                case HomeCard.Shelf: DrawShelfCard(r); break;
                case HomeCard.Weather: DrawWeatherCard(r); break;
                case HomeCard.Battery: DrawBatteryCard(r); break;
                case HomeCard.Clips: DrawClipsCard(r); break;
                case HomeCard.Pray: DrawHomePray(r); break;
            }
        }

        // Caption; exam days beside when room
        void ExamCaption(RectangleF r, char glyph, string caption, bool exam)
        {
            CardCaption(r, glyph, caption);
            var c = exam ? NextExam() : null;
            if (c == null) return;
            var f = Ink.Semi(11.5f);
            float room = r.Width - 50 - p.Measure(caption, f) - 10;
            string text = c.Short + " · " + DaysLeft(c.Days, true);
            if (p.Measure(text, f) > room) text = c.Short + " · " + DaysLeft(c.Days, false);
            float w = p.Measure(text, f);
            if (w > room) return;
            TextEnd(text, f, c.Days <= 1 ? p.T.AccentText : p.T.Sub, r.Right - 16, r.Y + 22, w + 2);
        }

        // Small caption at the card's top
        void CardCaption(RectangleF r, char glyph, string caption)
        {
            p.Icon(glyph, 12f, p.T.Sub, r.X + 16 + Ink.IconHalf(glyph, 12f), r.Y + 22);
            p.Text(caption, Ink.Semi(11.5f), p.T.Sub, r.X + 34, r.Y + 22, r.Width - 48, StringAlignment.Near);
        }

        // Feature off: what to do, one line each
        void CardSetup(RectangleF r, string title, string detail)
        {
            TextLead(title, Ink.Semi(14f), p.T.Text, r.X + 16, r.Y + 50, r.Width - 30);
            TextLead(detail, Ink.Small(11.5f), p.T.Sub, r.X + 16, r.Y + 72, r.Width - 30);
        }

        void DrawAgentsCard(RectangleF r, DateTime now)
        {
            CardBase(r, "homeAgents", HomeCard.Agents, delegate { SetPage(PageAgents, false); });
            var s = BusySession();
            if (s == null) { var list = SortedSessions(); s = list.Count > 0 ? list[0] : null; }
            int busy = BusyCount();
            CardCaption(r, Ink.IcoTerminal, approvals.Count > 0 ? Lang.T("Menunggu izin") : busy > 1 ? Lang.F("{0} agen bekerja", busy) : Lang.T("Agen"));
            if (s == null) return;
            // Rows close up over the plan bar
            bool plan = s.Plan != null && s.Plan.Count > 0;
            float tx = r.X + 46, one = r.Y + (plan ? 44 : 50), two = r.Y + (plan ? 61 : 72);
            DrawStateMark(s, r.X + 26, (one + two) / 2 - 0.4f);
            p.Text(s.Project, Ink.Semi(13.5f), p.T.Text, tx, one, r.Right - tx - 16, StringAlignment.Near);
            string line = s.State == AgentState.Done && s.LastMessage.Length > 0 ? s.LastMessage : AgentLine(s);
            p.Text(line, Ink.Small(11.5f), p.T.Sub, tx, two, r.Right - tx - 16, StringAlignment.Near);
            if (plan) DrawPlanBar(s, new RectangleF(tx, r.Bottom - 19, r.Right - tx - 16, 3));
        }

        void DrawClassCard(RectangleF r)
        {
            if (!ClassCardOn()) { DrawDateCard(r); return; }
            var next = NextClass();

            var task = tasks != null && tasks.Count > 0 ? tasks[0] : null;
            var now = DateTime.Now;
            bool classFirst = next != null && (task == null || ((next.Start - now).TotalHours < 12 && next.Start.ToUniversalTime() < task.DeadlineUtc));
            if (classFirst)
            {
                CardBase(r, "homeClass", HomeCard.Class, delegate { ShowSchedule(); });
                bool running = now >= next.Start;
                bool kuliaClass = next.Source == "kulia";
                ExamCaption(r, Ink.IcoCalendar, running ? (kuliaClass ? Lang.T("Kelas berjalan") : Lang.T("Acara berjalan")) : kuliaClass ? Lang.T("Kelas berikutnya") : Lang.T("Acara berikutnya"), !next.Exam);
                string big = running ? Lang.F("sampai {0}", Fmt.Hm(next.End)) : Fmt.Left(next.Start - now);
                // Starting within the hour: the accent
                bool soon = !running && (next.Start - now).TotalMinutes <= 60;
                TextLead(big, Ink.Display(20f), soon ? p.T.AccentText : p.T.Text, r.X + 16, r.Y + 50, r.Width - 30);
                TextLead(next.Title + (next.Room.Length > 0 ? " · " + next.Room : ""), Ink.Small(11.5f), p.T.Sub, r.X + 16, r.Y + 72, r.Width - 30);
                return;
            }
            CardBase(r, "homeTask", HomeCard.Class, delegate { ShowTasks(); });
            ExamCaption(r, '\uE7BE', task.Kind == "ujian" ? Lang.T("Ujian terdekat") : Lang.T("Tenggat terdekat"), task.Kind != "ujian");
            bool urgent = (task.DeadlineUtc - DateTime.UtcNow).TotalHours < 24;
            TextLead(Relative(task, DateTime.UtcNow), Ink.Display(20f), urgent ? p.T.AccentText : p.T.Text, r.X + 16, r.Y + 50, r.Width - 30);
            TextLead(task.Title, Ink.Small(11.5f), p.T.Sub, r.X + 16, r.Y + 72, r.Width - 30);
        }

        // Latest sender up front; the rest as a count
        void DrawMessagesCard(RectangleF r)
        {
            CardBase(r, "homeMsgs", HomeCard.Messages, delegate { SetPage(PageMessages, false); });
            var senders = Senders();
            CardCaption(r, Ink.IcoBell, Lang.F("{0} pesan", notifs.Count));
            if (senders.Count == 0) return;
            var latest = senders[0].Latest;
            var badge = new RectangleF(r.X + 16, r.Y + 36, 26, 26);
            DrawAppBadge(latest, badge);
            float tx = badge.Right + 8, right = r.Right - 16, cy = r.Y + 49;
            var apps = ChipApps();
            if (apps.Count >= 2)
            {
                // One dot and count per app; tap jumps to that app's messages
                var cf = Ink.SmallSemi(11f);
                right += 5 + Ink.BearRight("0", cf);
                for (int i = apps.Count - 1; i >= 0; i--)
                {
                    string app = apps[i];
                    int n = 0;
                    NotifItem first = null;
                    foreach (var it in notifs) if (it.AppName == app) { n++; if (first == null) first = it; }
                    string num = n.ToString();
                    float cw = p.Measure(num, cf) + 20;
                    var chip = new RectangleF(right - cw, cy - 11, cw, 22);
                    string id = "homeApp" + i;
                    float hk = HoverK(id);
                    if (hk > 0) p.FillRound(chip, 11, Ink.A(p.T.Fill, hk));
                    var brand = BrandInk(first);
                    p.Circle(chip.X + 8, cy, 3.5f, brand.IsEmpty ? p.T.Sub : brand);
                    p.Text(num, cf, p.T.Sub, chip.X + 15, cy, cw - 15, StringAlignment.Near);
                    if (pointerOver || keyboardMode) AddHit(chip, id, delegate { notifApp = app; notifScroll.Snap(0); SetPage(PageMessages, false); });
                    right -= cw + 2;
                }
                right -= 6;
            }
            else if (senders.Count > 1)
            {
                string more = Lang.F("+{0} lainnya", senders.Count - 1);
                var mf = Ink.Small(11f);
                TextEnd(more, mf, p.T.Sub, right, cy, 2000);
                right -= p.Measure(more, mf) + 8;
            }
            p.Text(NotifTitle(latest), Ink.Semi(12.5f), p.T.Text, tx, cy, right - tx, StringAlignment.Near);
            TextLead(NotifBody(latest), Ink.Small(11.5f), p.T.Sub, r.X + 16, r.Y + 72, r.Width - 30);
        }

        void DrawTimerCard(RectangleF r, DateTime now)
        {
            CardBase(r, "homeTimer", HomeCard.Timer, delegate { SetPage(PageControl, false); });
            CardCaption(r, '\uE916', timerPaused ? TimerLabel() + Lang.T(" · dijeda") : TimerLabel());
            LiveRect(new RectangleF(r.X + 15, r.Y + 51, 26, 26), timerPaused ? 0 : TickFps, t => DrawTimerRing(r.X + 28, r.Y + 64, 11f));
            LiveTimer(Ink.Display(22f), timerPaused ? p.T.Sub : p.T.Text, r.X + 48, r.Y + 64, StringAlignment.Near, r.Right - r.X - 58);
        }

        void DrawShelfCard(RectangleF r)
        {
            CardBase(r, "homeShelf", HomeCard.Shelf, delegate { shelfSeg = 0; shelfSegX.Snap(0); SetPage(PageShelf, false); });
            CardCaption(r, '\uE7B8', Lang.F("{0} berkas di rak", shelf.Count));
            int show = Math.Min(Math.Max(1, (int)((r.Width - 26) / 40)), shelf.Count);
            for (int i = 0; i < show; i++) DrawShelfThumb(shelf[i], new RectangleF(r.X + 16 + i * 40, r.Y + 42, 34, 34), 9);
        }

        // Temperature big, rain below
        void DrawWeatherCard(RectangleF r)
        {
            if (!WeatherOn)
            {
                CardBase(r, "homeWeather", HomeCard.Weather, delegate { BeginInvoke(new Action(delegate { OpenPrefs("remind"); })); });
                CardCaption(r, '\uE753', Lang.T("Cuaca"));
                CardSetup(r, Lang.T("Pilih kota"), Lang.T("Untuk cuaca dan peringatan hujan"));
                return;
            }
            CardBase(r, "homeWeather", HomeCard.Weather, null);
            var city = PrayCity();
            CardCaption(r, '\uE753', city != null ? city.Name : Lang.T("Cuaca"));
            var w = weather;
            if (w == null || (DateTime.UtcNow - w.Utc).TotalHours > 3)
            {
                Spinner(r.X + 23.6f, r.Y + 58, 6.5f, p.T.Sub);
                p.Text(Lang.T("Memuat cuaca…"), Ink.Text(12.5f), p.T.Sub, r.X + 38, r.Y + 58, r.Width - 52, StringAlignment.Near);
                return;
            }
            string temp = w.Temp + "°";
            Font big = Ink.Display(26f), word = Ink.Semi(12.5f);
            TextLead(temp, big, p.T.Text, r.X + 16, r.Y + 50, r.Width - 30);
            float tw = p.Measure(temp, big);
            p.Text(WeatherWord(w.Code), word, p.T.Sub, r.X + 22 + tw, OnBase(r.Y + 50, big, word), r.Width - tw - 36, StringAlignment.Near);
            string rain = w.Raining ? Lang.T("Sedang hujan") : w.RainIn < 0 ? Lang.T("Belum ada tanda hujan")
                        : w.RainIn < 15 ? Lang.T("Sebentar lagi hujan") : Lang.F("Hujan sekitar {0} menit lagi", (w.RainIn + 7) / 15 * 15);
            TextLead(rain, Ink.Small(11.5f), w.Raining || w.RainIn >= 0 ? p.T.AccentText : p.T.Sub, r.X + 16, r.Y + 72, r.Width - 30);
        }

        // Laptop first, Bluetooth devices after
        void DrawBatteryCard(RectangleF r)
        {
            CardBase(r, "homeBattery", HomeCard.Battery, null);
            CardCaption(r, onAc && hasBattery ? Ink.IcoPlug : '\uE83F', Lang.T("Baterai"));
            var tail = new System.Text.StringBuilder();
            int shownBt = 0;
            string lead = null;
            int leadPct = -1;
            foreach (var kv in btBattery)
            {
                if (!hasBattery && lead == null) { lead = kv.Key; leadPct = kv.Value; continue; }
                if (shownBt == 2) break;
                if (tail.Length > 0) tail.Append("  ·  ");
                tail.Append(kv.Key).Append(' ').Append(Ink.Percent(kv.Value));
                shownBt++;
            }
            int pct = hasBattery ? battery : leadPct;
            if (pct < 0) return;
            string big = Ink.Percent(pct);
            Font bf = Ink.Display(22f), sf = Ink.Small(11.5f), tf = Ink.Small(11f);
            string state = hasBattery ? (onAc ? (pct >= 100 ? Lang.T("penuh") : Lang.T("mengisi daya")) : BatteryLeftText()) : lead;
            string rest = tail.ToString();
            float bw = p.Measure(big, bf);
            // Devices beside the number if room
            float room = r.Width - bw - 46 - (string.IsNullOrEmpty(state) ? 0 : p.Measure(state, sf) + 8);
            bool beside = p.Measure(rest, tf) <= room;
            float cy = r.Y + (beside ? 50 : 42);
            TextLead(big, bf, p.T.Text, r.X + 16, cy, r.Width - 30);
            if (!string.IsNullOrEmpty(state)) p.Text(state, sf, p.T.Sub, r.X + 24 + bw, OnBase(cy, bf, sf), r.Width - bw - 38, StringAlignment.Near);
            if (beside) TextEnd(rest, tf, p.T.Sub, r.Right - 16, OnBase(cy, bf, tf), room + 2);
            else TextLead(rest, tf, p.T.Sub, r.X + 16, r.Y + 61.5f, r.Width - 30);
            // Level along the bottom; low and unplugged turns red
            var bar = new RectangleF(r.X + 16, r.Bottom - 19, r.Width - 32, 3);
            p.FillRound(bar, 1.5f, p.T.Line);
            bool low = hasBattery && !onAc && pct <= 20;
            p.FillRound(new RectangleF(bar.X, bar.Y, Math.Max(3, bar.Width * pct / 100f), 3), 1.5f, low ? p.T.Negative : p.T.Progress);
        }

        // Windows' own estimate, when it has one
        string BatteryLeftText()
        {
            Native.SYSTEM_POWER_STATUS ps;
            if (!Native.GetSystemPowerStatus(out ps) || ps.BatteryLifeTime <= 0) return "";
            return Lang.F("sisa {0}", Fmt.Left(TimeSpan.FromSeconds(ps.BatteryLifeTime)));
        }

        void DrawClipsCard(RectangleF r)
        {
            if (!ClipsOn)
            {
                CardBase(r, "homeClips", HomeCard.Clips, delegate { SetFlag("clipboard", true); });
                CardCaption(r, '\uE77F', Lang.T("Clipboard"));
                CardSetup(r, Lang.T("Riwayat clipboard mati"), Lang.T("Klik untuk menyalakan"));
                return;
            }
            CardBase(r, "homeClips", HomeCard.Clips, delegate { ShowClips(); });
            CardCaption(r, '\uE77F', Lang.T("Clipboard"));
            var c = clips[0];
            foreach (var x in clips) if (x.Utc > c.Utc) c = x;
            p.TextBox(c.Kind == ClipKind.Text ? Preview(c.Text, 160) : ClipTitle(c), Ink.Text(12.5f), p.T.Text, new RectangleF(r.X + 16, r.Y + 31, r.Width - 30, 36), StringAlignment.Near);
            TextLead(ClipMeta(c), Ink.Small(11f), p.T.Hint, r.X + 16, r.Y + 72, r.Width - 30);
        }

        void DrawHomePray(RectangleF r)
        {
            if (PrayCity() == null)
            {
                CardBase(r, "homePray", HomeCard.Pray, delegate { BeginInvoke(new Action(delegate { OpenPrefs("remind"); })); });
                CardCaption(r, IcoPray, Lang.T("Sholat"));
                CardSetup(r, Lang.T("Pilih kota"), Lang.T("Untuk waktu sholat hari ini"));
                return;
            }
            CardBase(r, "homePray", HomeCard.Pray, delegate { SetPage(PageRemind, false); });
            CardCaption(r, IcoPray, Lang.T("Sholat berikutnya"));
            DateTime at;
            int i = NextPrayer(out at);
            if (i < 0) return;
            TextLead(Lang.T(PrayTimes.Names[i]) + " " + PrayClock(i, at), Ink.Display(20f), p.T.Text, r.X + 16, r.Y + 50, r.Width - 30);
            string left = Lang.F("{0} lagi", Fmt.Left(at - HomeClock.UtcNow));
            TextLead(prayAbroad.Length > 0 ? left + ", " + prayAbroad : left, Ink.Small(11.5f), p.T.Sub, r.X + 16, r.Y + 72, r.Width - 30);
        }
    }
}
