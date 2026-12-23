using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    // The one button a step may carry
    enum TurTombol { None, Open, Try, SetUp }

    // One step as plain values
    sealed class TurIsi
    {
        // Names the sample data
        public string Id = "";
        // "Card:Approve", "Panel:shelf", "Row:dock|Ukuran ikon"; empty: card only
        public string Stage = "", Ring = "";
        public string Title = "", Body = "";
        // Small line above the title
        public string Chapter = "";
        public int At { get; set; }
        public int Of { get; set; }
        public TurTombol Act { get; set; }
        // Behind "Atur", once the card closed
        public Action Do { get; set; }
        // Why its feature is off, else null
        public string Off { get; set; }
        // Off by a switch, shown as if on
        public bool Lent { get; set; }
        // Other words for Lanjut and Tutup
        public string Next { get; set; }
        public string Close { get; set; }

        // From the script's "Coba" column
        public static TurTombol ActFor(string coba)
        {
            string s = coba ?? "";
            if (s.IndexOf("Bukakan", StringComparison.Ordinal) >= 0) return TurTombol.Open;
            if (s.IndexOf("ombol Coba ini", StringComparison.Ordinal) >= 0) return TurTombol.Try;
            return s.IndexOf("ombol Atur", StringComparison.Ordinal) >= 0 ? TurTombol.SetUp : TurTombol.None;
        }
    }

    // What the player reports back
    sealed class TurKabar
    {
        // Index of the step now shown
        public Action<int> Next { get; set; }
        public Action<int> Back { get; set; }
        // Last index; true when it ran out
        public Action<int, bool> Closed;
        // Index at the end, Tepi quitting included
        public Action<int> Left { get; set; }
        // After the last step: true goes on
        public Func<bool> More { get; set; }
        // Ended by "Atur"
        public bool SetUp { get; set; }
    }

    // Plays steps handed in by name
    partial class Island
    {
        sealed class TurMain { public TurKabar On; public bool Solo; }

        TurMain turPlay;
        // As seated now, stand-ins included
        TurStep turStep;
        int turSeat;
        bool turScript, turForeign;
        IdleScreen turCalm;
        ContextMenuStrip turMenu;

        public bool Playing { get { return turPlay != null; } }

        public int PlayingAt { get { return turPlay != null ? turAt : -1; } }

        // One step alone, only Tutup
        public void PlayStep(TurIsi step, Action closed)
        {
            Play(new[] { step }, 0, new TurKabar { Closed = delegate { if (closed != null) closed(); } }, true, false);
        }

        // quiet: never takes the focus
        public void PlaySteps(IList<TurIsi> steps, int from, TurKabar on, bool quiet) { Play(steps, from, on ?? new TurKabar(), false, quiet); }

        public void StopPlay() { if (turPlay != null) EndPlay(false); }

        void Play(IList<TurIsi> steps, int from, TurKabar on, bool solo, bool quiet)
        {
            if (steps == null || steps.Count == 0) return;
            Lang.LoadTur();
            Lang.LoadPanggung();
            CloseTour();
            turPlay = new TurMain { On = on, Solo = solo };
            SaveForTour();
            PlayList(steps, from);
            stage = new Stage();
            stage.Kind = SeatStep(turSteps[turAt]).Kind;
            RaiseStage(true, quiet);
        }

        void PlayList(IList<TurIsi> steps, int from)
        {
            turSteps = new List<TurStep>();
            foreach (var s in steps) turSteps.Add(new TurStep { Isi = s, Id = s.Id ?? "", Title = s.Title ?? "", Body = s.Body ?? "" });
            turAt = Math.Max(0, Math.Min(turSteps.Count - 1, from));
        }

        // Other steps, same stage and card
        void PlayOn(IList<TurIsi> steps, int from)
        {
            UnhideForNext();
            TurLeave();
            PlayList(steps, from);
            EnterStep();
        }

        void EndPlay(bool ranOut)
        {
            var play = turPlay;
            int at = turAt;
            turPlay = null;
            if (play.On.Left != null) play.On.Left(at);
            EndStage();
            CloseRowWin(true);
            turStep = null;
            if (play.On.Closed != null) play.On.Closed(at, ranOut);
        }

        bool PlayedOut()
        {
            if (turPlay == null) return false;
            if (turPlay.On.More == null || !turPlay.On.More()) EndPlay(true);
            return true;
        }

        void PlayMoved(bool on)
        {
            if (turPlay == null) return;
            var tell = on ? turPlay.On.Next : turPlay.On.Back;
            if (tell != null) tell(turAt);
        }

        // "Atur": ends here, then the setting
        void TourSetUp()
        {
            if (turPlay == null || stage == null) return;
            var go = OpenPart(turStep.Need) ?? turStep.Isi.Do;
            turPlay.On.SetUp = true;
            // Its row is already on screen
            if (turStep.Kind == TurKind.Row) KeepRowWin();
            EndPlay(false);
            if (go != null) go();
        }

        // Reading a step's stage text

        static string RingId(string name)
        {
            switch (name ?? "")
            {
                case "":
                case "-": return null;
                case "tile:dnd": return "tileQuiet";
                case "tile:awake": return "tileAwake";
                case "tiles": return "tile*";
                case "slider:volume": return "ctlVol";
            }
            return name.Substring(name.IndexOf(':') + 1);
        }

        // Null when the text names nothing
        static TurStep ReadStep(TurIsi isi, string text)
        {
            var s = new TurStep { Isi = isi, Id = isi.Id ?? "", Title = isi.Title ?? "", Body = isi.Body ?? "", Ring = RingId(isi.Ring) };
            text = (text ?? "").Trim();
            int cut = text.IndexOf(';');
            if (cut >= 0)
            {
                string rest = text.Substring(cut + 1);
                int at = rest.IndexOf("Row:", StringComparison.Ordinal);
                if (at < 0) at = rest.IndexOf("Sketch:", StringComparison.Ordinal);
                if (at >= 0) s.Alt = rest.Substring(at).Trim();
                text = text.Substring(0, cut).Trim();
            }
            bool row = text.StartsWith("Row:", StringComparison.Ordinal);
            cut = row ? -1 : text.IndexOf('+');
            if (cut >= 0)
            {
                s.With = text.Substring(cut + 1).Trim();
                text = text.Substring(0, cut).Trim();
            }
            cut = text.IndexOf(':');
            string kind = cut < 0 ? text : text.Substring(0, cut);
            if (cut >= 0) s.Arg = text.Substring(cut + 1).Trim();
            switch (kind)
            {
                case "": s.Ring = null; return s;
                case "BarKiri": s.Kind = TurKind.BarLeft; return s;
                case "BarKanan": s.Kind = TurKind.BarRight; return s;
                case "Card": s.Kind = TurKind.Card; return Enum.TryParse(s.Arg, out s.View) ? s : null;
                case "Sketch": s.Kind = TurKind.Sketch; return HasSketch(s.Arg) ? s : null;
                case "Row": s.Kind = TurKind.Row; return s.Arg.IndexOf('|') > 0 ? s : null;
                case "Window": s.Kind = TurKind.Window; return s.Arg == "santai" || s.Arg == "lirik" ? s : null;
                case "Sheet": s.Kind = TurKind.Sheet; return Array.IndexOf(TurSheets, s.Arg) >= 0 ? s : null;
                case "Panel":
                    var part = s.Arg.Split('/');
                    s.Kind = TurKind.Panel;
                    s.Page = part[0] == "voice" ? PageVoice : Array.IndexOf(PageIds, part[0]);
                    s.Seg = part.Length > 1 && (part[1] == "Jadwal" || part[1] == "Clipboard") ? 1 : 0;
                    return s.Page >= 0 ? s : null;
            }
            return Array.IndexOf(TurPlain, kind) >= 0 && Enum.TryParse(kind, out s.Kind) ? s : null;
        }

        static readonly string[] TurPlain = { "Rest", "Open", "Tabs", "Song", "Message", "Shelf", "Convert", "Hide", "Menu", "Mini", "Prompter", "DockBar", "DockOpen", "DockFirst", "DockWidgets" };
        static readonly string[] TurSheets = { "start", "spot", "quick", "cal" };

        // Where a step can sit

        // Parts switched on, as bits
        int SeatNow()
        {
            return (islandOff ? 1 : 0) | (dockWin != null ? 2 : 0) | (topBar != null ? 4 : 0)
                | (dockWin != null && dockWin.TourReplaces ? 8 : 0) | (dockWin != null && dockWin.TourHasWidgets ? 16 : 0);
        }

        bool PartOff(TurStep s)
        {
            switch (s.Kind)
            {
                case TurKind.DockBar: return dockWin == null || (s.Ring == "chev" && !dockWin.TourArrow);
                case TurKind.DockOpen:
                case TurKind.DockFirst: return dockWin == null;
                case TurKind.DockWidgets: return dockWin == null || !dockWin.TourHasWidgets;
                case TurKind.Sheet: return dockWin == null || (s.Arg == "start" && !dockWin.TourReplaces);
                case TurKind.BarLeft:
                case TurKind.BarRight: return topBar == null;
                case TurKind.Row:
                case TurKind.Sketch: return false;
                case TurKind.Window: return s.Arg == "lirik" && islandOff;
            }
            return islandOff && s.Isi.Stage.Length > 0;
        }

        // Setting that brings the missing part
        string PartSwitch(TurStep s)
        {
            if (s.Kind == TurKind.BarLeft || s.Kind == TurKind.BarRight) return TopBarOn ? "dockbar.on" : "desk.bar";
            if (!AtDock(s)) return "island.on";
            if (dockWin == null) return "dockbar.on";
            return s.Kind == TurKind.DockWidgets || dockWin.TourReplaces ? "" : "dockbar.replace";
        }

        static string StandIn(TurStep s)
        {
            switch (s.Kind)
            {
                case TurKind.DockBar:
                case TurKind.DockOpen:
                case TurKind.DockFirst:
                case TurKind.DockWidgets: return "Sketch:dock";
                case TurKind.Sheet: return s.Arg == "start" ? "Sketch:start" : "Sketch:dock";
                case TurKind.BarLeft:
                case TurKind.BarRight: return "Sketch:bar";
            }
            return s.With == "Window:lirik" ? "Sketch:menu-lirik" : "Sketch:" + IslandSketch;
        }

        static bool AtDock(TurStep s)
        {
            switch (s.Kind)
            {
                case TurKind.DockBar:
                case TurKind.DockOpen:
                case TurKind.DockFirst:
                case TurKind.DockWidgets:
                case TurKind.Sheet: return true;
                case TurKind.Sketch: return Array.IndexOf(DockSketches, s.Arg) >= 0;
            }
            return false;
        }

        static readonly string[] DockSketches = { "dock", "menu-ikon", "grup", "tumpukan", "start", "daya" };

        // The step, or its stand-in
        TurStep SeatStep(TurStep raw)
        {
            turStep = raw;
            if (!raw.Named) return raw;
            turSeat = SeatNow();
            var step = ReadStep(raw.Isi, raw.Isi.Stage) ?? ReadStep(raw.Isi, "");
            bool arrow = step.Ring == "chev" && dockWin != null && dockWin.TourReplaces;
            // The top bar holds the tray
            if (arrow && topBar != null && topBar.StageArrow) step.Kind = TurKind.BarRight;
            if (PartOff(step))
            {
                var other = ReadStep(raw.Isi, step.Alt.Length > 0 ? step.Alt : StandIn(step)) ?? ReadStep(raw.Isi, "");
                other.Off = other.Kind == TurKind.Sketch && !arrow;
                if (other.Off) other.Need = PartSwitch(step);
                if (other.Arg == IslandSketch) other.Shown = step;
                step = other;
            }
            turForeign = step.Id == "musik-bahasa";
            stage.Dock = step.Kind == TurKind.Row || islandOff || (dockWin != null && AtDock(step));
            return turStep = step;
        }

        // A part came or went mid-step
        bool StageReseats()
        {
            if (!stage.Holding || turSeat == SeatNow()) return false;
            turSeat = SeatNow();
            BeginInvoke(new Action(delegate
            {
                if (turPlay == null || stage == null || !stage.Holding) return;
                TurLeave();
                EnterStep();
            }));
            return true;
        }

        // Setting up and clearing away

        void EnterNamed(TurStep step, Stage st)
        {
            st.Ring = step.Ring;
            st.Wheel = false;
            if (step.Kind != TurKind.Row) CloseRowWin(false);
            if (dockWin != null && AtDock(step))
            {
                if (!stageDock) { stageDock = true; dockWin.FollowHidden(); }
            }
            else DockLetGo();
            switch (step.Kind)
            {
                case TurKind.Rest: st.Wheel = step.Id == "island-volume"; break;
                case TurKind.Open:
                case TurKind.Tabs:
                case TurKind.Hide:
                case TurKind.Menu: st.Wheel = true; break;
                case TurKind.Mini:
                    miniPeek = false;
                    HoldMini(st);
                    break;
                case TurKind.Card:
                    st.View = step.View;
                    st.Still = true;
                    if (step.View != View.Approve) break;
                    st.Allow = new[] { "allow", "always", "deny", "term" };
                    st.Mock = StepTried;
                    break;
                case TurKind.Convert:
                    st.View = View.Convert;
                    st.Still = true;
                    if (step.Id == "berkas-teks") { st.Ring = "conv_ocr"; st.RingR = 0; }
                    break;
                case TurKind.Panel: EnterPage(step, st); break;
                case TurKind.Prompter:
                    st.View = View.Prompter;
                    st.Wheel = true;
                    st.Allow = new[] { "pPlay" };
                    turScript = true;
                    prompterText = Lang.T("Halo, ini contoh naskah. Naskah bergerak pelan supaya mudah dibaca.");
                    prompterWrapped = prompterHeld = false;
                    Rewind();
                    // No countdown for a sample
                    prompterGoUtc = DateTime.UtcNow;
                    prompterHalf = PrompterW / 2;
                    if (WantHalf > canvasHalf) CreateCanvas();
                    ApplyGlass();
                    break;
                case TurKind.BarLeft: st.Bar = -1; break;
                case TurKind.BarRight: st.Bar = 1; break;
            }
            turReading = turForeign;
            if (step.Shown != null) { EnterOff(step.Shown, st); return; }
            SampleFor(step, st);
        }

        // Island off: its view as picture
        void EnterOff(TurStep step, Stage st)
        {
            st.Still = true;
            switch (step.Kind)
            {
                case TurKind.Card: st.View = step.View; break;
                case TurKind.Convert: st.View = View.Convert; break;
                case TurKind.Mini: st.View = View.Mini; break;
                case TurKind.Message:
                    st.View = View.Notif;
                    st.Toast = SampleMessage();
                    break;
                case TurKind.Shelf:
                    st.View = View.ShelfDrop;
                    Sample(true, () => dropActive, v => dropActive = v);
                    break;
                case TurKind.Song:
                    SampleSongIfSilent();
                    st.View = View.Media;
                    break;
                case TurKind.Open:
                case TurKind.Tabs:
                case TurKind.Panel:
                    st.View = View.Panel;
                    st.Page = step.Page >= 0 ? step.Page : TourHomePage;
                    int shown = st.Page;
                    Sample(shown, () => page, v => page = v);
                    if (step.Page >= 0) EnterPage(step, st);
                    break;
            }
            SampleFor(step, st);
            var t = st.Toast;
            if (t != null) Sample(t, () => toast, v => toast = v);
        }

        void EnterPage(TurStep step, Stage st)
        {
            bool song = step.Page == PageMusic || step.Page == PageHome;
            // Real playback keeps moving
            st.Still = !(song && mediaInfo.Playing);
            if (step.Page == PageShelf || step.Page == PageClass) Sample(step.Seg, () => step.Page == PageClass ? classSeg : shelfSeg, v => { if (step.Page == PageClass) classSeg = v; else shelfSeg = v; });
            if (step.Page == PageShelf || step.Page == PageClass)
            {
                var at = new Spring(step.Seg, 1, 1, 0.01f);
                if (step.Page == PageClass) Sample(at, () => classSegX, v => classSegX = v);
                else Sample(at, () => shelfSegX, v => shelfSegX = v);
            }
            // A hidden tab shows for this step
            if (Array.IndexOf(tabs, step.Page) < 0)
            {
                var more = new List<int>(tabs) { step.Page };
                Sample(more.ToArray(), () => tabs, v => tabs = v);
            }
            if (step.Page == PageMusic)
            {
                turForce = step.Id == "musik-lirik" && !LyricsReady;
                SampleSongIfSilent();
                st.Still = false;
            }
            switch (st.Ring)
            {
                case "tile*": st.RingR = 18; break;
                case "tileQuiet":
                case "tileAwake": st.RingR = 16; break;
                case "fokus":
                    // Tabs answer the arrows, the rest rests
                    st.Page = -1;
                    st.Allow = new[] { "*" };
                    st.Mock = noAct;
                    st.Still = false;
                    break;
            }
        }

        // After the island took its shape
        void NamedShown(TurStep step, Stage st)
        {
            if (step.Kind == TurKind.Sheet) dockWin.StageOpen(step.Arg);
            else if (step.Kind == TurKind.Row) ShowRow(step);
            else if (step.Kind == TurKind.Menu && st.Ring == "screentext") ShowStageMenu();
            if (st.Bar != 0) topBar.StageLook();
            if (turForeign) { turLyricWin = true; SyncLyricWin(); }
        }

        void LeaveNamed(Stage st)
        {
            if (st.Kind == TurKind.Sheet && dockWin != null) dockWin.StageClose();
            if (st.Bar != 0)
            {
                st.Bar = 0;
                if (topBar != null) topBar.StageLook();
            }
            if (turScript) { turScript = false; StopPrompter(); }
            turReading = turForce = false;
            if (turCalm != null) { if (!turCalm.IsDisposed) turCalm.Close(); turCalm = null; }
            if (turMenu != null) { turMenu.Close(); turMenu.Dispose(); turMenu = null; }
        }

        // Mini out while the pointer rests there
        void HoldMini(Stage st)
        {
            st.View = MiniOn() ? View.Mini : View.Idle;
            if (miniPeek && !st.Done) BeginInvoke(new Action(StepTried));
        }

        // The user did what the step asks
        void StepTried()
        {
            if (turPlay == null || stage == null || !stage.Holding || stage.Done) return;
            StepDone();
        }

        // True when tried here
        bool TryNamed()
        {
            if (turStep.Kind == TurKind.Open || turStep.Kind == TurKind.Hide) return false;
            if (turStep.Kind == TurKind.Window)
            {
                if (turStep.Arg == "santai") { ShowIdleScreen(); turCalm = idleScreen; turCalm.Settle(); }
                else { turLyricWin = true; SyncLyricWin(); }
            }
            else if (turStep.With == "Window:lirik") { turLyricWin = true; SyncLyricWin(); Kick(); }
            else if (turStep.Id == "suara-suruh") OpenSuruh();
            StepTried();
            return true;
        }

        // Island menu, copied without its actions
        void ShowStageMenu()
        {
            var m = turMenu = new ContextMenuStrip { ShowCheckMargin = true, ShowImageMargin = false, AutoClose = false };
            string want = Lang.T("Salin teks dari layar");
            ToolStripItem lit = null;
            foreach (ToolStripItem it in menu.Items)
            {
                if (it is ToolStripSeparator) { m.Items.Add(new ToolStripSeparator()); continue; }
                var real = it as ToolStripMenuItem;
                if (real == null || !real.Available && real.Text.Length == 0) continue;
                var copy = new ToolStripMenuItem(real.Text) { Enabled = real.Enabled, ShortcutKeyDisplayString = real.ShortcutKeyDisplayString };
                m.Items.Add(copy);
                if (real.Text == want) lit = copy;
            }
            MenuLook.Apply(m);
            var isle = IslandTargetRect();
            var size = m.GetPreferredSize(Size.Empty);
            m.Show(new Point(isle.X + isle.Width / 2 - size.Width / 2, isle.Bottom + (int)(6 * scale)));
            if (lit != null) lit.Select();
        }

        // Where the card may sit

        const int SpotSides = -2, SpotWindow = -3;

        // False: the island's or Dock's usual box
        bool NamedSpot(out Rectangle subject, out Rectangle core, out int where)
        {
            var st = stage;
            subject = core = Rectangle.Empty;
            where = PlaceNow;
            if (st.Kind == TurKind.Row && RowWinShown)
            {
                subject = turRowWin.Bounds;
                core = turRowWin.LitRect();
                where = SpotWindow;
                return true;
            }
            if (st.Kind == TurKind.Sheet && dockWin != null)
            {
                subject = core = dockWin.StageSheetRect;
                where = SpotSides;
                return !subject.IsEmpty;
            }
            if (st.Bar != 0 && topBar != null)
            {
                subject = core = topBar.StageRect(st.Bar);
                where = PlaceTop;
                return true;
            }
            if (turMenu != null && turMenu.Visible)
            {
                subject = Rectangle.Union(IslandTargetRect(), turMenu.Bounds);
                core = turMenu.Bounds;
                where = SpotSides;
                return true;
            }
            if (!st.Dock && turLyricWin && lyricWin != null && !lyricWin.IsDisposed)
            {
                subject = IslandTargetRect();
                core = lyricWin.Bounds;
                return true;
            }
            if (!st.Dock || dockWin != null) return false;
            // Neither island nor Dock: low and centred
            subject = new Rectangle(monitorPx.X + monitorPx.Width / 2, monitorPx.Bottom - 1, 1, 1);
            where = -1;
            return true;
        }

        // Module box, for the ring around it
        void Mark(string ring, RectangleF local, float radius)
        {
            if (stage == null || stage.Ring != ring || !StageOn) return;
            local.Offset(originX, originY + hitDy);
            stage.RingAt = stage.RingAt.IsEmpty ? local : RectangleF.Union(stage.RingAt, local);
            stage.RingR = radius;
        }
    }
}
