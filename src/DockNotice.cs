using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    partial class Island
    {
        // Toast cards above the Dock
        sealed partial class DockWindow
        {
            // Waiting line, at most NotesMax
            readonly List<DockNote> notesWaiting = new List<DockNote>();
            const int NotesMax = 4;

            public void Notice(DockNote n)
            {
                if (closing || n == null) return;
                var showing = card != null && card.Kind == DockCard.NoteKind ? card.Note : null;
                if (showing != null && !showing.Handled && showing.Keeps && !(n.Keeps && n.Priority > showing.Priority))
                {
                    // Unanswered reminder: others queue behind
                    n.Held = true;
                    Wait(n);
                    return;
                }
                if (showing != null && !showing.Handled && n.Priority < showing.Priority) return;
                if (!shown || sheet != null || MenuGuard.Showing || (card != null && card.Kind != DockCard.NoteKind)) { Wait(n); return; }
                ShowNote(n);
            }

            // Full: drop the least important, oldest first
            void Wait(DockNote n)
            {
                notesWaiting.RemoveAll(w => w == n || (w.Title == n.Title && w.Detail == n.Detail && w.Glyph == n.Glyph));
                notesWaiting.Add(n);
                while (notesWaiting.Count > NotesMax)
                {
                    int drop = 0;
                    for (int i = 1; i < notesWaiting.Count; i++)
                        if (Rank(notesWaiting[i]) < Rank(notesWaiting[drop])) drop = i;
                    notesWaiting.RemoveAt(drop);
                }
            }

            static int Rank(DockNote n) { return (n.Keeps ? 100 : 0) + n.Priority; }
            static int Order(DockNote n) { return n.Priority * 2 + (n.Keeps ? 1 : 0); }

            void ShowNote(DockNote n)
            {
                // A pushed-out reminder waits its turn
                var was = card != null && card.Kind == DockCard.NoteKind ? card.Note : null;
                if (was != null && was != n && was.Keeps && !was.Handled) Wait(was);
                if (card == null) card = new DockCard(isle, this, DockCard.NoteKind);
                int top, cx;
                if (Vertical)
                {
                    top = mon.Bottom - (int)(12 * scale);
                    cx = mon.Left + mon.Width / 2;
                }
                else
                {
                    top = BarTopShownScreen();
                    var c = ToScreen(centerPill);
                    cx = centerPill.IsEmpty ? area.Left + area.Width / 2 : c.X + c.Width / 2;
                }
                card.ShowNote(n, new Rectangle(cx, top, 0, 0), mon, top, scale);
                card.ShareGuard();
            }

            // Sharing or glass changed
            public void NoteShare()
            {
                if (card != null && card.Kind == DockCard.NoteKind) card.ShareGuard();
            }

            // Each second: waiting note's turn
            void NoteTick()
            {
                if (notesWaiting.Count == 0 || Busy) return;
                while (notesWaiting.Count > 0)
                {
                    // Priority, then reminders, then arrival
                    int pick = 0;
                    for (int i = 1; i < notesWaiting.Count; i++)
                        if (Order(notesWaiting[i]) > Order(notesWaiting[pick])) pick = i;
                    var n = notesWaiting[pick];
                    notesWaiting.RemoveAt(pick);
                    // Held or answer-wanting: full time again
                    if (n.Keeps || n.Held) n.Due = DateTime.UtcNow.AddSeconds(n.Span);
                    else if (n.Expired) continue;
                    n.Held = false;
                    ShowNote(n);
                    return;
                }
            }

            // Closed before its time: back in line
            void KeepNote(DockCard c)
            {
                var n = c.Note;
                if (c.Kind != DockCard.NoteKind || n == null || n.Handled || closing) return;
                if (n.Expired && !n.Keeps) return;
                Wait(n);
            }
        }

        sealed partial class DockCard
        {
            public DockNote Note;
            const float NoteW = 340, NoteWAsk = 420, NoteH = 64;

            public void ShowNote(DockNote n, Rectangle at, Rectangle monitor, int top, float sc)
            {
                if (!IsHandleCreated) CreateHandle();
                Note = n;
                anchor = at;
                mon = monitor;
                barTop = top;
                scale = sc;
                hot = null;
                press = null;
                Arrange();
                if (!Visible) Appear();
                ArmNote();
            }

            int NoteLeftMs() { return Note == null ? 300 : (int)Math.Max(300, (Note.Due - DateTime.UtcNow).TotalMilliseconds); }

            void ArmNote()
            {
                closeSoon.Stop();
                closeSoon.Interval = NoteLeftMs();
                if (!over) closeSoon.Start();
            }

            // Pointer left: remaining time, min 1.5 s
            int NoteLeaveMs() { return Math.Max(1500, NoteLeftMs()); }

            void DrawNote()
            {
                var n = Note;
                if (n == null) return;
                float w = cw / scale, h = ch / scale, cy = h / 2;
                hits.Add(new KeyValuePair<RectangleF, string>(new RectangleF(0, 0, w, h), "note"));
                if (hot == "note" && n.Click != null) p.FillRound(new RectangleF(4, 4, w - 8, h - 8), 12, press == "note" ? p.T.FillPressed : p.T.FillHover);
                // Meaning in colour, like island toasts
                Color tint = n.Kind == 1 ? p.T.Positive : n.Kind == 2 ? p.T.Warning : n.Kind == 3 ? p.T.Negative : Color.Empty;
                float lx = Pad + 20;
                p.Circle(lx, cy, 17, tint.IsEmpty ? p.T.Fill : Ink.A(tint, 0.2f));
                if (n.Glyph != '\0') p.Icon(n.Glyph, 14f, tint.IsEmpty ? p.T.Text : tint, lx, cy);
                float right = w - Pad - 4;
                if (n.Asks)
                {
                    var f = Ink.Semi(12.5f);
                    for (int i = n.Labels.Length - 1; i >= 0; i--)
                    {
                        float bw = p.Measure(n.Labels[i], f) + 28;
                        var r = new RectangleF(right - bw, cy - 15, bw, 30);
                        string id = "b" + i;
                        hits.Add(new KeyValuePair<RectangleF, string>(r, id));
                        bool primary = i == n.Labels.Length - 1;
                        Color bg = primary ? p.T.Accent : p.T.Fill;
                        if (press == id) bg = Ink.Mix(bg, p.T.Text, 0.18f);
                        else if (hot == id) bg = Ink.Mix(bg, p.T.Text, 0.08f);
                        p.FillRound(r, 15, bg);
                        p.TextCenter(n.Labels[i], f, primary ? p.T.OnAccent : p.T.Text, r.X + bw / 2, cy);
                        right = r.X - 8;
                    }
                }
                float tx = lx + 29, room = Math.Max(20, right - 6 - tx);
                if (n.Detail.Length == 0) p.Text(n.Title, Ink.Semi(13.5f), p.T.Text, tx, cy, room, StringAlignment.Near);
                else
                {
                    p.Text(n.Title, Ink.Semi(13.5f), p.T.Text, tx, cy - 9, room, StringAlignment.Near);
                    p.Text(n.Detail, Ink.Text(12.5f), p.T.Sub, tx, cy + 10, room, StringAlignment.Near);
                }
            }

            void NoteUp(string id, MouseButtons b)
            {
                var n = Note;
                if (n == null || b != MouseButtons.Left) { Render(); return; }
                // Only buttons answer a question
                if (id == "note" && n.Asks) { Render(); return; }
                Action run = null;
                int i;
                if (id == "note") run = n.Click;
                else if (id.Length > 1 && id[0] == 'b' && int.TryParse(id.Substring(1), out i) && n.Acts != null && i < n.Acts.Length) run = n.Acts[i];
                n.Handled = true;
                if (run != null)
                {
                    try { run(); }
                    catch (Exception ex) { Log.Write("dock note: " + ex.Message); }
                }
                dock.CardDone(this);
            }

            // Answered or timed out: its sound stops
            void NoteClosed()
            {
                var n = Note;
                if (n == null || n.Gone == null || !(n.Handled || n.Expired)) return;
                var gone = n.Gone;
                n.Gone = null;
                try { gone(); }
                catch (Exception ex) { Log.Write("dock note: " + ex.Message); }
            }
        }
    }
}
