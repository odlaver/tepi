using System;
using System.Drawing;

namespace Tepi
{
    // Agent pill: steady width, calm text
    partial class Island
    {
        sealed class AgentFace
        {
            public AgentSession Session;
            public string Project = "", Kind = "", Line = "", Count = "";
            public bool Step, Waiting;
            public int More;

            public bool Same(AgentFace o)
            {
                return Session == o.Session && Project == o.Project && Kind == o.Kind && Line == o.Line && Count == o.Count && Step == o.Step && Waiting == o.Waiting && More == o.More;
            }
        }

        const double AgentTextGap = 1.5, AgentShrinkAfter = 10;
        AgentFace agentFace;
        DateTime agentFaceUtc;
        float agentHeld, agentTextW, agentTextCy;
        bool agentPending;
        int agentDrawnMarks;

        void ResetAgentPill()
        {
            agentFace = null;
            agentHeld = 0;
        }

        double AgentQuiet { get { return (DateTime.UtcNow - agentFaceUtc).TotalSeconds; } }

        // Shown text: newest wins, spaced out
        AgentFace AgentFaceNow()
        {
            var s = BusySession();
            if (s == null) { ResetAgentPill(); return null; }
            string step = PlanNow(s);
            var f = new AgentFace
            {
                Session = s, Project = s.Project, Kind = AgentKind(s), Step = step.Length > 0, Line = step.Length > 0 ? step : AgentLine(s),
                Count = PlanCount(s), Waiting = s.State == AgentState.Waiting, More = BusyCount() - 1
            };
            agentPending = false;
            // Permission waits and finished sessions: at once
            var old = agentFace;
            bool now = old == null || (old.Session.State != AgentState.Working && old.Session.State != AgentState.Waiting) ||
                       (f.Waiting != old.Waiting && (f.Waiting || s == old.Session));
            if (now || !f.Same(old))
            {
                if (now || AgentQuiet >= AgentTextGap) { agentFace = f; agentFaceUtc = DateTime.UtcNow; }
                else agentPending = true;
            }
            return agentFace;
        }

        static string AgentLine(AgentSession s)
        {
            if (s.State == AgentState.Waiting) return s.Activity.Length > 0 ? s.Activity : Lang.T("Menunggu izin");
            if (s.Tool.Length == 0) return s.Activity;
            string label = AgentHub.ToolLabel(s.Tool);
            return s.Activity.Length > 0 ? label + " " + s.Activity : label;
        }

        float AgentNeed(AgentFace f)
        {
            // Slack: grid-fit text runs slightly wider
            float a = p.Measure(f.Project, Ink.Semi(13f)), b = Math.Min(230, p.Measure(f.Line, f.Step ? Ink.Text(12f) : Ink.Mono(12f)) + 8);
            float c = f.Count.Length > 0 ? p.Measure(f.Count, Ink.Semi(11.5f)) + 10 : 0;
            float k = p.Measure(f.Kind, Ink.Small(11f)) + 8;
            return Clamp(40 + a + 10 + k + b + c + 18 + (f.More > 0 ? 26 : 0), 180, 520);
        }

        // Grows at once, shrinks after quiet
        float AgentWidth()
        {
            var f = AgentFaceNow();
            if (f == null || p.G == null) return 200;
            float need = AgentNeed(f);
            if (need >= agentHeld || AgentQuiet >= AgentShrinkAfter) agentHeld = need;
            return agentHeld;
        }

        void DrawAgent(float w, float h)
        {
            var f = AgentFaceNow();
            if (f == null) return;
            var s = f.Session;
            float cy = h / 2;
            if (f.Waiting) p.Icon(Ink.IcoTerminal, 13f, p.T.Text, 20, cy);
            else LiveRect(new RectangleF(11, cy - 9, 18, 18), SpinFps, t => p.Orbit(20, cy, 7.5f, orbitPhase, p.T.Text));
            agentTextW = w;
            agentTextCy = cy;
            // Text redraws alone while width holds
            LiveRect(new RectangleF(38, cy - 11, w - 50, 22), AgentTextLive);
            // Edge light already traces the plan
            if (s.Plan != null && s.Plan.Count > 0 && !EdgeOn) DrawPlanBar(s, new RectangleF(h / 2, h - 3.4f, w - h, 2f));
            agentDrawnMarks = AgentMarks(s);
            AddHit(new RectangleF(0, 0, w, h), "agentView", delegate { if (agentFace != null) ShowAgent(agentFace.Session); });
        }

        // Seconds until text or width is due
        double AgentTextLive(DateTime t)
        {
            var f = AgentFaceNow();
            if (f == null) return 0;
            DrawAgentText(f);
            if (current == View.Agent && !OnSide && Lifted(ViewSize(current)).Width != sw.Target) { Post(Kick); return 0; }
            if (agentPending) return Math.Max(0.05, AgentTextGap - AgentQuiet);
            return agentHeld > AgentNeed(f) + 0.5f ? Math.Max(0.05, AgentShrinkAfter - AgentQuiet) : 0;
        }

        void DrawAgentText(AgentFace f)
        {
            float x = 40, right = agentTextW - 18, cy = agentTextCy;
            var semi = Ink.Semi(13f);
            p.Text(f.Project, semi, p.T.Text, x, cy, 160, StringAlignment.Near);
            x += Math.Min(160, p.Measure(f.Project, semi)) + 8;
            // Which agent is busy
            p.Text(f.Kind, Ink.Small(11f), p.T.Sub, x, cy, 90, StringAlignment.Near);
            x += Math.Min(90, p.Measure(f.Kind, Ink.Small(11f))) + 10;
            if (f.More > 0) { p.TextRight("+" + f.More, Ink.Small(11.5f), p.T.Sub, right, cy); right -= 26; }
            // Plan step count
            if (f.Count.Length > 0) { p.TextRight(f.Count, Ink.Semi(11.5f), p.T.Text, right, cy); right -= p.Measure(f.Count, Ink.Semi(11.5f)) + 10; }
            p.Text(f.Line, f.Step ? Ink.Text(12f) : Ink.Mono(12f), p.T.Sub, x, cy, right - x, StringAlignment.Near);
        }

        // Pill parts outside the text area
        int AgentMarks(AgentSession s)
        {
            int k = s.State == AgentState.Waiting ? 1 : 2;
            if (s.Plan != null) foreach (var st in s.Plan) k = k * 31 + st.Status;
            if (EdgeOn) k = k * 31 + (int)(EdgeFraction(DateTime.UtcNow) * 1000);
            return k;
        }

        // Agent news: text area only when possible
        void AgentKick()
        {
            if (current == View.Agent && !OnSide && liveReady && !frameDirty && !Moving(DateTime.UtcNow) && DesiredView() == View.Agent)
            {
                var f = AgentFaceNow();
                if (f != null && AgentMarks(f.Session) == agentDrawnMarks && Lifted(ViewSize(current)) == new SizeF(sw.Target, sh.Target) && LiveWake(AgentTextLive)) return;
            }
            Kick();
        }
    }
}
