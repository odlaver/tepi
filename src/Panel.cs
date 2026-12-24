using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Tepi
{
    partial class Island
    {
        // Empty state, midway from head to foot; returns button top
        float Empty(float w, char glyph, string title, string detail, bool button = true, float foot = 252, float head = TabY + TabH)
        {
            var df = Ink.Text(12.5f);
            // Icon top to button end, or last baseline
            bool one = p.Measure(detail, df) <= PanelW - 96;
            float tall = button ? 136 : detail.Length == 0 ? 47.3f : one ? 69.5f : 86;
            float top = (head + foot - tall) / 2;
            p.Icon(glyph, 20f, p.T.Sub, w / 2, top + 10);
            p.TextCenter(title, Ink.Semi(15f), p.T.Text, w / 2, top + 42);
            if (one) p.TextCenter(detail, df, p.T.Sub, w / 2, top + 65.1f);
            else p.TextBox(detail, df, p.T.Sub, new RectangleF(48, top + 56, w - 96, 38), StringAlignment.Center);
            return top + 102;
        }

        readonly Spring listDrop = new Spring(0, 300, 30, 0.05f);
        int listDropPage = -1;
        DateTime listDropSince;

        // A lone row sits mid-panel; glides as rows change
        float ListDrop(int pg, float rows, float foot, float head = TabY + TabH)
        {
            float to = foot > 150 ? 0 : Math.Max(0, (head + foot - rows) / 2 - PanelTop - 2);
            if (pg != page) return to;
            var since = pageSwitchUtc > panelOpenedUtc ? pageSwitchUtc : panelOpenedUtc;
            if (listDropPage != pg || listDropSince != since || Anim.Reduced || StageStill)
            {
                listDropPage = pg;
                listDropSince = since;
                listDrop.Snap(to);
            }
            else listDrop.Target = to;
            return listDrop.Value;
        }

        void Button(RectangleF r, string id, string label, bool filled, Action act)
        {
            float hk = HoverK(id);
            bool down = Pressed(id);
            AddHit(r, id, act);
            // Held: the button sinks a little
            float s = Squish(id, r, 0.95f);
            if (filled)
            {
                p.FillRound(r, 10, down ? Ink.A(p.T.Text, 0.68f) : Ink.A(p.T.Text, 1 - 0.18f * hk));
                p.TextCenter(label, Ink.Semi(13f), p.T.Bg, r.X + r.Width / 2, r.Y + r.Height / 2);
            }
            else
            {
                if (hk > 0 || down) p.FillRound(r, 10, SoftFill(id));
                p.StrokeRound(r, 10, p.T.Sub, 1.2f);
                p.TextCenter(label, Ink.Semi(13f), p.T.Text, r.X + r.Width / 2, r.Y + r.Height / 2);
            }
            Unsquish(r, s);
        }

        // Music

        void DrawControl(RectangleF r, string id, Action act, Action<RectangleF, Color> glyph)
        {
            AddHit(r, id, act);
            float s = Squish(id, r, 0.9f);
            if (HoverK(id) > 0 || Pressed(id)) p.Circle(r.X + r.Width / 2, r.Y + r.Height / 2, r.Width / 2, SoftFill(id));
            glyph(r, p.T.Text);
            Unsquish(r, s);
        }

        // Scrolling lyrics; current line sweeps
        void DrawTeleprompter(RectangleF box, DateTime now)
        {
            if (lyrics == null || lyrics.Key != mediaInfo.Key || lyrics.State == LyricState.Loading)
            {
                Spinner(box.X + 8, box.Y + 26, 6f, p.T.Sub);
                p.Text(Lang.T("Mencari lirik…"), Ink.Text(12.5f), p.T.Sub, box.X + 22, box.Y + 26, box.Width - 22, StringAlignment.Near);
                return;
            }
            if (lyrics.State == LyricState.Plain) { DrawPlainLyrics(box); return; }
            if (lyrics.State != LyricState.Synced)
            {
                string msg = lyrics.State == LyricState.Failed ? Lang.T("Server lirik tidak terjangkau · dicoba lagi otomatis") : !settings.GetBool("lyrics.online", true) ? Lang.T("Pencarian lirik online dimatikan") : Lang.T("Lirik tidak ditemukan di LRCLIB maupun NetEase");
                p.TextBox(msg, Ink.Text(12.5f), p.T.Sub, new RectangleF(box.X, box.Y + 16, box.Width, 40));
                return;
            }
            // Seek targets where lines come to rest
            float anchor = box.Y + 34;
            // Right click shifts lyric timing
            if (!mediaInfo.CanSeek && lyrics.State == LyricState.Synced) AddHit(box, "lyBox", delegate { }, null, LyricMenu);
            if (mediaInfo.CanSeek)
                for (int i = Math.Max(0, (int)(lyricScroll.Target / LyricLineH) - 2); i < lyrics.Lines.Count; i++)
                {
                    float y = anchor + i * LyricLineH - lyricScroll.Target;
                    if (y > box.Bottom + LyricLineH) break;
                    if (lyrics.Lines[i].Text.Length == 0 || y <= box.Top || y >= box.Bottom) continue;
                    double at = lyrics.Lines[i].AtMs;
                    int li = i;
                    AddHit(new RectangleF(box.X, y - LyricLineH / 2, box.Width, LyricLineH), "ly" + i, delegate { media.Seek(at + 50); }, null, delegate { LyricMenu(li); });
                }
            // List scrolls alone
            LiveRect(box, t => PaintTeleprompter(box, t));
        }

        double PaintTeleprompter(RectangleF box, DateTime now)
        {
            var st = g.Save();
            g.IntersectClip(box);
            double pos = mediaInfo.Position(now);
            float anchor = box.Y + 34;
            float alpha = p.Alpha, lit = Ease.OutCubic((float)(now - lyricSwitchUtc).TotalSeconds / 0.2f);
            int first = Math.Max(0, (int)(lyricScroll.Value / LyricLineH) - 2);
            for (int i = first; i < lyrics.Lines.Count; i++)
            {
                float d = i * LyricLineH - lyricScroll.Value;
                float y = anchor + d;
                if (y > box.Bottom + LyricLineH) break;
                if (y < box.Top - LyricLineH) continue;
                var line = lyrics.Lines[i];
                if (line.Text.Length == 0) continue;
                float edge = Ease.Clamp01((y - box.Top - 4) / 24f) * Ease.Clamp01((box.Bottom - y - 4) / 24f);
                p.Alpha = alpha * edge;
                if (i == lyricIndex)
                {
                    // Long lines shrink to fit
                    var big = Ink.Display(15.5f);
                    float mw = p.Measure(line.Text, big);
                    var font = mw <= box.Width ? big : Ink.Display(Math.Max(12f, (float)Math.Floor(15.5f * box.Width / mw * 2) / 2));
                    p.Text(line.Text, font, Ink.Mix(p.T.Sub, p.T.Text, Ease.Clamp01(lit)), box.X, y, box.Width, StringAlignment.Near);
                }
                else p.Text(line.Text, Ink.Text(13.5f), i < lyricIndex ? p.T.Hint : p.T.Sub, box.X, y, box.Width, StringAlignment.Near);
            }
            p.Alpha = alpha;
            g.Restore(st);
            // 60 fps while moving, else next line
            if (!lyricScroll.Settled || lit < 1) return 1 / 60.0;
            if (!mediaInfo.Playing) return 0;
            double next = lyricIndex >= 0 ? lyrics.NextAt(lyricIndex) : lyrics.Lines.Count > 0 ? lyrics.Lines[0].AtMs : double.MaxValue;
            return next == double.MaxValue ? 0 : Math.Max(0.01, (next - pos) / 1000 + 0.005);
        }

        readonly Spring plainScroll = new Spring(0, 300, 34, 0.2f);
        string plainKey;
        const float PlainLineH = 22f;

        // Untimed lyrics, wheel-scrolled
        void DrawPlainLyrics(RectangleF box)
        {
            if (plainKey != lyrics.Key) { plainKey = lyrics.Key; plainScroll.Snap(0); }
            p.Text(Lang.T("Lirik tanpa waktu"),Ink.Small(11f), p.T.Hint, box.X, box.Y + 8, box.Width, StringAlignment.Near);
            var area = new RectangleF(box.X, box.Y + 20, box.Width, box.Height - 20);
            var st = g.Save();
            g.IntersectClip(area);
            float alpha = p.Alpha;
            for (int i = 0; i < lyrics.Lines.Count; i++)
            {
                float y = area.Y + 12 + i * PlainLineH - plainScroll.Value;
                if (y < area.Top - PlainLineH) continue;
                if (y > area.Bottom + PlainLineH) break;
                float edge = Ease.Clamp01((y - area.Top) / 18f) * Ease.Clamp01((area.Bottom - y) / 18f);
                p.Alpha = alpha * edge;
                p.Text(lyrics.Lines[i].Text, Ink.Text(13f), p.T.Sub, area.X, y, area.Width, StringAlignment.Near);
            }
            p.Alpha = alpha;
            g.Restore(st);
        }

        // Agents

        // Session open to its checklist
        string planOpen;
        // Row lit after a jump from a toast
        string agentFocus;
        DateTime agentFocusUtc = DateTime.MinValue;

        // Agent tab, scrolled to this session, plan open
        void ShowAgent(AgentSession s)
        {
            Show(PageAgents);
            if (s == null) return;
            if (s.Plan != null && s.Plan.Count > 0) { planOpen = s.Id; planOpenK.Snap(1); planClosing = null; }
            float y = 0;
            foreach (var x in SortedSessions()) { if (x == s) break; y += AgentRowH(x); }
            float view = AgentsHeight() - PanelTop - 8 - QuotaBlockH();
            agentScroll.Snap(Math.Max(0, Math.Min(y, AgentsContentH() - view)));
            agentFocus = s.Id;
            agentFocusUtc = DateTime.UtcNow;
            Kick();
        }

        float AgentRowH(AgentSession s)
        {
            float h = 56;
            if (s.Plan != null && s.Plan.Count > 0) h += 12;
            if (planOpen == s.Id && s.Plan != null) h += PlanListH(s);
            return h;
        }

        // Plan list unrolls: opening row in, previous out
        Spring planOpenK = new Spring(0, 1, 1, 0.003f), planCloseK = new Spring(0, 1, 1, 0.003f);
        string planClosing;

        void TogglePlan(string id)
        {
            if (planOpen != null)
            {
                planClosing = planOpen;
                planCloseK.Value = planOpenK.Value;
                planCloseK.Velocity = 0;
                Springs.Tune(planCloseK, 0.26f, 1f);
                planCloseK.Target = 0;
            }
            bool reopen = planOpen != id && id == planClosing;
            planOpen = planOpen == id ? null : id;
            planOpenK.Value = reopen ? planCloseK.Value : 0;
            planOpenK.Velocity = 0;
            Springs.Tune(planOpenK, 0.32f, 1f);
            planOpenK.Target = 1;
            if (reopen) planClosing = null;
            if (Anim.Reduced) { planOpenK.Snap(1); planCloseK.Snap(0); }
            Kick();
        }

        float PlanK(AgentSession s)
        {
            if (s.Id == planOpen) return Ease.Clamp01(planOpenK.Value);
            if (s.Id == planClosing) return Ease.Clamp01(planCloseK.Value);
            return 0;
        }

        void StepPlan(float dt)
        {
            planOpenK.Step(dt);
            planCloseK.Step(dt);
            if (planClosing != null && planCloseK.Settled) planClosing = null;
        }

        bool PlanMoving() { return !planOpenK.Settled || planClosing != null; }

        // Height as drawn this frame
        float AgentRowShownH(AgentSession s)
        {
            float h = 56;
            if (s.Plan != null && s.Plan.Count > 0) h += 12;
            if (s.Plan != null) h += PlanListH(s) * PlanK(s);
            return h;
        }

        float AgentsContentH()
        {
            float h = 0;
            foreach (var s in sessions.Values) h += AgentRowH(s);
            return h;
        }

        void DrawAgentsPage(float w, float h, DateTime now)
        {
            if (hub != null && hub.Error != null)
            {
                float hy = Empty(w, Ink.IcoTerminal, Lang.T("Server hook mati"), hub.Error + Lang.T(" · agent.port di settings.ini"));
                Button(new RectangleF(w / 2 - 80, hy, 160, 34), "agentPort", Lang.T("Ganti port"), false, delegate { OpenPrefs("agents-hook"); });
                return;
            }
            float qh = DrawQuotaBlock(w, PanelTop + 2);
            var list = SortedSessions();
            if (list.Count == 0)
            {
                float ay = Empty(w, Ink.IcoTerminal, Lang.T("Belum ada sesi agen"), linked.Length > 0 ? Lang.T("Terhubung: ") + linked : Lang.T("Belum terhubung"),
                                 linked.Length == 0, AgentsHeight(), qh > 0 ? PanelTop + qh - 1.5f : TabY + TabH);
                // Nothing linked yet: one click to the setup
                if (linked.Length == 0) Button(new RectangleF(w / 2 - 80, ay, 160, 34), "agentLink", Lang.T("Hubungkan agen"), true, delegate { OpenPrefs("agents"); });
                return;
            }
            var area = new RectangleF(10, PanelTop - 1 + qh, w - 20, h - PanelTop - 9 - qh);
            var st = g.Save();
            g.IntersectClip(area);
            float y = area.Y - agentScroll.Value + ListDrop(PageAgents, AgentsContentH() - 6, AgentsHeight());
            for (int i = 0; i < list.Count; i++)
            {
                var s = list[i];
                float rowH = AgentRowShownH(s), dy, a = RowIn(i, now, out dy);
                float top = y + dy;
                y += rowH;
                if (top + rowH < area.Top || top > area.Bottom) continue;
                float keep = p.Alpha;
                p.Alpha = keep * a;
                DrawAgentRow(s, w, top, rowH, i < list.Count - 1);
                p.Alpha = keep;
            }
            g.Restore(st);
        }

        void DrawAgentRow(AgentSession s, float w, float y, float rowH, bool divider)
        {
            float cy = y + 28;
            float right = w - PageText;
            var row = new RectangleF(PageEdge, y + 3, w - 2 * PageEdge, rowH - 6);
            string rowId = "agent" + s.Id;
            var session = s;
            AddHit(row, rowId, delegate { if (!FocusTerminal(session)) ShowFail(Ink.IcoTerminal, Lang.T("Terminal tidak ditemukan"), session.Project, true); });
            if (HoverK(rowId) > 0 || Pressed(rowId)) p.FillRound(row, 16, SoftFill(rowId));
            // Just jumped here: an accent wash that fades
            float lit = s.Id == agentFocus ? 1 - Ease.OutCubic((float)((DateTime.UtcNow - agentFocusUtc).TotalSeconds / 1.6)) : 0;
            if (lit > 0) p.FillRound(row, 16, Ink.A(p.T.Accent, 0.16f * lit));
            DrawStateMark(s, PageText + 10, cy);
            var semi = Ink.Semi(13.5f);
            p.Text(s.Project, semi, p.T.Text, 60, cy - 10, 220, StringAlignment.Near);
            float px = 60 + Math.Min(220, p.Measure(s.Project, semi)) + 8;
            p.Text(AgentTag(s), Ink.Small(11f), p.T.Sub, px, cy - 9.5f, 160, StringAlignment.Near);
            // Hover offers prompt box for live sessions
            string sendId = "send" + s.Id;
            bool canSend = s.State != AgentState.Ended && s.Window != IntPtr.Zero;
            float ck = turSend ? 1 : canSend ? Math.Max(HoverK(rowId), HoverK(sendId)) : 0;
            if (ck > 0)
            {
                // Status word hands over to Chat
                float a0 = p.Alpha, sk = HoverK(sendId);
                var send = new RectangleF(right - 58 + 4 * (1 - ck) * Moves, cy - 21, 58, 22);
                if (Hover(rowId) || Hover(sendId)) AddHit(send, sendId, delegate { AskAgent(session); });
                if (ck < 1) { p.Alpha = a0 * (1 - ck); TextEnd(StateWord(session), Ink.Small(11f), p.T.Sub, right, cy - 10, 2000); }
                p.Alpha = a0 * ck;
                p.FillRound(send, 11, Ink.Mix(p.T.Accent, p.T.Text, sk));
                p.TextCenter(Lang.T("Chat"), Ink.Semi(10.5f), Ink.Mix(p.T.OnAccent, p.T.Bg, sk), send.X + send.Width / 2, send.Y + 11);
                p.Alpha = a0;
            }
            else
            {
                // Working time ticks alone, once a second
                LiveRect(new RectangleF(right - 160, cy - 18, 160, 16), s.State == AgentState.Working ? TickFps : 0, () => StateWord(session).GetHashCode(),
                         t => TextEnd(StateWord(session), Ink.Small(11f), p.T.Sub, right, cy - 10, 2000));
            }
            string meta = Summary(s, DateTime.UtcNow);
            var mf = Ink.Small(11f);
            float lineW = right - 60 - p.Measure(meta, mf) - 12;
            TextEnd(meta, mf, p.T.Hint, right, cy + 10, 2000);
            string now = PlanNow(s);
            if ((s.State == AgentState.Done || s.State == AgentState.Ended) && s.LastMessage.Length > 0)
                p.Text(s.LastMessage, Ink.Text(12f), p.T.Sub, 60, cy + 10, lineW, StringAlignment.Near);
            else if (now.Length > 0)
                p.Text(now, Ink.Text(12f), p.T.Sub, 60, cy + 10, lineW, StringAlignment.Near);
            else
                p.Text(AgentLine(s), Ink.Mono(11.5f), p.T.Sub, 60, cy + 10, lineW, StringAlignment.Near);
            if (s.Plan != null && s.Plan.Count > 0)
            {
                // Plan: segments, count, list toggle
                var bar = new RectangleF(60, cy + 24, right - 60 - 64, 4);
                DrawPlanBar(s, bar);
                Mark("plan", new RectangleF(50, cy + 16, right - 40, 20), 9);
                string toggle = "plan" + s.Id;
                // Bigger than the glyph: a 44 px-wide target
                var chip = new RectangleF(right - 72, cy + 12, 76, 28);
                AddHit(chip, toggle, delegate { TogglePlan(session.Id); });
                p.TextRight(PlanCount(s) + (planOpen == s.Id ? "  ▴" : "  ▾"), Ink.Semi(11f), Hover(toggle) ? p.T.Text : p.T.Sub, right, cy + 26);
                float pk = PlanK(s);
                if (pk > 0.001f)
                {
                    // Unrolls from the top, text fades with it
                    var clip = g.Save();
                    g.IntersectClip(new RectangleF(0, cy + 34, w, PlanListH(s) * pk + 4));
                    float keep = p.Alpha;
                    p.Alpha = keep * pk;
                    DrawPlanList(s, 60, cy + 38 - 8 * (1 - pk) * Moves, right - 60);
                    p.Alpha = keep;
                    g.Restore(clip);
                }
            }
            if (divider) g.DrawLine(p.P(p.T.Line, 1f), 60, y + rowH - 0.5f, right, y + rowH - 0.5f);
        }

        void DrawStateMark(AgentSession s, float cx, float cy)
        {
            switch (s.State)
            {
                case AgentState.Working: CalmSpinner(cx, cy, 8f, p.T.Text); break;
                case AgentState.Waiting: p.Icon(Ink.IcoTerminal, 14f, p.T.Text, cx, cy); break;
                case AgentState.Done:
                    p.Circle(cx, cy, 10, p.T.Text);
                    if (s.Failed) p.Cross(cx, cy, 9, p.T.Bg);
                    else p.Check(cx, cy, 10, p.T.Bg, 1);
                    break;
                case AgentState.Ready: g.DrawEllipse(p.P(s.Dormant ? p.T.Faint : p.T.Sub, 1.6f), cx - 8, cy - 8, 16, 16); break;
                default: g.DrawLine(p.P(p.T.Faint, 2f), cx - 6, cy, cx + 6, cy); break;
            }
        }

        static string StateWord(AgentSession s)
        {
            // Restored or found at start: no hook yet
            if (s.Dormant && s.State == AgentState.Ready) return Lang.T("diam");
            switch (s.State)
            {
                case AgentState.Working: return Lang.T("bekerja · ") + Duration(DateTime.UtcNow - (s.TurnStartedUtc > DateTime.MinValue ? s.TurnStartedUtc : s.StartedUtc));
                case AgentState.Waiting: return Lang.T("menunggu izin");
                case AgentState.Done: return Lang.T("selesai · ") + Fmt.Ago(s.LastUtc);
                case AgentState.Ready: return Lang.T("siap");
            }
            return Lang.T("ditutup · ") + Fmt.Ago(s.LastUtc);
        }

        // Kulia

        void DrawTasksPage(float w, float h, DateTime now)
        {
            var state = TaskState();
            if (state == DataState.Off)
            {
                NothingConnected(w, "linkTasks", true);
                return;
            }
            if (state == DataState.Failed)
            {
                float ry = Empty(w, Ink.IcoCalendar, Lang.T("Tugas gagal dimuat"), taskNote, true, 252, SegHead);
                Button(new RectangleF(w / 2 - 60, ry, 120, 34), "retry", Lang.T("Coba lagi"), false, delegate { RefreshAll(1); });
                return;
            }
            if (state == DataState.Loading)
            {
                float cy = (SegHead + TasksHeight()) / 2;
                // Spinner and line centred as one
                string loading = OnlyKuliaTasks ? Lang.T("Memuat tugas dari Kulia…") : Lang.T("Memuat tugas…");
                float lx = w / 2 - (InkEnd(loading, Ink.Text(13f)) + 22.9f) / 2;
                Spinner(lx + 7, cy, 7f, p.T.Sub);
                p.Text(loading, Ink.Text(13f), p.T.Sub, lx + 24, cy, w - lx - 40, StringAlignment.Near);
                return;
            }
            if (state == DataState.Empty)
            {
                float ty = Empty(w, Ink.IcoCalendar, Lang.T("Tidak ada tugas aktif"), taskNote ?? (OnlyKuliaTasks ? Lang.T("Diperbarui tiap 10 menit") : Lang.T("Diperbarui tiap 15 menit")), true, 252, SegHead);
                Button(new RectangleF(w / 2 - 70, ty, 140, 34), "taskRefresh", Lang.T("Perbarui"), false, delegate { RefreshTasks(true); });
                return;
            }
            // Partial failure: one quiet line below
            float foot = TaskFoot();
            if (foot > 0) TextLead(taskNote, Ink.Small(11f), p.T.Sub, PageText, h - 18, w - 2 * PageText);

            const float rowH = 54;
            var area = new RectangleF(10, PanelTop, w - 20, h - PanelTop - 10 - foot);
            var st = g.Save();
            g.IntersectClip(area);
            float drop = ListDrop(PageClass, tasks.Count * rowH + foot - 4, TasksHeight(), SegHead);
            var nowUtc = DateTime.UtcNow;
            for (int i = 0; i < tasks.Count; i++)
            {
                var t = tasks[i];
                float y = area.Y + drop + i * rowH - taskScroll.Value + CollapseAt("task", i);
                if (y + rowH < area.Top || y > area.Bottom) continue;
                var row = new RectangleF(PageEdge, y + 2, w - 2 * PageEdge, rowH - 4);
                string rowId = "task" + t.Id, doneId = "taskDone" + t.Id;
                float rowK = Math.Max(HoverK(rowId), HoverK(doneId));
                if (rowK > 0) p.FillRound(row, 14, Ink.A(p.T.Fill, rowK));
                float cy = row.Y + row.Height / 2;
                var local = t.DeadlineUtc.ToLocalTime();
                p.TextCenter(local.Day.ToString(), Ink.Display(17f), p.T.Text, PageText + 10, cy - 8);
                p.TextCenter(local.ToString("MMM", Fmt.Id), Ink.Small(10.5f), p.T.Sub, PageText + 10, cy + 10);
                float tx = 60, right = row.Right - 16;
                var left = t.DeadlineUtc - nowUtc;
                string when = Relative(t, nowUtc);
                bool urgent = left.TotalHours < 24;
                var wf = Ink.Semi(11.5f);
                float ww = p.Measure(when, wf) + (urgent ? 18 : 0);
                var btn = new RectangleF(right - 116, cy - 15, 116, 30);
                // Read-only sources keep the date
                float k = t.ReadOnly ? 0 : rowK, a0 = p.Alpha;
                if (k < 1)
                {
                    p.Alpha = a0 * (1 - k);
                    if (urgent)
                    {
                        // Inverted label: due within a day
                        var pill = new RectangleF(right - ww, cy - 11, ww, 22);
                        p.FillRound(pill, 11, p.T.Text);
                        p.TextCenter(when, wf, p.T.Bg, pill.X + pill.Width / 2, cy);
                    }
                    else TextEnd(when, wf, p.T.Sub, right, cy, 2000);
                }
                if (k > 0)
                {
                    p.Alpha = a0 * k;
                    var b2 = new RectangleF(btn.X + 4 * (1 - k) * Moves, btn.Y, btn.Width, btn.Height);
                    if (HoverK(doneId) > 0) p.FillRound(b2, 10, Ink.A(p.T.FillHover, HoverK(doneId)));
                    p.StrokeRound(b2, 10, p.T.Sub, 1.2f);
                    p.TextCenter(Lang.T("Tandai selesai"), Ink.Semi(12f), p.T.Text, b2.X + b2.Width / 2, cy);
                }
                p.Alpha = a0;
                ww = Ease.Lerp(ww, 116, k);
                string course = t.Course + (t.Kind == "ujian" ? Lang.T(" · ujian") : "") + (t.Status == "proses" ? Lang.T(" · dikerjakan") : "");
                string from = SourceHub.TaskLabel(t.Source);
                if (from.Length > 0 && from != t.Course) course = course.Length > 0 ? from + " · " + course : from;
                p.Text(course, Ink.Small(11f), p.T.Sub, tx, cy - 10, right - ww - tx - 12, StringAlignment.Near);
                p.Text(t.Title, Ink.Semi(13f), p.T.Text, tx, cy + 9, right - ww - tx - 12, StringAlignment.Near);
                string url = t.Url;
                AddHit(row, rowId, delegate { OpenUrl(url); });
                var task = t;
                int at = i;
                if (!t.ReadOnly) AddHit(btn, doneId, delegate { Collapse("task", at, rowH); MarkDoneLater(task); });
            }
            g.Restore(st);
        }

        static string Relative(DateTime dueUtc, DateTime nowUtc)
        {
            var left = dueUtc - nowUtc;
            var local = dueUtc.ToLocalTime();
            if (left.TotalMinutes < 0) return Lang.F("lewat {0}", Fmt.AgoShort(dueUtc));
            if (left.TotalMinutes < 60) return (int)Math.Max(1, left.TotalMinutes) + Lang.T(" menit lagi");
            if (left.TotalHours < 12) return (int)left.TotalHours + Lang.T(" jam lagi");
            var today = DateTime.Now.Date;
            if (local.Date == today) return Lang.T("hari ini ") + Fmt.Hm(local);
            if (local.Date == today.AddDays(1)) return Lang.T("besok ") + Fmt.Hm(local);
            if ((local.Date - today).TotalDays < 7) return local.ToString("ddd", Fmt.Id) + " " + Fmt.Hm(local);
            return local.ToString("d MMM", Fmt.Id);
        }

        // Messages

        void DrawMessagesPage(float w, float h)
        {
            if (!NotifOn)
            {
                float oy = Empty(w, Ink.IcoBell, Lang.T("Notifikasi pesan dimatikan"), Lang.T("Pesan baru tidak tampil di sini"));
                Button(new RectangleF(w / 2 - 70, oy, 140, 34), "notifOn", Lang.T("Nyalakan"), true, delegate { SetFlag("notif", true); });
                return;
            }
            if (toastAccess != Windows.UI.Notifications.Management.UserNotificationListenerAccessStatus.Allowed)
            {
                float ny = Empty(w, Ink.IcoLock, Lang.T("Akses notifikasi ditolak"), Lang.T("Pengaturan Windows > Privasi > Notifikasi"));
                Button(new RectangleF(w / 2 - 80, ny, 160, 34), "notifPerm", Lang.T("Buka pengaturan"), false, delegate
                {
                    try { ShellApp.Open("ms-settings:privacy-notifications"); } catch (Exception ex) { Log.Write("settings: " + ex.Message); }
                });
                return;
            }
            if (notifs.Count == 0)
            {
                Empty(w, Ink.IcoBell, Lang.T("Belum ada pesan"), Lang.T("WhatsApp, Telegram, Discord, Teams, email"), false, MessagesHeight());
                return;
            }
            const float rowH = 50;
            var shown = ShownNotifs();
            float chips = DrawNotifChips(w);
            var area = new RectangleF(10, PanelTop + chips, w - 20, h - PanelTop - 10 - chips);
            var st = g.Save();
            g.IntersectClip(area);
            float drop = ListDrop(PageMessages, chips + shown.Count * rowH - 4, MessagesHeight());
            for (int i = 0; i < shown.Count; i++)
            {
                var item = shown[i];
                float y = area.Y + drop + i * rowH - notifScroll.Value + CollapseAt("notif", i);
                if (y + rowH < area.Top || y > area.Bottom) continue;
                var row = new RectangleF(PageEdge, y + 2, w - 2 * PageEdge, rowH - 4);
                string id = "notif" + item.Id, del = "notifDel" + item.Id;
                float rowK = Math.Max(HoverK(id), HoverK(del));
                if (rowK > 0) p.FillRound(row, 14, Ink.A(p.T.Fill, rowK));
                float cy = row.Y + row.Height / 2;
                DrawAppBadge(item, new RectangleF(row.X + 16, cy - 16, 32, 32));
                float tx = row.X + 58, right = row.Right - 16;
                string ago = Fmt.Ago(item.Time);
                p.Text(NotifTitle(item), Ink.Semi(12.5f), p.T.Text, tx, cy - 9, right - tx - Math.Max(40, p.Measure(ago, Ink.Small(11f)) + 10), StringAlignment.Near);
                p.Text(NotifBody(item), Ink.Text(11.5f), p.T.Sub, tx, cy + 9, row.Right - tx - 38, StringAlignment.Near);
                var x = new RectangleF(row.Right - 37, cy - 14, 28, 28);
                // Time hands over to the close button
                if (rowK < 1) TextEnd(ago, Ink.Small(11f), Ink.A(p.T.Sub, 1 - rowK), right, cy - 9 - 4 * rowK * Moves, 2000);
                if (rowK > 0)
                {
                    float xc = x.X + 14 + 4 * (1 - rowK) * Moves;
                    p.Circle(xc, x.Y + 14, 12, Ink.A(Ink.Mix(p.T.Fill, p.T.FillHover, HoverK(del)), rowK));
                    p.Cross(xc, x.Y + 14, 10, Ink.A(p.T.Sub, rowK));
                }
                var open = item;
                AddHit(row, id, delegate { OpenSender(open); });
                // Added last: wins over the row
                var victim = item;
                int at = i;
                var gone = CanvasRect(row);
                AddHit(x, del, delegate { Vanish(new[] { gone }, false); Collapse("notif", at, rowH); RemoveNotifsLater(new List<NotifItem> { victim }, Lang.T("Pesan dihapus")); });
            }
            g.Restore(st);
        }
    }
}
