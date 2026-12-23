using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using WinTimer = System.Windows.Forms.Timer;

namespace Tepi
{
    // Tour stage: holds island and card together
    partial class Island
    {
        sealed class Stage
        {
            public View View = View.Idle;
            public int Page = -1;
            public string Ring;
            public string[] Allow = new string[0];
            public bool Holding;
            public TurKind Kind;
            public bool Dock, CanOpen, Done, SawHidden, SawToast, Dropped, Dragged;
            public int StartPage;
            public Toast Toast;
            public DockNote Note;
            // Ring target from the last hits
            public RectangleF RingAt;
            // Card was placed against this
            public Rectangle Placed, Monitor;
            public string Id = "";
            // Ring corner, 0 for a pill
            public float RingR;
            // Drawn once, nothing runs inside
            public bool Still;
            // Wheel still reaches the island
            public bool Wheel = true;
            // Stands in for every real action
            public Action Mock;
            public View Bubble = View.Idle;
            // Ringed bar half: -1 left, 1 right
            public int Bar;
            // Small screen: narrow panel at one side
            public bool Tight, Aside;

            public bool Allows(string id)
            {
                foreach (var a in Allow)
                    if (a.EndsWith("*") ? id.StartsWith(a.Substring(0, a.Length - 1), StringComparison.Ordinal) : a == id) return true;
                return false;
            }
        }

        // What the tour found, to give back
        sealed class TurSaved
        {
            public bool Expanded, Hidden, MiniPeek;
            public int Page, MiniForce, Burst;
            public Toast Toast;
            public double ToastLeft;
        }

        Stage stage;
        TurSaved turSaved;
        TourCard tourCard;
        List<TurStep> turSteps;
        int turAt;
        bool turBusy, turLyricWin, turDropping;
        // Read by the Dock's reveal
        bool stageDock;
        WinTimer turBack, turLimit;
        PrefsWindow turPrefs;
        MediaInfo turSong, turMedia, turNextMedia;
        Lyrics turLyrics;

        // Island held, not merely touring the Dock
        bool StageOn { get { return stage != null && stage.Holding && !stage.Dock; } }

        bool StageStill { get { return stage != null && stage.Still && StageOn; } }

        // The card shown, unless a tour's sample
        Toast LiveToast { get { return stage != null && toast == stage.Toast ? null : toast; } }

        bool StageTight { get { return stage != null && stage.Tight && StageOn; } }

        void TourOnFirstRun()
        {
            if (!settings.Fresh || settings.GetBool("tour.done", false)) return;
            var wait = new System.Windows.Forms.Timer { Interval = 4500 };
            wait.Tick += delegate { wait.Stop(); wait.Dispose(); if (stage == null) BeginTour(1, true); };
            wait.Start();
        }

        public void StartTour() { StartTour(1); }

        public void StartTour(int step) { BeginTour(step, false); }

        void BeginTour(int step, bool quiet)
        {
            Lang.LoadTur();
            if (turPlay != null) StopPlay();
            bool fresh = stage == null;
            var list = islandOff && dockWin == null ? new List<TurStep> { Langkah(TurKind.DockAsk, "Dock", Lang.T("Island dan Dock sedang mati. Nyalakan Dock untuk memulai tur.")) }
                : islandOff ? DockList() : MainList();
            if (fresh) SaveForTour();
            else TurLeave();
            turSteps = list;
            turAt = Math.Max(0, Math.Min(list.Count - 1, step - 1));
            if (fresh) stage = new Stage { Kind = list[turAt].Kind };
            stage.Dock = islandOff && dockWin != null;
            RaiseStage(fresh, quiet);
        }

        // Card up with its first step
        void RaiseStage(bool fresh, bool quiet)
        {
            if (fresh)
            {
                tourCard = new TourCard(this, quiet);
                var made = tourCard.Handle;
                stage.Holding = !StageMustYield();
            }
            if (!stage.Holding) { StageWait(); return; }
            EnterStep();
            tourCard.Reveal();
            if (quiet) return;
            if (fresh) tourCard.Activate();
            else DeskPlace.Bring(tourCard);
            Native.SetForegroundWindow(tourCard.Handle);
        }

        void SaveForTour()
        {
            turSaved = new TurSaved { Expanded = expanded, Page = page, Hidden = hiddenByUser, MiniForce = miniForce, MiniPeek = miniPeek, Burst = notifBurst };
            // Urgent stays; the tour waits
            if (toast != null && toast.Priority < 3)
            {
                turSaved.Toast = toast;
                turSaved.ToastLeft = toastLeftMs >= 0 ? toastLeftMs : toastTimer.Enabled ? (toastDue - DateTime.UtcNow).TotalMilliseconds : 0;
                toast = null;
                toastTimer.Stop();
            }
            expanded = false;
            if (hiddenByUser)
            {
                hiddenByUser = false;
                if (dockWin != null) dockWin.FollowHidden();
            }
        }

        // Card buttons: next, back, end
        void TourGo(int i)
        {
            if (stage == null || !stage.Holding) return;
            if (i >= turSteps.Count && PlayedOut()) return;
            if (i >= turSteps.Count) { FinishTour(); return; }
            bool on = i > turAt;
            UnhideForNext();
            TurLeave();
            turAt = Math.Max(0, i);
            EnterStep();
            PlayMoved(on);
        }

        // Sets up the island for one step
        void EnterStep()
        {
            var step = SeatStep(turSteps[turAt]);
            var st = stage;
            turBusy = true;
            try
            {
                st.Kind = step.Kind;
                st.Id = step.Id;
                st.RingR = 0;
                st.Still = false;
                st.Wheel = true;
                st.Mock = null;
                st.Bubble = View.Idle;
                st.View = View.Idle;
                st.Page = -1;
                st.Ring = "shell";
                st.Allow = new string[0];
                st.CanOpen = st.Done = st.SawHidden = st.SawToast = st.Dropped = st.Dragged = false;
                st.Toast = null;
                st.RingAt = RectangleF.Empty;
                st.Placed = Rectangle.Empty;
                hoverTimer.Stop();
                leaveTimer.Stop();
                expanded = false;
                if (st.Dock && !step.Named) EnterDockStep();
                else
                    switch (step.Kind)
                    {
                        case TurKind.Open:
                            st.CanOpen = true;
                            break;
                        case TurKind.Tabs:
                            st.View = View.Panel;
                            st.Ring = "tabs";
                            st.Allow = new[] { "tab*" };
                            st.StartPage = TourHomePage;
                            HoldPage(st.StartPage);
                            break;
                        case TurKind.Panel:
                            st.View = View.Panel;
                            st.Page = step.Page;
                            st.Ring = step.Page == PageMusic ? "play" : "tab" + step.Page;
                            if (step.Page == PageShelf) SetSegment(PageShelf, 0, true);
                            HoldPage(step.Page);
                            break;
                        case TurKind.Song:
                            SampleSongIfSilent();
                            break;
                        case TurKind.Message:
                            st.View = View.Notif;
                            st.Toast = SampleMessage();
                            notifBurst = 0;
                            break;
                        case TurKind.Shelf:
                        case TurKind.Convert:
                            // A named step shows the options
                            if (step.Named && step.Kind == TurKind.Convert) break;
                            st.View = View.ShelfDrop;
                            st.Ring = step.Kind == TurKind.Shelf ? "rak" : "ubah";
                            turDropping = !dropActive;
                            dropActive = true;
                            dropUtc = DateTime.UtcNow;
                            break;
                    }
                if (step.Named) EnterNamed(step, st);
            }
            finally { turBusy = false; }
            tourCard.SetStep(step, turAt, turSteps.Count);
            Kick();
            if (st.Dock && dockWin != null) dockWin.StageLook();
            if (step.Named) NamedShown(step, st);
            PlaceTour();
            Announce(step.Title + ". " + step.Body);
        }

        void EnterDockStep()
        {
            stageDock = true;
            stage.Ring = stage.Kind == TurKind.DockOpen ? "open" : stage.Kind == TurKind.DockFirst ? "first" : stage.Kind == TurKind.DockWidgets ? "widgets" : "capsule";
            dockWin.FollowHidden();
            if (stage.Kind != TurKind.DockNote) return;
            stage.Ring = null;
            stage.Note = new DockNote { Glyph = IcoChatNote, Title = "Rani", Detail = Lang.T("Contoh") + " · " + Lang.T("Besok kita mulai jam 9, ya"),
                                        Priority = 1, Hold = true, Span = 3600, Due = DateTime.UtcNow.AddSeconds(3600) };
            dockWin.Notice(stage.Note);
        }

        // Takes this step's props away
        void TurLeave()
        {
            var st = stage;
            if (st == null) return;
            bool was = turBusy;
            turBusy = true;
            try
            {
                LeaveNamed(st);
                if (turLyricWin) { turLyricWin = false; SyncLyricWin(); }
                SampleDrop();
                DropSampleSong();
                if (st.Toast != null)
                {
                    if (toast == st.Toast) toast = null;
                    st.Toast = null;
                }
                if (turDropping) { turDropping = false; dropActive = false; }
                if (st.Note != null)
                {
                    if (dockWin != null) dockWin.StageDrop(st.Note);
                    st.Note = null;
                }
            }
            finally { turBusy = was; }
        }

        // Skipping the hide step brings it back
        void UnhideForNext()
        {
            if (stage.Kind != TurKind.Hide || !hiddenByUser) return;
            turBusy = true;
            try { ToggleHidden(); }
            finally { turBusy = false; }
        }

        void HoldPage(int pg)
        {
            if (page == pg) return;
            prevPage = page = pg;
            tabSnap = true;
        }

        // Every Kick passes here first
        void HoldStage()
        {
            if (turBusy) return;
            turBusy = true;
            try { HoldStageNow(); }
            catch (Exception ex)
            {
                Log.Write("tour: " + ex);
                stage.Holding = false;
                BeginInvoke(new Action(delegate { if (turPlay != null) EndPlay(false); else EndStage(); }));
            }
            finally { turBusy = false; }
        }

        void HoldStageNow()
        {
            var st = stage;
            if (turPlay != null) { if (StageReseats()) return; }
            else if (!st.Dock && islandOff) { BeginInvoke(new Action(TourToDock)); return; }
            else if (st.Dock && dockWin == null) { BeginInvoke(new Action(CloseTour)); return; }
            // Settings from the menu ends the tour
            if (turPlay == null && st.Holding && st.Kind == TurKind.Menu && PrefsShown()) { BeginInvoke(new Action(FinishTour)); }
            if (StageMustYield())
            {
                if (st.Holding) YieldStage();
                else if (turBack != null) turBack.Stop();
                return;
            }
            if (!st.Holding) { StageBackSoon(); return; }
            if (st.Dock) return;
            switch (st.Kind)
            {
                case TurKind.Open:
                    if (st.Done || !expanded) break;
                    st.View = View.Panel;
                    st.Ring = null;
                    HoldPage(TourHomePage);
                    st.Page = TourHomePage;
                    StepDone();
                    break;
                case TurKind.Tabs:
                    if (!st.Done && page != st.StartPage) StepDone();
                    break;
                case TurKind.Hide:
                    if (hiddenByUser)
                    {
                        if (!st.SawHidden) tourCard.Note(Lang.T("Island sedang tersembunyi."));
                        st.SawHidden = true;
                    }
                    else if (st.SawHidden)
                    {
                        st.SawHidden = false;
                        tourCard.Note(null);
                        if (!st.Done) StepDone();
                    }
                    break;
                case TurKind.Shelf:
                    if (st.Done || !st.Dropped) break;
                    st.View = View.Panel;
                    st.Ring = null;
                    turDropping = false;
                    dropActive = false;
                    SetSegment(PageShelf, 0, true);
                    HoldPage(PageShelf);
                    st.Page = PageShelf;
                    StepDone();
                    break;
                case TurKind.Song:
                    if (!MediaVisible()) SampleSongIfSilent();
                    break;
                case TurKind.Mini:
                    HoldMini(st);
                    break;
            }
            if (st.Ring == "fokus" && keyboardMode && !st.Done) StepDone();
            // The sample was swiped away
            if (st.Id == "kartu-tutup" && toast == null && st.SawToast && !st.Done) StepDone();
            expanded = st.View == View.Panel;
            if (st.Page >= 0) HoldPage(st.Page);
            if (toast != st.Toast)
            {
                // Whatever slipped in waits its turn
                if (toast != null && !Fleeting(toast.View)) heldToasts.Insert(0, toast);
                toast = st.Toast;
                toastTimer.Stop();
                ResetSwipe();
            }
            st.SawToast = toast != null;
            if (st.Toast != null && notifBurst > 1) notifBurst = 1;
            if (turDropping) dropActive = true;
        }

        void StepDone()
        {
            stage.Done = true;
            tourCard.Done();
            Announce(Lang.T("Berhasil"));
        }

        View StageView()
        {
            if (stage.Kind == TurKind.Song) stage.View = LyricOnIsland() ? View.Lyric : View.Media;
            return stage.View;
        }

        bool PrefsShown() { return prefs != null && !prefs.IsDisposed && prefs.Visible && !prefs.StageAway; }

        // Things the tour steps aside for
        bool StageMustYield()
        {
            var st = stage;
            if (st.Kind == TurKind.Row) return fullscreen || dormant;
            if (PrefsShown())
            {
                if (turPrefs != prefs)
                {
                    turPrefs = prefs;
                    prefs.FormClosed += delegate { if (stage != null) BeginInvoke(new Action(Kick)); };
                }
                return true;
            }
            if (approvals.Count > 0 || ActAsking || dictState != DictState.Off) return true;
            if ((PrompterOn && !turScript) || MirrorOn || ConvertOn || TerimaShown() || CaptureShown || RapatOn) return true;
            if (dropActive && !turDropping && st.Kind != TurKind.Shelf && st.Kind != TurKind.Convert) return true;
            if (fullscreen || dormant) return true;
            if (KirimShown()) return true;
            if (hiddenByUser && !(st.Holding && st.Kind == TurKind.Hide)) return true;
            return toast != null && toast != st.Toast && toast.Priority >= 3;
        }

        // Card away, island back to itself
        void YieldStage()
        {
            bool was = turBusy;
            turBusy = true;
            try
            {
                TurLeave();
                stage.Holding = false;
                StageAside(false);
                if (!stage.Dock) expanded = false;
                DockLetGo();
                tourCard.Away();
                StageWait();
            }
            finally { turBusy = was; }
        }

        // Ended by waiting: nothing comes forward
        bool turLate;

        // Away too long ends the tour
        void StageWait()
        {
            if (turLimit != null) return;
            turLimit = new WinTimer { Interval = 10 * 60 * 1000 };
            turLimit.Tick += delegate { TourLate(); };
            turLimit.Start();
        }

        void TourLate()
        {
            turLate = true;
            try { CloseTour(); }
            finally { turLate = false; }
        }

        // What a new tour would wait for, else null
        string TourBlock()
        {
            if (approvals.Count > 0 || ActAsking) return "Ada permintaan izin yang menunggu jawabanmu.";
            if (dictState != DictState.Off) return "Dikte masih berjalan.";
            if (screenRec != null) return "Layar masih direkam.";
            if (RapatOn) return "Rapat masih direkam.";
            if (MirrorOn) return "Cermin kamera masih terbuka.";
            if (PrompterOn && !turScript) return "Teleprompter masih terbuka.";
            if (ConvertOn) return "Kartu Ubah format masih terbuka.";
            if (TerimaShown()) return "Kartu terima berkas masih terbuka.";
            if (KirimShown()) return "Kartu Kirim ke HP masih terbuka.";
            if (fullscreen) return "Ada aplikasi yang memenuhi layar.";
            var up = LiveToast;
            return up != null && up.Hold && up.Priority >= 3 ? "Ada kartu yang menunggu jawabanmu." : null;
        }

        void StageBackSoon()
        {
            if (turBack == null)
            {
                turBack = new WinTimer { Interval = 600 };
                turBack.Tick += delegate { StageReturn(); };
            }
            if (!turBack.Enabled) turBack.Start();
        }

        void StageReturn()
        {
            turBack.Stop();
            if (stage == null || stage.Holding || StageMustYield()) return;
            StopTimer(ref turLimit);
            stage.Holding = true;
            EnterStep();
            tourCard.Reveal();
        }

        static void StopTimer(ref WinTimer t)
        {
            if (t == null) return;
            t.Stop();
            t.Dispose();
            t = null;
        }

        void DockLetGo()
        {
            if (!stageDock) return;
            stageDock = false;
            if (dockWin != null) dockWin.FollowHidden();
        }

        // Island switched off: the Dock takes over
        void TourToDock()
        {
            if (stage == null || stage.Dock || !islandOff) return;
            if (dockWin == null) { CloseTour(); return; }
            TurLeave();
            turSteps = DockList();
            turAt = 0;
            stage.Dock = true;
            if (stage.Holding) EnterStep();
            else Kick();
        }

        // Neither part is on yet
        void TourTurnDockOn()
        {
            if (stage == null) return;
            settings.Set("dockbar.on", true);
            settings.Save();
            ApplyDock();
            if (dockWin == null) return;
            turSteps = DockList();
            turAt = 0;
            stage.Dock = true;
            EnterStep();
        }

        // Island, Dock, or both
        void TourChoose(int pick)
        {
            if (stage == null) return;
            turBusy = true;
            try
            {
                if (pick == 1) SetIslandOn(false);
                else
                {
                    settings.Set("dockbar.on", pick == 2);
                    SetIslandOn(true);
                }
            }
            finally { turBusy = false; }
            if (pick == 1) TourToDock();
            else TourGo(turAt + 1);
        }

        void TourTry()
        {
            if (stage == null) return;
            if (turPlay != null && TryNamed()) return;
            if (stage.Kind == TurKind.Open) Expand(TourHomePage);
            else if (stage.Kind == TurKind.Hide) ToggleHidden();
        }

        void FinishTour()
        {
            if (stage == null) return;
            if (turPlay != null) { EndPlay(true); return; }
            settings.Set("tour.done", true);
            settings.Remove("tour.step");
            settings.Save();
            EndStage();
        }

        // Closed early: remember where
        void CloseTour()
        {
            if (stage == null) return;
            if (turPlay != null) { EndPlay(false); return; }
            KeepTourStep();
            EndStage();
        }

        void KeepTourStep()
        {
            settings.Set("tour.done", true);
            settings.Set("tour.step", turAt + 1);
            settings.Save();
        }

        void TourFollow(string page)
        {
            FinishTour();
            OpenPrefs(page);
        }

        // Puts everything back as found
        void EndStage()
        {
            var st = stage;
            if (st == null) return;
            var saved = turSaved;
            var card = tourCard;
            tourCard = null;
            turBusy = true;
            try
            {
                StopTimer(ref turBack);
                StopTimer(ref turLimit);
                TurLeave();
                StageAside(false);
                stage = null;
                turSaved = null;
                turSteps = null;
                turPrefs = null;
                DockLetGo();
                bool hidden = saved.Hidden && !islandOff;
                if (hiddenByUser != hidden)
                {
                    hiddenByUser = hidden;
                    if (dockWin != null) dockWin.FollowHidden();
                }
                miniForce = saved.MiniForce;
                miniPeek = saved.MiniPeek;
                HoldPage(saved.Page);
                expanded = saved.Expanded && !islandOff;
                if (heldToasts.Find(h => h.View == View.Notif) == null) notifBurst = saved.Burst;
                var t = saved.Toast;
                if (toast == null && t != null && !islandOff && (t.Hold || saved.ToastLeft > 0))
                {
                    toast = t;
                    if (!t.Hold) ArmToast(Math.Max(1200, saved.ToastLeft));
                }
                if (toast == null && !islandOff) ReleaseHeld();
            }
            finally { turBusy = false; }
            if (card != null && !card.IsDisposed) card.Finish();
            Kick();
            if (expanded && !pointerOver) Rearm(leaveTimer);
        }

        // Card closed by hand
        void TourCardClosed(TourCard card)
        {
            if (card != tourCard) return;
            tourCard = null;
            CloseTour();
        }

        // Tepi closing mid-tour
        void TourQuit()
        {
            if (stage == null) return;
            if (turPlay == null) KeepTourStep();
            else if (turPlay.On.Left != null) turPlay.On.Left(turAt);
            var card = tourCard;
            tourCard = null;
            StopTimer(ref turBack);
            StopTimer(ref turLimit);
            turBusy = true;
            TurLeave();
            turBusy = false;
            stage = null;
            stageDock = false;
            if (card != null && !card.IsDisposed) card.Dispose();
        }

        // Keeps news for after the tour
        bool StageToast(View v, double seconds, int priority, bool interactive, out Toast kept)
        {
            kept = null;
            if (!stage.Holding || stage.Kind == TurKind.Row) return false;
            if (priority >= 3) { YieldStage(); return false; }
            if (v == View.Locks && stage.View == View.Locks) { kept = stage.Toast; if (!stage.Done) BeginInvoke(new Action(StepTried)); return true; }
            if (stage.Dock) return false;
            if (v == View.ShelfDrop && stage.Kind == TurKind.Shelf) { stage.Dropped = true; return true; }
            if (Fleeting(v) || Hushed(v, priority)) return true;
            kept = new Toast { View = v, Priority = priority, Interactive = interactive, Seconds = seconds, ShownUtc = DateTime.UtcNow };
            heldToasts.RemoveAll(h => h.View == v);
            heldToasts.Add(kept);
            return true;
        }

        // Sample message, never listed anywhere
        static Toast SampleMessage()
        {
            var item = new NotifItem { AppName = Lang.T("Contoh"), Title = "Rani", Body = Lang.T("Besok kita mulai jam 9, ya"), Chat = true, Time = DateTime.UtcNow };
            return new Toast { View = View.Notif, Priority = 1, Hold = true, Interactive = false, Data = item, ShownUtc = DateTime.UtcNow };
        }

        // Sample song even over a real one
        bool turForce;

        // Stand-in song while nothing plays
        void SampleSongIfSilent()
        {
            if (turSong != null || (!turForce && !turForeign && mediaInfo.Present && mediaInfo.Playing && mediaInfo.Title.Length > 0)) return;
            var song = new MediaInfo { Present = true, Playing = !Anim.Reduced, Title = Lang.T("Contoh lagu"), Artist = "Tepi", Key = "tepi-tur-contoh",
                                       DurationMs = 600000, PositionAtUtc = DateTime.UtcNow };
            var lines = new[] { Lang.T("Baris ini sedang dinyanyikan"), Lang.T("Baris berikutnya menyusul"), Lang.T("Lirik mengikuti lagunya"), Lang.T("Lalu mulai lagi dari atas") };
            var words = new Lyrics { Key = song.Key, State = LyricState.Synced };
            // Title first, then lines every 4s
            for (int i = 1; i < 150; i++) words.Lines.Add(new LyricLine { AtMs = i * 4000, Text = lines[(i - 1) % lines.Length] });
            // One line held, with reading and translation
            if (turForeign)
            {
                song.Playing = false;
                song.PositionMs = 6000;
                words.Lines.Clear();
                words.Lines.Add(new LyricLine { AtMs = 4000, Text = "\uC624\uB298\uB3C4 \uCC9C\uCC9C\uD788 \uAC78\uC5B4\uC694", Tr = Lang.T("Hari ini pun berjalan pelan") });
            }
            // Island off: only the picture has it
            if (islandOff)
            {
                song.Playing = false;
                song.PositionMs = 6000;
                Fake(song, () => mediaInfo, v => mediaInfo = v);
                Sample(words, () => lyrics, v => lyrics = v);
                Sample(0, () => lyricIndex, v => lyricIndex = v);
                return;
            }
            turMedia = mediaInfo;
            turLyrics = lyrics;
            turSong = mediaInfo = song;
            lyrics = words;
            lyricIndex = lyricPrev = -1;
            lyricScroll.Snap(0);
        }

        void DropSampleSong()
        {
            if (turSong == null) return;
            turSong = null;
            mediaInfo = turMedia;
            lyrics = turLyrics;
            turMedia = null;
            turLyrics = null;
            lyricIndex = lyricPrev = -1;
            lyricScroll.Snap(0);
            var next = turNextMedia;
            turNextMedia = null;
            if (next != null) MediaChanged(next);
        }

        // Real player news waits behind the sample
        bool StageKeeps(MediaInfo m)
        {
            if (turSong == null) return false;
            var old = turNextMedia;
            turNextMedia = m;
            if (old != null && old.Cover != null && !ReferenceEquals(old.Cover, m.Cover) && !ReferenceEquals(old.Cover, turMedia.Cover)) old.Cover.Dispose();
            return true;
        }

        // Hits outside the step stay dead
        bool StageBlocks(RectangleF local, string id)
        {
            var st = stage;
            if (st.Ring != null && (st.Ring == id || (st.Ring == "tabs" && st.Allows(id)) || (st.Ring == "tile*" && id.StartsWith("tile", StringComparison.Ordinal))))
            {
                // Tabs slide: the ring slides along
                int tab = id.StartsWith("tab", StringComparison.Ordinal) && tabRects.Length == tabs.Length ? Array.IndexOf(tabs, int.Parse(id.Substring(3))) : -1;
                if (tab >= 0) local = new RectangleF(tabRects[tab].X - 3, local.Y, tabRects[tab].Width + 6, local.Height);
                local.Offset(originX, originY + hitDy);
                st.RingAt = st.RingAt.IsEmpty ? local : RectangleF.Union(st.RingAt, local);
            }
            return !st.Allows(id);
        }

        // Still accent line around the subject
        void DrawStageRing()
        {
            if (!StageOn || stage.Ring == null) return;
            var r = stage.RingAt;
            float radius;
            if (stage.Ring == "shell") { r = shell; radius = Math.Max(0, sr.Value - 2); }
            else if (stage.Ring == "rak" || stage.Ring == "ubah")
            {
                float w = shell.Width, h = shell.Height, bw = DropSplit ? (w - 26) / 2 : w - 20;
                r = new RectangleF(shell.X + 10 + (stage.Ring == "ubah" && DropSplit ? bw + 6 : 0), shell.Y + 8, bw, h - 16);
                radius = (h - 20) / 2;
            }
            else if (stage.Ring == "fokus")
            {
                // As keyboard control draws it
                var first = keyboardMode ? null : HitById("tab" + tabs[0]);
                if (first == null) return;
                var tab = RectangleF.Inflate(first.Rect, 2, 2);
                if (tabRects.Length == tabs.Length) tab.X += tabRects[0].X - tabToX[0];
                p.StrokeRound(tab, Math.Min(12, first.Rect.Height / 2), p.T.Accent, 2f);
                return;
            }
            else if (stage.Ring == "bubble")
            {
                // Drawn later, outside the island's clip
                if (!bubbleRect.IsEmpty) return;
                r = shell;
                radius = Math.Max(0, sr.Value - 2);
            }
            else radius = stage.RingR > 0 ? stage.RingR : (r.Height - 4) / 2;
            if (r.Width < 8 || r.Height < 8) return;
            // Filled buttons hide a ring on them
            bool around = stage.Ring == "prayCity" || stage.Ring.StartsWith("tile", StringComparison.Ordinal);
            if (around) { r.Inflate(3, 3); radius += 5; }
            else if (stage.Ring == "tabs") r.Inflate(3, -2);
            else r.Inflate(-2, -2);
            p.StrokeRound(r, Math.Max(0, Math.Min(radius, r.Height / 2)), p.T.Accent, 2f);
        }

        void DrawBubbleRing()
        {
            if (!StageOn || stage.Ring != "bubble" || bubbleRect.Width < 8) return;
            var r = RectangleF.Inflate(bubbleRect, -1, -1);
            p.StrokeRound(r, r.Height / 2, p.T.Accent, 2f);
        }

        // Island box at its target size
        Rectangle IslandTargetRect()
        {
            float w = sw.Target * scale, h = sh.Target * scale;
            var mon = monitorPx;
            int at = PlaceNow;
            bool side = at == PlaceLeft || at == PlaceRight;
            float x = at == PlaceTopLeft ? mon.Left + placeInset * scale
                : at == PlaceTopRight ? mon.Right - placeInset * scale - w
                : at == PlaceLeft ? mon.Left + SideGapTarget * scale
                : at == PlaceRight ? mon.Right - SideGapTarget * scale - w
                : CenterX(mon) - w / 2;
            float y = side ? TopY(sh.Target) + Gap * scale : mon.Top + (Docked ? 0 : topGap.Target) * scale;
            var r = Rectangle.Ceiling(new RectangleF(x, y, w, h));
            if (bubble.Target > 0)
            {
                int more = (int)Math.Ceiling((BubbleGap + BubbleR * 2) * scale);
                if (RightHanded) r.X -= more;
                r.Width += more;
            }
            return r;
        }

        // After each island frame
        void StageDrawn()
        {
            if (StageOn && tourCard != null && (IslandTargetRect() != stage.Placed || monitorPx != stage.Monitor)) PlaceTour();
        }

        Rectangle TourWorkArea()
        {
            // The Dock may sit on another monitor
            var screen = stage.Kind == TurKind.Row && RowWinShown ? Screen.FromControl(turRowWin).Bounds : stage.Dock && dockWin != null ? dockWin.TourScreen : monitorPx;
            var work = Rectangle.Intersect(screen, Screen.FromRectangle(screen).WorkingArea);
            return work.Width < screen.Width / 2 || work.Height < screen.Height / 2 ? screen : work;
        }

        // Panel 12 px from the left edge
        int StageMid(Rectangle mon) { return mon.Left + (int)Math.Round((12 + PanelW / 2) * scale); }

        // Glides like a change of place
        void StageAside(bool on)
        {
            if (stage.Aside == on) return;
            float before = MidX(sw.Value);
            stage.Aside = on;
            if (PlaceNow != PlaceTop) return;
            placeGlide.Snap(0);
            if (Anim.Reduced) return;
            placeGlide.Snap(before - MidX(sw.Value));
            placeGlide.Target = 0;
        }

        void PlaceTour()
        {
            if (stage == null || !stage.Holding || tourCard == null || tourCard.IsDisposed) return;
            if (monitorPx != stage.Monitor) stage.Dragged = stage.Tight = false;
            stage.Monitor = monitorPx;
            bool panel = StageOn && StageView() == View.Panel;
            if (stage.Aside != (panel && stage.Tight)) { StageAside(!stage.Aside); Kick(); }
            if (PlaceCard(panel && !stage.Tight) || !panel || stage.Tight) return;
            // No room below: the panel makes some
            stage.Tight = true;
            StageAside(true);
            Kick();
            PlaceCard(false);
        }

        // Card beside its subject, never on it
        bool PlaceCard(bool must)
        {
            Rectangle subject, core = Rectangle.Empty;
            int where = PlaceNow;
            if (turPlay != null && NamedSpot(out subject, out core, out where)) { }
            else if (stage.Dock)
            {
                if (dockWin == null) return true;
                subject = dockWin.TourRect(stage.Kind == TurKind.DockNote);
                where = dockWin.TourSide > 0 ? PlaceRight : dockWin.TourSide < 0 ? PlaceLeft : -1;
            }
            else subject = IslandTargetRect();
            stage.Placed = subject;
            if (stage.Dragged) return true;
            Size size;
            bool free;
            Point at = CardSpot(TourWorkArea(), subject, core, tourCard.Ui, where, must ? CardColumn : CardMinW, w => tourCard.Fit(w), out size, out free);
            if (!free && must) return false;
            tourCard.Fit(size.Width / tourCard.Ui);
            tourCard.Glide(at);
            return true;
        }

        const float CardW = 380, CardMinW = 132, CardColumn = 240, CardLong = 640;

        // Place id, -1 above Dock, or Spot*
        static Point CardSpot(Rectangle work, Rectangle subject, Rectangle core, float s, int where, float least, Func<float, Size> fit, out Size size, out bool free)
        {
            free = true;
            int edge = (int)Math.Ceiling(12 * s), gap = (int)Math.Ceiling(14 * s);
            var room = Rectangle.Inflate(work, -edge, -edge);
            var clear = Rectangle.Inflate(subject, gap - 1, gap - 1);
            var widths = new List<float> { Math.Min(CardW, room.Width / s) };
            // Low strip for short, scaled screens
            float longest = Math.Min(CardLong, (float)Math.Floor(room.Width / s));
            if (longest >= 520) widths.Add(longest);
            // Narrow column when only sides fit
            float beside = (Math.Max(subject.Left - room.Left, room.Right - subject.Right) - gap) / s;
            if (where != SpotWindow && beside >= least && beside < widths[0]) widths.Add((float)Math.Floor(beside));
            foreach (float wide in widths)
            {
                size = fit(wide);
                int w = size.Width, h = size.Height;
                int cx = Math.Max(room.Left, Math.Min(room.Right - w, subject.Left + subject.Width / 2 - w / 2));
                int cy = Math.Max(room.Top, Math.Min(room.Bottom - h, subject.Top + subject.Height / 2 - h / 2));
                int top = Math.Max(room.Top, Math.Min(room.Bottom - h, subject.Top));
                // Bars may sit outside the work area
                var below = new Point(cx, Math.Max(room.Top, subject.Bottom + gap));
                var above = new Point(cx, Math.Min(room.Bottom - h, subject.Top - gap - h));
                Point right = new Point(subject.Right + gap, cy), left = new Point(subject.Left - gap - w, cy);
                Point[] tries = where == PlaceLeft ? new[] { right, below, above }
                    : where == PlaceRight ? new[] { left, below, above }
                    : where <= SpotSides ? new[] { right, left, above, below }
                    : where < 0 ? new[] { above, new Point(room.Left, subject.Top - gap - h) }
                    : new[] { below, new Point(right.X, top), new Point(left.X, top), new Point(room.Left, below.Y), new Point(room.Right - w, below.Y) };
                foreach (var t in tries)
                {
                    var r = new Rectangle(t, size);
                    if (room.Contains(r) && !r.IntersectsWith(clear) && !r.IntersectsWith(core)) return t;
                }
            }
            free = false;
            return LeastHidden(room, subject, core, s, widths[0], fit, out size);
        }

        // No free spot: hide the least
        static Point LeastHidden(Rectangle room, Rectangle subject, Rectangle core, float s, float widest, Func<float, Size> fit, out Size size)
        {
            double best = double.MaxValue;
            float bestW = widest;
            var spot = new Point(room.Right, room.Bottom);
            foreach (float wide in new[] { widest, Math.Min(widest, 300), Math.Min(widest, 240) })
            {
                var sz = fit(wide);
                int l = room.Left, r = Math.Max(l, room.Right - sz.Width), t = room.Top, b = Math.Max(t, room.Bottom - sz.Height), m = (l + r) / 2;
                foreach (var at in new[] { new Point(r, b), new Point(l, b), new Point(r, t), new Point(l, t), new Point(m, b) })
                {
                    var box = new Rectangle(at, sz);
                    double cost = Hidden(box, subject) + 40.0 * Hidden(box, core) + (sz.Height > room.Height ? 1e9 : 0) + (widest - wide) * s * s * 60;
                    if (cost >= best) continue;
                    best = cost;
                    bestW = wide;
                    spot = at;
                }
            }
            size = fit(bestW);
            return spot;
        }

        static double Hidden(Rectangle box, Rectangle what)
        {
            var both = Rectangle.Intersect(box, what);
            return (double)both.Width * both.Height;
        }

        partial class DockWindow
        {
            public bool TourHasWidgets { get { return !Vertical && LeftWidgets().Count > 0; } }

            // Start, tray and clock live here
            public bool TourReplaces { get { return Replacing; } }

            // Arrow of the hidden tray icons
            public bool TourArrow { get { return Replacing && isle.topBar == null && OverflowTray().Count > 0; } }

            // -1 left edge, 1 right, 0 bottom
            public int TourSide { get { return Pos == "left" ? -1 : Pos == "right" ? 1 : 0; } }

            public void StageLook() { Animate(); }

            public Rectangle TourScreen { get { return mon; } }

            // Shown position, without the test offset
            public Rectangle TourRect(bool withNote)
            {
                int dry = Dry ? 40000 : 0;
                var o = WindowOrigin();
                o.X += dry;
                if (centerPill.IsEmpty) return new Rectangle(mon.Left + mon.Width / 4, mon.Bottom - (int)(80 * scale), mon.Width / 2, (int)(80 * scale));
                var pill = ToScreen(centerPill);
                pill.X += dry;
                if (Vertical)
                {
                    int deep = (int)Math.Ceiling((Edge + BarH) * scale);
                    return new Rectangle(Pos == "left" ? area.Left : area.Right - deep, pill.Top, deep, pill.Height);
                }
                int top = BarTopShownScreen() - (withNote ? (int)(84 * scale) : 0);
                return Rectangle.FromLTRB(pill.Left, top, pill.Right, o.Y + ch);
            }

            void DrawStageRing()
            {
                var st = isle.stage;
                if (!st.Holding || !st.Dock || (isle.turPlay != null && !AtDock(isle.turStep))) return;
                if (st.Kind != TurKind.Sheet && TourRect(st.Kind == TurKind.DockNote) != st.Placed) isle.PlaceTour();
                if (st.Ring == null || st.Kind == TurKind.Sheet) return;
                var r = st.Ring == "widgets" ? leftPill : RectangleF.Empty;
                if (st.Ring == "shelf")
                    foreach (var s in slots) { if (s.Id == "shelf") r = RectangleF.Inflate(s.Icon, 5, 5); }
                else if (st.Ring == "chev")
                    foreach (var kv in hits) if (kv.Value == "chev") r = RectangleF.Inflate(kv.Key, 0, -4);
                if (st.Ring == "open" || st.Ring == "first")
                    foreach (var s in slots)
                        if (s.App != null && s.Show > 0.9f && (st.Ring == "first" || s.App.Running)) { r = RectangleF.Inflate(s.Icon, 5, 5); break; }
                // The sketch rings what is missing here
                if (r.IsEmpty && st.Kind == TurKind.Sketch) return;
                if (r.IsEmpty) r = centerPill;
                // The dot below belongs in it
                else if (st.Ring == "open") r.Height += 5.5f;
                r = V2R(r);
                r.Inflate(-2, -2);
                if (r.Width > 4 && r.Height > 4) p.StrokeRound(r, Math.Min(Radius - 2, Math.Min(r.Width, r.Height) / 2), p.T.Accent, 2f);
            }

            public void StageDrop(DockNote n)
            {
                notesWaiting.Remove(n);
                if (card == null || card.Kind != DockCard.NoteKind || card.Note != n) return;
                n.Handled = true;
                CloseCard();
            }
        }
    }
}
