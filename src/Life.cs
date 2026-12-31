using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;
using Windows.UI.Notifications.Management;

namespace Tepi
{
    // Event sources feeding island state
    partial class Island
    {
        readonly MediaService media = new MediaService();
        readonly LyricsService lyricsSvc = new LyricsService();
        readonly VolumeWatcher volume = new VolumeWatcher();
        readonly Spectrum spectrum = new Spectrum();
        readonly NetWatcher net = new NetWatcher();
        readonly PrivacyWatcher privacy = new PrivacyWatcher();
        readonly NotifWatcher notifWatcher = new NotifWatcher();

        MediaInfo mediaInfo = MediaInfo.None;
        DateTime pauseStartUtc = DateTime.MinValue;
        bool heardMedia;
        string trackToAnnounce;
        Lyrics lyrics;
        int lyricIndex = -1, lyricPrev = -1;
        DateTime lyricSwitchUtc = DateTime.MinValue;

        float vol = 0.5f;
        bool muted, volKnown;
        Spring volBar = new Spring(0.5f, 320, 30, 0.001f);
        Roller volRoller = new Roller();
        bool hasBattery, onAc = true, powerKnown;
        int battery = 100;
        readonly Spring batteryFill = new Spring(0, 90, 12, 0.002f);
        string[] micHolders = new string[0], camHolders = new string[0];

        List<NotifItem> notifs = new List<NotifItem>();
        // Ids in the centre at the last read
        HashSet<uint> knownToastIds = new HashSet<uint>();
        bool notifPrimed;
        int unread, notifBurst;
        UserNotificationListenerAccessStatus toastAccess = UserNotificationListenerAccessStatus.Allowed;

        AgentHub hub;
        Dictionary<string, AgentSession> sessions = new Dictionary<string, AgentSession>();
        List<Approval> approvals = new List<Approval>();

        KuliaClient kulia;
        List<KuliaTask> tasks;
        string tasksError;
        DateTime tasksAtUtc = DateTime.MinValue, nextTasksUtc = DateTime.MinValue;
        readonly HashSet<string> warnedTasks = new HashSet<string>();

        bool NotifOn { get { return settings.GetBool("notif", true); } }

        void StartFeeds()
        {
            Ai.Bind(settings);
            media.Changed += m => Post(() => MediaChanged(m));
            lyricsSvc.Ready += l => Post(() => OnLyrics(l));
            volume.Changed += (level, mute, first) => Post(() => VolumeChanged(level, mute, first));
            volume.DeviceChanged += () => spectrum.Restart();
            volume.MicChanged += (m, present, first) => Post(() => OnMic(m, present, first));
            volume.AppsChanged += l => Post(() => OnApps(l));
            net.Changed += (a, b) => Post(() => OnNet(a, b));
            privacy.Changed += (m, c) => Post(() => PrivacyChanged(m, c));
            notifWatcher.Updated += (access, list) => Post(() => ToastsRead(access, list));
            media.Start();
            volume.Start();
            net.Start();
            privacy.Start();
            notifWatcher.Enabled = NotifOn;
            notifWatcher.Start();
            StartAgents();
            // Default works; settings.ini may override
            kulia = new KuliaClient(settings.Has("kulia.url") ? settings.Get("kulia.url", "") : KuliaClient.DefaultUrl,
                                    settings.Has("kulia.key") ? settings.Get("kulia.key", "") : KuliaClient.DefaultKey);
            if (kulia.SignedIn) RefreshTasks(false);
            StartSources();
            ApplyTidy();
            StartUpdateCheck();
        }

        // Daily release check; never downloads anything
        public const string AppVersion = "2.6.7";
        string newVersion, newUrl;
        bool newRebuild, checking, checkFailed;
        DateTime checkedUtc;
        // Settings › About listens here
        event Action UpdateChanged;

        void StartUpdateCheck()
        {
            if (!settings.GetBool("update.check", true) || Settings.TestMode) return;
            var t = new System.Windows.Forms.Timer { Interval = 60000 };
            t.Tick += delegate { t.Interval = 24 * 3600 * 1000; CheckUpdate(false); };
            t.Start();
        }

        // Newer tag, or same tag rebuilt
        void CheckUpdate(bool manual)
        {
            if (checking || updating) return;
            checking = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                string tag = null, url = null, asset = null, digest = null;
                bool ok = false, rebuild = false;
                try
                {
                    var r = Web.Send("GET", "https://api.github.com/repos/odlaver/tepi/releases/latest", null, null, 10000);
                    if (r.Ok)
                    {
                        var o = Json.Parse(r.Body);
                        ok = true;
                        tag = Json.Str(o, "tag_name").TrimStart('v');
                        url = Json.Str(o, "html_url");
                        DateTime uploaded;
                        ReadAsset(o, out asset, out digest, out uploaded);
                        Version latest, mine;
                        if (!Version.TryParse(tag, out latest) || !Version.TryParse(AppVersion, out mine) || latest < mine || !url.StartsWith("https://github.com/odlaver/tepi/")) tag = null;
                        else if (latest == mine)
                        {
                            rebuild = true;
                            // Local build newer than asset: keep
                            if (digest == null || digest == OwnDigest() || uploaded <= System.IO.File.GetLastWriteTimeUtc(Application.ExecutablePath)) tag = null;
                        }
                    }
                }
                catch (Exception ex) { Log.Write("update: " + ex.Message); }
                Post(() =>
                {
                    checking = false;
                    checkFailed = !ok;
                    if (ok) checkedUtc = DateTime.UtcNow;
                    if (tag != null)
                    {
                        bool first = newVersion != tag || newDigest != digest;
                        newVersion = tag;
                        newUrl = url;
                        newAsset = asset;
                        newDigest = digest;
                        newRebuild = rebuild;
                        if (first && !manual) ShowInfo(Ink.IcoRefresh, rebuild ? Lang.T("Pembaruan Tepi tersedia") : Lang.F("Tepi {0} tersedia", tag), Lang.T("tray › Perbarui"), true);
                    }
                    else if (ok) newVersion = newUrl = newAsset = newDigest = null;
                    if (UpdateChanged != null) UpdateChanged();
                });
            });
            if (UpdateChanged != null) UpdateChanged();
        }

        // Status line for Settings › About
        string UpdateText()
        {
            if (updating) return Lang.T("Mengunduh pembaruan");
            if (checking) return Lang.T("Memeriksa GitHub");
            if (newVersion != null) return newRebuild ? Lang.F("Build baru Tepi {0} tersedia", newVersion) : Lang.F("Tepi {0} tersedia", newVersion);
            if (checkFailed) return Lang.T("GitHub tidak terjangkau");
            if (checkedUtc != DateTime.MinValue) return Lang.F("Sudah terbaru · dicek {0}", Fmt.Hm(checkedUtc.ToLocalTime()));
            return Lang.T("Dicocokkan lewat SHA-256 dengan rilis di GitHub");
        }

        // Every second; true if redraw needed
        bool LifeTick(bool minute)
        {
            var now = DateTime.UtcNow;
            bool redraw = false;
            TickApps();
            PruneRuns();
            TickWeather();
            TickBluetooth(false);
            TickMirror();
            TickConvert();
            if (phone != null) phone.Sweep();
            if (TickMeeting()) { Kick(); redraw = true; }
            TickShare(now);
            CaptureGuard.Tick();
            if (AwakeTick(now, minute)) redraw = true;
            if (minute && ShelfExpireTick()) redraw = true;
            if (mediaInfo.Present) SyncLyrics();
            List<string> stale = null;
            foreach (var s in sessions.Values)
            {
                if (s.State == AgentState.Working && (now - s.LastUtc).TotalMinutes > 15) { s.State = AgentState.Ready; redraw = true; }
                // Codex and Antigravity never send SessionEnd
                bool idle = AgentKind(s) != "Claude" && (s.State == AgentState.Ready || s.State == AgentState.Done) && (now - s.LastUtc).TotalMinutes > 30;
                if (idle || (s.State == AgentState.Ended && (now - s.LastUtc).TotalMinutes > 3) || (now - s.LastUtc).TotalHours > 6)
                {
                    if (stale == null) stale = new List<string>();
                    stale.Add(s.Id);
                }
            }
            if (stale != null) { foreach (var id in stale) { sessions.Remove(id); redraw = true; } MarkSessions(); }
            // sessions.json: transcript liveness, debounced write
            if (KeepTick(now)) redraw = true;
            // Phone commands: expired after 30 minutes, gone with their session
            if (minute && agentQueue.Sweep(sessions.Keys)) { PublishPhone(); redraw = true; }
            if (kulia != null && kulia.SignedIn && now >= nextTasksUtc) RefreshTasks(false);
            SyncSourcesTick(now);
            CheckDeadlines(now);
            CheckClasses(now);
            // Countdowns read in minutes
            var soon = SoonTask();
            if (soon != null && (minute || (current == View.Task && Fmt.Left(soon.DeadlineUtc - now) != taskRoller.Value))) redraw = true;
            return redraw;
        }

        // Media + lyrics

        bool MediaVisible()
        {
            return !settings.GetBool("island.media.hide", false) && mediaInfo.Present && mediaInfo.Title.Length > 0 && (mediaInfo.Playing || (DateTime.UtcNow - pauseStartUtc).TotalSeconds < 90);
        }

        bool VisualizerVisible()
        {
            if (!settings.GetBool("visualizer", true) || !mediaInfo.Playing || fullscreen || dormant || hiddenByUser || islandOff) return false;
            return current == View.Media || current == View.Lyric || current == View.Track || (current == View.Panel && page == PageMusic);
        }

        void MediaChanged(MediaInfo m)
        {
            if (StageKeeps(m)) return;
            var prev = mediaInfo;
            if (prev.Playing && !m.Playing) pauseStartUtc = DateTime.UtcNow;
            // Ads and previews: no song toast
            bool clip = m.DurationMs > 0 && m.DurationMs < 31000;
            bool announce = heardMedia && m.Present && !clip && m.Title.Length > 0 && m.Key != prev.Key;
            if (announce) trackToAnnounce = m.Key;
            // Next song on the pill: old one fades out
            if (m.Key != prev.Key && prev.Title.Length > 0 && (current == View.Media || current == View.Lyric) && !Anim.Reduced)
            {
                snapWanted = true;
                previous = current;
                viewSinceUtc = DateTime.UtcNow;
            }
            mediaInfo = m;
            // Free old artwork now, not at finalization
            if (prev.Cover != null && !ReferenceEquals(prev.Cover, m.Cover)) prev.Cover.Dispose();
            if (m.Cover != null && !ReferenceEquals(prev.Cover, m.Cover)) PrewarmArt();
            AlbumAccent();
            heardMedia |= m.Present;
            SyncLyrics();
            // Announced once it actually plays
            if (m.Playing && trackToAnnounce == m.Key)
            {
                trackToAnnounce = null;
                if (!expanded) ShowToast(View.Track, 3.2, 1, false);
            }
            SyncLyricWin();
            Kick();
        }

        void SyncLyrics()
        {
            if (!mediaInfo.Present) return;
            // Island off: only window or bar lyrics
            if (islandOff && !LyricWinWanted && !BarLyricOn) return;
            // Privacy switch: no lyric lookups
            if (!settings.GetBool("lyrics.online", true))
            {
                if (lyrics == null || lyrics.Key != mediaInfo.Key) lyrics = new Lyrics { Key = mediaInfo.Key, State = LyricState.Missing };
                return;
            }
            if (lyrics != null && lyrics.Key == mediaInfo.Key && lyrics.State != LyricState.Failed) return;
            var l = lyricsSvc.Get(mediaInfo);
            if (l == null) return;
            if (lyrics == null || lyrics.Key != l.Key) { lyricIndex = lyricPrev = -1; lyricScroll.Snap(0); }
            ApplyLyricOffset(l);
            lyrics = l;
            MaybeTranslate(l);
        }

        void OnLyrics(Lyrics l)
        {
            if (l.Key != mediaInfo.Key) return;
            ApplyLyricOffset(l);
            lyrics = l;
            lyricIndex = lyricPrev = -1;
            SyncLyricWin();
            MaybeTranslate(l);
            Kick();
        }

        // Lyric picker: search off the UI thread, answer on it
        void LyricVersions(string query, Action<List<LyricVersion>> done)
        {
            System.Threading.Tasks.Task.Run(() =>
            {
                List<LyricVersion> list = null;
                try { list = LyricsService.Versions(query); }
                catch (Exception ex) { Log.Write("lyrics search: " + ex.Message); }
                Post(() => done(list));
            });
        }

        void UseLyricVersion(LyricVersion v)
        {
            var m = mediaInfo;
            if (!m.Present) return;
            System.Threading.Tasks.Task.Run(() => lyricsSvc.Use(m.Key, m.Title, m.Artist, v));
        }

        string LyricQuery() { return mediaInfo.Present ? LyricsService.DefaultQuery(mediaInfo.Title, mediaInfo.Artist) : ""; }

        bool LyricsReady { get { return lyrics != null && lyrics.Key == mediaInfo.Key && lyrics.State == LyricState.Synced; } }

        bool LyricOnIsland()
        {
            if (!settings.GetBool("lyrics", true) || !LyricsReady || !mediaInfo.Playing || LyricWinShown || BarLyricOn) return false;
            double pos = mediaInfo.Position(DateTime.UtcNow);
            int i = lyrics.IndexAt(pos);
            if (i < 0 || lyrics.Lines[i].Text.Length == 0) return false;
            // Instrumental break: back to the cover
            return !(pos > lyrics.SungUntil(i) + 2500 && lyrics.NextAt(i) - pos > 3000);
        }

        // System

        void VolumeChanged(float level, bool mute, bool first)
        {
            vol = level;
            muted = mute;
            volBar.Target = level;
            volRoller.Set(mute ? "0" : ((int)Math.Round(level * 100)).ToString());
            // Startup reading: no toast
            bool silent = first || !volKnown;
            volKnown = true;
            if (silent)
            {
                volBar.Snap(level);
                return;
            }
            if (!expanded) ShowToast(View.Volume, 1.5, 1, false, true);
            Kick();
        }

        void OnNet(NetState a, NetState b)
        {
            if (b.Captive && !a.Captive) { AskWifiLogin(b.Name); return; }
            var t = ShowToast(View.Network, 3.2, 2, false);
            if (t != null)
            {
                t.Flag = b.Online;
                if (!b.Any) { t.Title = Lang.T("Jaringan terputus"); t.Detail = a.Name; }
                else if (!b.Online) { t.Title = Lang.T("Tanpa internet"); t.Detail = b.Name; }
                else if (a.Captive || (!a.Online && a.Any && a.Name == b.Name)) { t.Title = Lang.T("Internet kembali"); t.Detail = b.Name; }
                else if (b.Wifi) { t.Title = Lang.T("Wi-Fi tersambung"); t.Detail = b.Name; }
                else { t.Title = Lang.T("Tersambung"); t.Detail = b.Name.Length > 0 ? b.Name : "LAN"; }
            }
            if (!a.Online && b.Online && tasksError != null) RefreshTasks(false);
            if (!a.Online && b.Online && sources != null) sources.Retry();
            Kick();
        }

        // Captive portal: one click to its page
        void AskWifiLogin(string ssid)
        {
            var t = ShowToast(View.Info, 12, 2, true);
            if (t == null) return;
            t.Glyph = Ink.IcoWifi;
            t.Title = Lang.T("Wi-Fi butuh login");
            t.Detail = ssid;
            // Plain http on purpose: portals intercept it
            t.Data = new Action(delegate { OpenUrl("http://www.msftconnecttest.com/redirect"); });
            Kick();
        }

        // First app in now that wasn't before
        static string Newcomer(string[] now, string[] before) { return Array.Find(now, app => Array.IndexOf(before, app) < 0); }

        void PrivacyChanged(string[] mic, string[] cam)
        {
            string joinedMic = Newcomer(mic, micHolders), joinedCam = Newcomer(cam, camHolders);
            micHolders = mic;
            camHolders = cam;
            TrackMeeting();
            // Camera news outranks the mic
            string who = joinedCam ?? joinedMic;
            var t = who != null ? ShowToast(View.Privacy, 3, 2, false) : null;
            if (t != null)
            {
                t.Title = who;
                t.Flag = joinedCam != null;
            }
            Kick();
        }

        // Messages

        void ToastsRead(UserNotificationListenerAccessStatus access, List<NotifItem> list)
        {
            toastAccess = access;
            if (list == null || !NotifOn) { Kick(); return; }
            // Removed but still undoable: keep out
            var visible = list.FindAll(n => n.Chat && !notifHidden.Contains(n.Id));
            // Toasts Windows doesn't keep stay here
            var live = new HashSet<uint>();
            foreach (var n in visible) live.Add(n.Id);
            foreach (var n in notifs)
                if (!live.Contains(n.Id) && (n.Held || !NotifSource.Kept(n.AppId)))
                {
                    n.Held = true;
                    visible.Add(n);
                }
            visible.Sort((a, b) => b.Time.CompareTo(a.Time));
            // Apps re-post the same message: keep the newest copy, toast once
            var known = new HashSet<string>();
            foreach (var n in notifs) known.Add(NotifKey(n));
            var keys = new HashSet<string>();
            visible.RemoveAll(n => !keys.Add(NotifKey(n)));
            if (visible.Count > 40) visible.RemoveRange(40, visible.Count - 40);
            // First read is history, not news
            var before = knownToastIds;
            var fresh = notifPrimed ? visible.FindAll(n => !n.Held && !before.Contains(n.Id) && !known.Contains(NotifKey(n)) && (DateTime.UtcNow - n.Time).TotalMinutes < 3) : new List<NotifItem>();
            knownToastIds = new HashSet<uint>(list.ConvertAll(n => n.Id));
            notifPrimed = true;
            // Phone copy of this message: pop once
            var pops = new List<NotifItem>();
            int added = 0;
            foreach (var n in fresh)
            {
                bool dup = SeenElsewhere(n);
                Remember(n, dup);
                if (dup)
                {
                    int twin = PhoneTwin(visible, n);
                    if (twin >= 0) visible.RemoveAt(twin);
                    continue;
                }
                added++;
                if (ShouldPop(n)) pops.Add(n);
            }
            notifs = visible;
            // Read on the phone: badge shrinks too
            bool reading = expanded && page == PageMessages;
            unread = added > 0 && reading ? 0 : Math.Min(unread, visible.Count) + added;
            if (pops.Count > 0 && !Native.DoNotDisturb()) PopNotifs(pops);
            Kick();
        }

        bool NotifShowing { get { return toast != null && toast.View == View.Notif; } }

        void PopNotifs(List<NotifItem> pops)
        {
            // Count on while the toast stays
            int stacked = NotifShowing ? notifBurst : 0;
            var vip = pops.Find(IsVip);
            // A call rings longer and passes quiet hours
            var call = pops.Find(IsCall);
            bool urgent = vip != null || call != null;
            var t = ShowToast(View.Notif, call != null ? 25 : 5.5, urgent ? 3 : 2, true);
            if (t == null) return;
            notifBurst = stacked + pops.Count;
            t.Data = call ?? vip ?? pops[0];
        }

        static string NotifKey(NotifItem n) { return n.AppId + "\n" + n.Title + "\n" + n.Body; }

        void OpenSender(NotifItem item)
        {
            // Phone items: nothing to launch here
            if (item.AppId.Length > 0 && !item.AppId.StartsWith("phone:") && item.AppId.IndexOfAny(new[] { '"', '\r', '\n' }) < 0)
            {
                var it = item;
                // The sender's chat first, the app window after
                NotifOpen.AllowSetForegroundWindow(-1);
                ThreadPool.QueueUserWorkItem(delegate
                {
                    bool chat = NotifOpen.Open(it);
                    if (chat) Thread.Sleep(400);
                    // Quoted; a stray quote can't add arguments
                    try { Process.Start("explorer.exe", "\"shell:AppsFolder\\" + it.AppId + "\""); }
                    catch (Exception ex) { Log.Write("open app: " + ex.Message); }
                });
            }
            notifs.RemoveAll(n => n.Held && n.AppId == item.AppId);
            expanded = false;
            unread = 0;
            if (NotifShowing) DismissToast();
            Kick();
        }

        // Gone here and from the Windows centre
        void DropNotifs(List<NotifItem> items)
        {
            notifs.RemoveAll(items.Contains);
            unread = Math.Min(unread, notifs.Count);
            Kick();
            // Held copies live only in Tepi
            var ids = items.FindAll(n => !n.Held).ConvertAll(n => n.Id);
            System.Threading.Tasks.Task.Run(() =>
            {
                ids.ForEach(DropFromCentre);
                notifWatcher.Refresh();
            });
        }

        static void DropFromCentre(uint id)
        {
            try { NotifSource.Remove(id); }
            catch (Exception ex) { Log.Write("notif remove: " + ex.Message); }
        }

        // Agents

        void StartAgents()
        {
            string token = settings.Get("agent.token", "");
            if (token.Length < 24)
            {
                var bytes = new byte[24];
                using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
                token = BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
                settings.Set("agent.token", token);
                // New installs: a port nobody can guess
                if (!settings.Has("agent.port")) settings.Set("agent.port", AgentHub.FreePort());
                settings.Save();
            }
            // Sessions from before a restart, then the hooks
            RestoreSessions();
            StartHub();
            AgentSetup.Refresh();
            CheckLinks();
            LogQuota("codex");
            LogQuota("copilot");
            if (settings.GetBool("phone", false)) StartPhone();
        }

        PhoneLink phone;

        // LAN listener for the Android app; off by default
        void StartPhone()
        {
            if (phone != null) return;
            phone = new PhoneLink();
            phone.Decided += (id, d, whole, similar) => Post(() => PhoneAnswer(id, d, whole, similar));
            phone.Replied += (id, req) => Post(() => PhoneReply(id, req));
            phone.DoneReplied += (id, text) => Post(() => PhoneDoneReply(id, text));
            phone.Queued += (session, text) => Post(() => PhoneQueue(session, text));
            phone.QueueCancelled += id => Post(() => PhoneQueueCancel(id));
            // Protocol 5: answered on the phone thread from a snapshot, the transcript read-only
            chatOn = settings.GetBool("agent.chat", true);
            phone.ChatAsked = PhoneChat;
            phone.Paired += () => Post(() => { ShowOk(IcoPhone, Lang.T("HP tersambung"), phone.Device, true); PublishPhone(); });
            WirePhone();
            phone.Start(settings.GetInt("phone.port", 0));
            if (phone.Port > 0 && settings.GetInt("phone.port", 0) != phone.Port) { settings.Set("phone.port", phone.Port); settings.Save(); }
            PublishPhone();
            StartRelay();
            if (Array.IndexOf(tabs, PagePhone) < 0) SetLayout("panel.tabs", TabIds(tabs) + ",phone");
            ApplyClips();
        }

        void StopPhone()
        {
            if (phone == null) return;
            StopRelay();
            ReleaseHolds(null);
            phone.Stop();
            phone = null;
            ApplyClips();
            if (Array.IndexOf(tabs, PagePhone) >= 0 && tabs.Length > 1)
            {
                var list = new List<int>(tabs);
                list.Remove(PagePhone);
                SetLayout("panel.tabs", TabIds(list));
            }
        }

        PhoneRelay phoneRelay;

        // Relay: phone reaches the laptop from any network; off by default
        void StartRelay()
        {
            if (phone == null || phoneRelay != null || !settings.GetBool("phone.relay.on", false)) return;
            string url = settings.Get("phone.relay", PhoneRelay.DefaultUrl).Trim();
            if (url.Length == 0) { Log.Write("phone relay: alamat relay belum diisi"); return; }
            if (!PhoneRelay.UrlOk(url)) { Log.Write("phone relay: alamat tidak sah"); return; }
            var r = new PhoneRelay(phone, url, RelaySecret());
            phoneRelay = r;
            phone.RelayBase = r.Base;
            r.Changed += () => Post(() => { if (prefs != null && !prefs.IsDisposed) prefs.RelayStatus(); });
            r.Start();
        }

        void StopRelay()
        {
            if (phoneRelay == null) return;
            phoneRelay.Stop();
            phoneRelay = null;
            if (phone != null) phone.RelayBase = null;
        }

        // Setting changed: start over with the new one
        internal void ApplyRelay()
        {
            StopRelay();
            StartRelay();
        }

        // 32 random bytes, kept on this laptop only (DPAPI); its hash is the relay id
        string RelaySecret()
        {
            string saved = settings.Get("phone.relay.secret", "");
            if (saved.Length > 0)
            {
                try { return System.Text.Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(saved), null, DataProtectionScope.CurrentUser)); }
                catch (Exception ex) { Log.Write("phone relay secret: " + ex.Message); }
            }
            var b = new byte[32];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(b);
            string secret = Convert.ToBase64String(b);
            settings.Set("phone.relay.secret", Convert.ToBase64String(ProtectedData.Protect(System.Text.Encoding.UTF8.GetBytes(secret), null, DataProtectionScope.CurrentUser)));
            settings.Save();
            return secret;
        }

        // Cut requests are never allowed remotely
        void PhoneAnswer(int id, string decision, bool whole, bool similar)
        {
            var a = approvals.Find(x => x.Id == id);
            if (a == null) return;
            // Old phone "Allow" on a question: never an empty submit, the terminal asks
            if (a.Kind == "question" && decision == "allow") { Decide(a, null); return; }
            if (decision == "allow" && PhoneCut(a, whole)) return;
            if (decision == "allow" && similar && a.Similar != null) AllowSimilar(a);
            else Decide(a, decision);
        }

        // Protocol 2: answers, plan approval or feedback, back to terminal
        void PhoneReply(int id, Dictionary<string, object> req)
        {
            var a = approvals.Find(x => x.Id == id);
            if (a == null) return;
            if (Json.Str(req, "terminal") == "True") { Decide(a, null); return; }
            if (a.Kind == "question")
            {
                var answers = AgentAsk.FromPhone(a, Json.Obj(req, "answers"));
                if (answers != null) Decide(a, "allow", answers);
            }
            else if (a.Kind == "plan")
            {
                // Approve only what the phone could show whole
                if (Json.Str(req, "approve") == "True") { if (!a.Truncated && a.Plan.Length <= AgentAsk.PlanPhoneMax) Decide(a, "allow"); }
                else Decide(a, "deny", null, AgentAsk.CleanFeedback(Json.Str(req, "feedback")));
            }
        }

        // Its confirmation prints 120 characters
        const int PhoneDetail = 1500, PhoneShown = 120, PhoneRows = 4, PhoneCols = 36;

        // Phone shows only part
        static bool PhoneCut(Approval a, bool whole = false) { return a.Truncated || a.Detail.Length > PhoneDetail || (!whole && (a.Line.Length > PhoneShown || PhoneWrap(a.Line) > PhoneRows)); }

        // Rows on its narrowest card
        static int PhoneWrap(string line)
        {
            int rows = 1, at = 0;
            foreach (var word in line.Split(' '))
            {
                if (at > 0 && at + 1 + word.Length > PhoneCols) { rows++; at = 0; }
                at += word.Length + (at > 0 ? 1 : 0);
                for (; at > PhoneCols; at -= PhoneCols) rows++;
            }
            return rows;
        }

        // File changes: place and size; others: everything
        static string PhoneLine(string tool, Dictionary<string, object> input, string detail)
        {
            if (tool == "Edit" || tool == "Write" || tool == "MultiEdit" || tool == "NotebookEdit") return Fmt.OneLine(detail.Split('\n')[0], 300);
            // A new line stays visible
            string all = Fmt.OneLine(detail.Trim().Replace("\n", " ¶ "), 300), key = AgentHub.Describe(tool, input);
            if (tool.StartsWith("mcp__")) return all == "{}" ? key : key + " " + all;
            return all.Length == 0 || (input != null && input.Count == 1 && input.ContainsValue(key)) ? Fmt.Visible(key) : all;
        }

        // Approvals and sessions for the phone, JSON
        void PublishPhone()
        {
            if (phone == null) return;
            var list = new List<object>();
            foreach (var a in approvals)
            {
                // Old phones: a question is read-only there (cut), Deny still works
                bool question = a.Kind == "question";
                var o = new Dictionary<string, object> {
                    { "id", a.Id }, { "agent", a.Agent }, { "project", a.Project }, { "tool", a.Tool }, { "key", Fmt.OneLine(a.Line.Length > 0 ? a.Line : a.Key, 300) },
                    { "note", a.Note }, { "detail", a.Detail.Length > PhoneDetail ? a.Detail.Substring(0, PhoneDetail) + "…" : a.Detail },
                    { "flags", new List<object>(a.Flags) }, { "truncated", question || PhoneCut(a) }, { "cut", question || PhoneCut(a, true) }, { "risk", a.Risk ?? "" } };
                AgentAsk.Phone(a, o);
                // Protocol 3: "allow similar" offered, with what it covers
                if (!a.Rich && !a.Truncated && a.Risk == null && a.Similar != null) o["similar"] = Similar.Label(a.Similar);
                list.Add(o);
            }
            var ss = new List<object>();
            foreach (var s in sessions.Values)
                if (s.State != AgentState.Ended)
                {
                    // Protocol 4: handle, agent, commands (Claude Code only), queue oldest first
                    var o = new Dictionary<string, object> { { "project", s.Project }, { "state", PhoneState(s) }, { "activity", PhoneActivity(s) }, { "similar", SimilarJson(s) },
                        { "id", s.Handle }, { "agent", AgentAdapters.Label(s.Agent) }, { "commands", TakesCommands(s) }, { "queue", QueueJson(s) } };
                    // Protocol 5: wait held/idle
                    WaitJson(s, o);
                    ss.Add(o);
                }
            PublishChatFiles();
            // Protocol 5: replyOn (a Stop can wait for the phone), chatOn (chat history on request)
            phone.Publish(Json.Encode(new Dictionary<string, object> { { "pv", AgentAsk.Protocol }, { "approvals", list }, { "sessions", ss }, { "finished", FinishedJson() }, { "queueOn", agentQueue.On },
                { "replyOn", settings.GetBool("agent.reply", false) }, { "chatOn", chatOn } }));
        }

        void StartHub()
        {
            hub = new AgentHub(settings.GetInt("agent.port", 47821), settings.Get("agent.token", ""), settings.GetInt("agent.wait", 110));
            hub.Received += ev => Post(() => OnHook(ev));
            hub.Expired += a => Post(() => DropApproval(a));
            hub.HoldEnded += h => Post(() => HoldOver(h));
            hub.HoldAsks = settings.GetBool("agent.ask.pre", true);
            // Off until chosen: a held Stop keeps the terminal waiting
            hub.ReplyOn = settings.GetBool("agent.reply", false);
            hub.ReplyWait = AgentReply.Wait(settings.GetInt("agent.reply.wait", AgentReply.WaitDefault));
            // On by default: commands come only from the paired phone, after its fingerprint or lock
            agentQueue.On = settings.GetBool("agent.queue", true);
            hub.Queue = agentQueue;
            hub.Scripts = OnScript;
            hub.Start();
        }

        bool hooksOn;
        int hookProfiles;

        bool HooksInstalled()
        {
            try
            {
                hooksOn = HookSetup.Installed(hub.Port);
                hookProfiles = HookSetup.Profiles().Count;
            }
            catch (Exception ex) { Log.Write("hook check: " + ex.Message); hooksOn = false; }
            return hooksOn;
        }

        // Applies to new Claude Code sessions
        void ToggleHooks()
        {
            try
            {
                if (HooksInstalled())
                {
                    HookSetup.Remove(hub.Port);
                    QuotaFollowHooks(false);
                    HooksInstalled();
                    ShowInfo(Ink.IcoTerminal, Lang.T("Claude Code dilepas"), Lang.T("hook Tepi dihapus"), true);
                    CheckLinks();
                    return;
                }
                string err = HookSetup.Install(hub.Port, settings.Get("agent.token", ""));
                if (err == null) QuotaFollowHooks(true);
                HooksInstalled();
                if (err != null) ShowFail(Ink.IcoTerminal, Lang.T("Belum terhubung"), err, true);
                else ShowOk(Ink.IcoTerminal, Lang.T("Claude Code terhubung"), hookProfiles + Lang.T(" profil · berlaku di sesi baru"), true);
            }
            catch (Exception ex)
            {
                Log.Write("hook setup: " + ex);
                ShowFail(Ink.IcoTerminal, Lang.T("Belum terhubung"), Fmt.OneLine(ex.Message, 60), true);
            }
            CheckLinks();
        }

        string linked = "";

        // Agent names with hooks in place
        void CheckLinks()
        {
            var names = new List<string>();
            if (HooksInstalled()) names.Add("Claude Code");
            foreach (var id in AgentSetup.Ids)
            {
                try { if (AgentSetup.Installed(id)) names.Add(AgentSetup.Label(id)); }
                catch (Exception ex) { Log.Write("agent check: " + ex.Message); }
            }
            linked = string.Join(", ", names);
        }

        // Applies to that agent's new sessions
        void ToggleAgent(string id)
        {
            string name = AgentSetup.Label(id);
            try
            {
                if (AgentSetup.Installed(id))
                {
                    AgentSetup.Remove(id);
                    ShowInfo(Ink.IcoTerminal, name + Lang.T(" dilepas"), Lang.T("hook Tepi dihapus"), true);
                }
                else
                {
                    string err = AgentSetup.Install(id);
                    if (err != null) ShowFail(Ink.IcoTerminal, Lang.T("Belum terhubung"), err, true);
                    else ShowOk(Ink.IcoTerminal, Lang.F("{0} terhubung", name), Lang.T(AgentKinds.Find(id).Note), true);
                }
            }
            catch (Exception ex)
            {
                Log.Write("agent setup: " + ex);
                ShowFail(Ink.IcoTerminal, Lang.T("Belum terhubung"), Fmt.OneLine(ex.Message, 60), true);
            }
            CheckLinks();
        }

        AgentSession SessionFor(HookEvent ev)
        {
            AgentSession s;
            if (!sessions.TryGetValue(ev.SessionId, out s))
            {
                s = new AgentSession { Id = ev.SessionId, StartedUtc = DateTime.UtcNow, State = AgentState.Ready };
                sessions[ev.SessionId] = s;
            }
            string cwd = Json.Str(ev.Data, "cwd");
            if (cwd.Length > 0)
            {
                s.Cwd = cwd;
                string name = AgentHub.LastPart(cwd);
                s.Project = name.Length > 0 ? name : cwd;
            }
            string transcript = Json.Str(ev.Data, "transcript_path");
            string profile = AgentHub.ProfileOf(transcript);
            if (profile.Length > 0 || s.Profile.Length == 0) s.Profile = profile;
            if (SessionStore.LocalFile(transcript)) s.Transcript = transcript;
            // A hook: the session is live again
            s.Dormant = false;
            s.LastUtc = DateTime.UtcNow;
            return s;
        }

        // Failed event must not strand agent
        void OnHook(HookEvent ev)
        {
            try { OnHookCore(ev); PublishPhone(); MarkSessions(); }
            catch (Exception ex)
            {
                Log.Write("hook event " + ev.Name + ": " + ex);
                if (ev.Hold != null) ev.Hold.Answer(null);
                if (ev.Approval != null)
                {
                    ev.Approval.Answer(null);
                    approvals.Remove(ev.Approval);
                }
                Kick();
            }
        }

        void OnHookCore(HookEvent ev)
        {
            if (ev.Agent == "plugin") { if (Json.Str(ev.Data, "hook_event_name") == "Run") OnRun(ev); else OnPlugin(ev); return; }
            if (ev.Agent == "usage") { OnUsage(ev); return; }
            if ((ev.Agent != "claude" && !AgentAdapters.Normalize(ev)) || ev.SessionId.Length == 0)
            {
                if (ev.Approval != null) ev.Approval.Answer(null);
                if (ev.Hold != null) ev.Hold.Answer(null);
                return;
            }
            var s = SessionFor(ev);
            s.Agent = ev.Agent;
            if (ev.Agent != "claude") s.Profile = AgentAdapters.Label(ev.Agent);
            if (ev.Window != IntPtr.Zero) s.Window = ev.Window;
            if (ev.Pid > 0 && (s.Pid == 0 || ev.Window != IntPtr.Zero)) s.Pid = ev.Pid;
            var input = Json.Obj(ev.Data, "tool_input");
            string tool = Json.Str(ev.Data, "tool_name");
            switch (ev.Name)
            {
                case "SessionStart":
                    s.State = AgentState.Ready;
                    s.Activity = Lang.T("Siap");
                    break;
                case "UserPromptSubmit":
                    SettleApprovals(s.Id, null, null);
                    // Typed at the terminal: no phone conversation now
                    s.PhoneChain = false;
                    s.State = AgentState.Working;
                    s.TurnStartedUtc = DateTime.UtcNow;
                    s.Tool = "";
                    s.Activity = Lang.T("Berpikir");
                    s.Failed = false;
                    s.TurnFiles.Clear();
                    s.TurnCommands = s.TurnFailed = 0;
                    break;
                case "PreToolUse":
                    s.State = AgentState.Working;
                    s.Tool = tool;
                    s.Activity = AgentHub.Describe(tool, input);
                    // Codex has no PostToolUse hook here
                    if (AgentKinds.TallyPre(ev.Agent)) { Tally(s, tool, input); TakePlan(s, tool, input); }
                    // Question or plan held at PreToolUse
                    if (ev.Approval != null) TakeApproval(ev, s, tool, input);
                    break;
                case "PostToolUse":
                case "PostToolUseFailure":
                    if (ev.Name == "PostToolUse") { Tally(s, tool, input); TakePlan(s, tool, input); }
                    else if (tool == "Bash" || tool == "PowerShell") s.TurnFailed++;
                    SettleApprovals(s.Id, tool, AgentHub.Describe(tool, input));
                    if (s.State == AgentState.Waiting)
                    {
                        s.State = AgentState.Working;
                        s.Activity = AgentHub.Describe(tool, input);
                    }
                    break;
                case "PermissionRequest":
                    TakeApproval(ev, s, tool, input);
                    break;
                case "Notification":
                    if (Json.Str(ev.Data, "notification_type") == "permission_prompt" && !HasApproval(s.Id))
                    {
                        s.State = AgentState.Waiting;
                        s.Activity = Lang.T("Menunggu izin di terminal");
                        PulseAgents(2);
                    }
                    break;
                case "Stop":
                case "StopFailure":
                    SettleApprovals(s.Id, null, null);
                    // Queued on the phone while this Stop was on its way: the held hook takes it now
                    if (ev.Delivered == null && ev.Hold != null)
                    {
                        var late = agentQueue.Next(s.Id);
                        // Hold already closed: it never reached the agent, so it waits again (was lost before)
                        if (late != null) { if (ev.Hold.Answer(late.Text)) ev.Delivered = late.Text; else agentQueue.Unsend(late.Id); }
                    }
                    // A command from the phone went back at this Stop: the agent keeps going
                    if (ev.Delivered != null)
                    {
                        s.LastMessage = Fmt.OneLine(Json.Str(ev.Data, "last_assistant_message"), 600);
                        QueueDelivered(ev, s);
                        break;
                    }
                    s.State = AgentState.Done;
                    if (ev.Agent == "codex" || ev.Agent == "copilot") LogQuota(ev.Agent);
                    s.Failed = ev.Name == "StopFailure";
                    s.LastMessage = Fmt.OneLine(Json.Str(ev.Data, "last_assistant_message"), 600);
                    // Phone card; a held Stop is answered in there
                    AgentFinished(ev, s);
                    SoundCue(s.Failed ? CueFail : CueDone);
                    PulseAgents(s.Failed ? 3 : 1);
                    var t = ShowToast(View.Done, 6, 2, false);
                    if (t != null) t.Data = s;
                    break;
                case "SessionEnd":
                    SettleApprovals(s.Id, null, null);
                    ReleaseHolds(s.Id);
                    agentQueue.Clear(s.Id);
                    s.Similar.Clear();
                    s.State = AgentState.Ended;
                    // Not stored, and never found again on disk
                    endedIds[s.Id] = DateTime.UtcNow;
                    break;
            }
            AgentKick();
        }

        void TakeApproval(HookEvent ev, AgentSession s, string tool, Dictionary<string, object> input)
        {
            var a = ev.Approval;
            a.Agent = AgentAdapters.Label(ev.Agent);
            a.Project = s.Project;
            a.Profile = s.Profile;
            a.Tool = tool;
            if (a.Rich) FillAsk(a);
            else FillApproval(a, tool, input);
            a.Key = AgentHub.Describe(tool, input);
            // Questions and plans are never trusted ahead
            if (!a.Rich && !a.Truncated && a.Risk == null && (s.Trusted.Contains(a.Trust) || Similar.Live(s.Similar, a.Similar, DateTime.UtcNow)))
            {
                a.Answer("allow");
                s.State = AgentState.Working;
                s.Tool = tool;
                s.Activity = a.Key;
                return;
            }
            approvals.Add(a);
            SoundCue(CueAsk);
            s.State = AgentState.Waiting;
            s.Tool = tool;
            s.Activity = a.Key;
            expanded = false;
            if (!Anim.Reduced) topGap.Velocity += 90;
        }

        // Questions: summary for old phones; plans: the plan to read
        static void FillAsk(Approval a)
        {
            a.Flags.Clear();
            a.Risk = null;
            a.Diff = null;
            if (a.Kind == "question")
            {
                int n = a.Questions.Count;
                a.Note = n > 1 ? Lang.F("{0} pertanyaan", n) : "";
                a.Detail = Fmt.Visible(AgentAsk.Summary(a));
                a.Truncated = false;
                a.Line = Fmt.OneLine(a.Questions[0].Question, 300);
                return;
            }
            string plan = a.Plan.Trim();
            a.Note = Lang.F("{0} baris", LineCount(plan));
            // Island scrolls up to the cap; longer: read in the terminal
            a.Truncated = plan.Length > PlanMax;
            a.Detail = Fmt.Visible(a.Truncated ? plan.Substring(0, PlanMax) + "…" : plan);
            a.Line = Fmt.OneLine(plan.Split('\n')[0].TrimStart('#', ' '), 300);
        }

        const int PlanMax = 30000;

        // Everything that will run or be written
        // Counts behind the session summary
        static void Tally(AgentSession s, string tool, Dictionary<string, object> input)
        {
            if (tool == "Bash" || tool == "PowerShell") { s.Commands++; s.TurnCommands++; }
            else if (tool == "Edit" || tool == "Write" || tool == "MultiEdit" || tool == "NotebookEdit")
            {
                string f = Json.Str(input, "file_path");
                if (f.Length == 0) f = Json.Str(input, "notebook_path");
                if (f.Length > 0) { s.Files.Add(f.ToLowerInvariant()); s.TurnFiles.Add(f.ToLowerInvariant()); }
            }
        }

        string Summary(AgentSession s, DateTime now)
        {
            var parts = new List<string>();
            int min = Math.Max(0, (int)(now - s.StartedUtc).TotalMinutes);
            // Working already says how long: no second clock
            if (s.State != AgentState.Working)
                parts.Add(Lang.T("sesi ") + (min < 1 ? Lang.T("baru") : min < 60 ? min + Lang.T(" mnt") : (min / 60) + Lang.T(" j ") + (min % 60) + Lang.T(" mnt")));
            if (s.Files.Count > 0) parts.Add(s.Files.Count + Lang.T(" berkas"));
            if (s.Commands > 0) parts.Add(s.Commands + Lang.T(" perintah"));
            int similar = SimilarLeft(s);
            if (similar > 0) parts.Add(Lang.F("izin sejenis {0} mnt", similar));
            string queued = QueueNote(s);
            if (queued.Length > 0) parts.Add(queued);
            return string.Join(" · ", parts);
        }

        // Bring the session's terminal forward
        bool FocusTerminal(AgentSession s)
        {
            if (s == null) return false;
            // At the laptop now: a Stop held for the phone ends
            ReleaseHolds(s.Id);
            if (!TerminalFinder.Focus(s.Window))
            {
                s.Window = TerminalFinder.ForPid(s.Pid);
                if (!TerminalFinder.Focus(s.Window)) return false;
            }
            expanded = false;
            if (toast != null && toast.View == View.Done) DismissToast();
            Kick();
            return true;
        }

        // Shown text, flags, and the "Always" key
        static void FillApproval(Approval a, string tool, Dictionary<string, object> input)
        {
            a.Note = Fmt.Visible(Fmt.OneLine(Json.Str(input, "description"), 160));
            if (a.Note.Length == 0) a.Note = ChangeSummary(tool, input);
            a.Trust = Json.Sha256(tool + "\n" + Json.Canonical(input));
            a.Similar = Similar.Pattern(tool, input);
            a.Risk = AgentRisk.Of(tool, input);
            a.Flags.Clear();
            if (input != null && (tool == "Bash" || tool == "PowerShell"))
                foreach (var kv in input)
                {
                    if (kv.Key == "command" || kv.Key == "description") continue;
                    string v = Convert.ToString(kv.Value, System.Globalization.CultureInfo.InvariantCulture) ?? "";
                    if (kv.Key == "run_in_background") { if (v == "True") a.Flags.Add(Lang.T("jalan di latar")); }
                    else if (kv.Key == "dangerouslyDisableSandbox") { if (v == "True") a.Flags.Add(Lang.T("tanpa sandbox")); }
                    else if (kv.Key == "timeout") a.Flags.Add(Lang.F("batas {0}", Duration(TimeSpan.FromMilliseconds(Json.Num(input, "timeout", 0)))));
                    else a.Flags.Add(kv.Key + ": " + Fmt.Visible(Fmt.OneLine(v, 40)));
                }
            a.Diff = DiffBuilder.For(tool, input);
            string d = Detail(tool, input);
            // Long plain text: terminal shows it whole
            a.Truncated = d.Length > 8000 && a.Diff == null;
            a.Detail = Fmt.Visible(a.Truncated ? d.Substring(0, 8000) + "…" : d);
            a.Line = PhoneLine(tool, input, a.Detail);
        }

        static string Detail(string tool, Dictionary<string, object> input)
        {
            if (input == null) return "";
            string d = Plain(input, "command");
            if (tool != "Bash" && tool != "PowerShell") d = null;
            string path = Plain(input, "file_path");
            if (d == null && path != null)
            {
                if (tool == "Edit")
                    d = path + (Json.Str(input, "replace_all") == "True" ? Lang.T(" · semua kemunculan") : "") + "\n" +
                        Prefix("- ", Plain(input, "old_string")) + "\n" + Prefix("+ ", Plain(input, "new_string"));
                else if (tool == "MultiEdit")
                {
                    var sb = new System.Text.StringBuilder(path);
                    var edits = Json.Arr(input, "edits");
                    for (int i = 0; i < edits.Length; i++)
                    {
                        var e = edits[i] as Dictionary<string, object>;
                        if (e == null) continue;
                        sb.Append("\n@@ ").Append(i + 1).Append('/').Append(edits.Length).Append(Json.Str(e, "replace_all") == "True" ? Lang.T(" · semua kemunculan") : "");
                        sb.Append('\n').Append(Prefix("- ", Plain(e, "old_string"))).Append('\n').Append(Prefix("+ ", Plain(e, "new_string")));
                    }
                    d = sb.ToString();
                }
                else if (tool == "Write") d = path + "\n" + (Plain(input, "content") ?? "");
                else if (tool == "Read") d = path;
            }
            if (d == null && tool == "NotebookEdit")
                d = Json.Str(input, "notebook_path") + " · " + Json.Str(input, "edit_mode") + " " + Json.Str(input, "cell_id") + "\n" + Json.Str(input, "new_source");
            if (d == null && tool == "WebFetch") d = Plain(input, "url");
            if (d == null) d = Json.Encode(input);
            return d.Replace("\r", "");
        }

        static string Plain(Dictionary<string, object> input, string key)
        {
            object v;
            return input.TryGetValue(key, out v) ? v as string : null;
        }

        static string Prefix(string mark, string text)
        {
            return mark + (text ?? "").Replace("\r", "").Replace("\n", "\n" + mark);
        }

        // Size note beside the tool name
        static string ChangeSummary(string tool, Dictionary<string, object> input)
        {
            if (input == null) return "";
            if (tool == "Edit")
                return Lang.T("ganti ") + LineCount(Json.Str(input, "old_string")) + Lang.T(" baris jadi ") + LineCount(Json.Str(input, "new_string")) + Lang.T(" baris");
            if (tool == "Write") return Lang.T("tulis ") + LineCount(Json.Str(input, "content")) + Lang.T(" baris");
            if (tool == "MultiEdit") return Json.Arr(input, "edits").Length + Lang.T(" perubahan");
            if (tool == "NotebookEdit") return Lang.T("ubah sel notebook");
            return "";
        }

        static int LineCount(string s) { return s.Length == 0 ? 0 : s.Split('\n').Length; }

        bool HasApproval(string sessionId) { return approvals.Exists(a => a.SessionId == sessionId); }

        // Later event: answered in terminal
        void SettleApprovals(string sessionId, string tool, string described)
        {
            for (int i = approvals.Count - 1; i >= 0; i--)
            {
                var a = approvals[i];
                if (a.SessionId != sessionId) continue;
                if (tool != null && (a.Tool != tool || a.Key != described)) continue;
                a.Answer(null);
                approvals.RemoveAt(i);
            }
        }

        // Allow now and every identical request in this session
        void AllowAlways(Approval a)
        {
            if (a.Truncated || a.Risk != null) return;
            AgentSession s;
            if (sessions.TryGetValue(a.SessionId, out s)) s.Trusted.Add(a.Trust);
            Decide(a, "allow");
        }

        void Decide(Approval a, string decision, Dictionary<string, string> answers = null, string feedback = null)
        {
            a.Answer(decision, answers, feedback);
            approvals.Remove(a);
            PublishPhone();
            AgentSession s;
            if (sessions.TryGetValue(a.SessionId, out s) && !HasApproval(s.Id))
            {
                s.State = decision == null ? AgentState.Waiting : AgentState.Working;
                if (decision == null) s.Activity = Lang.T("Menunggu izin di terminal");
            }
            Kick();
        }

        void DropApproval(Approval a)
        {
            approvals.Remove(a);
            PublishPhone();
            Kick();
        }

        void ReleaseApprovals()
        {
            foreach (var a in approvals) a.Answer(null);
            approvals.Clear();
        }

        AgentSession BusySession()
        {
            AgentSession best = null;
            foreach (var s in sessions.Values)
                if ((s.State == AgentState.Working || s.State == AgentState.Waiting) && (best == null || s.LastUtc > best.LastUtc)) best = s;
            return best;
        }

        int BusyCount()
        {
            int n = 0;
            foreach (var s in sessions.Values) if (s.State == AgentState.Working || s.State == AgentState.Waiting) n++;
            return n;
        }

        List<AgentSession> SortedSessions()
        {
            var list = new List<AgentSession>(sessions.Values);
            list.Sort((a, b) =>
            {
                int ra = Rank(a.State), rb = Rank(b.State);
                return ra != rb ? ra.CompareTo(rb) : b.LastUtc.CompareTo(a.LastUtc);
            });
            return list;
        }

        static int Rank(AgentState s)
        {
            return s == AgentState.Waiting ? 0 : s == AgentState.Working ? 1 : s == AgentState.Done ? 2 : s == AgentState.Ready ? 3 : 4;
        }

        // Kulia

        void RefreshTasks(bool manual)
        {
            if (manual) refreshAsked = 1;
            if (kuliaLoading || kulia == null || !kulia.SignedIn) return;
            kuliaLoading = true;
            Kick();
            ThreadPool.QueueUserWorkItem(delegate
            {
                string err, schedErr = null;
                List<KuliaTask> list;
                List<ClassSlot> sched = null;
                try { list = kulia.Feed(out err); }
                catch (Exception ex) { Log.Write("kulia feed: " + ex.Message); list = null; err = "Kulia sedang bermasalah · dicoba lagi otomatis"; }
                try { if (list != null) sched = kulia.Schedule(out schedErr); }
                catch (Exception ex) { Log.Write("kulia schedule: " + ex.Message); schedErr = "Jadwal gagal dimuat"; }
                Post(() =>
                {
                    kuliaLoading = false;
                    // Signed out meanwhile: drop the result
                    if (!kulia.SignedIn) { MergeSources(); Kick(); return; }
                    if (list != null) { kuliaTasks = list; tasksError = null; tasksAtUtc = DateTime.UtcNow; }
                    if (sched != null) { kuliaClasses = sched; classesError = null; }
                    else if (list != null) classesError = schedErr;
                    else tasksError = err;
                    nextTasksUtc = DateTime.UtcNow.AddMinutes(list != null ? 10 : 2);
                    MergeSources();
                    Kick();
                });
            });
        }

        void OpenLogin()
        {
            if (kulia == null || !kulia.Configured)
            {
                ShowWarn(Ink.IcoLock, Lang.T("Kulia belum diatur"), Lang.T("kulia.url / kulia.key kosong"), true);
                return;
            }
            expanded = false;
            Kick();
            using (var f = new KuliaLogin(kulia))
            {
                if (f.ShowDialog() != DialogResult.OK) return;
            }
            kuliaTasks = null;
            kuliaClasses = null;
            tasksError = null;
            MergeSources();
            RefreshTasks(false);
            ShowOk('\0', Lang.T("Kulia tersambung"), kulia.Email, true);
        }

        void SignOutKulia()
        {
            var k = kulia;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { k.SignOut(); } catch (Exception ex) { Log.Write("kulia signout: " + ex.Message); }
                Post(Kick);
            });
            kuliaTasks = null;
            kuliaClasses = null;
            tasksError = null;
            classesError = null;
            MergeSources();
            Kick();
        }

        void MarkDone(KuliaTask task)
        {
            if (task.ReadOnly) return;
            if (task.Source != "kulia") { CloseExternal(task); return; }
            string old = task.Status;
            task.Status = "selesai";
            if (tasks != null) tasks.Remove(task);
            Kick();
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok;
                try { ok = kulia.SetStatus(task, "selesai"); }
                catch (Exception ex) { Log.Write("kulia status: " + ex.Message); ok = false; }
                Post(() =>
                {
                    if (ok) TaskFinished(task);
                    else
                    {
                        task.Status = old;
                        ShowFail(Ink.IcoLock, Lang.T("Gagal tersimpan di Kulia"), task.Title, true);
                        RefreshTasks(false);
                    }
                });
            });
        }

        KuliaTask SoonTask()
        {
            if (tasks == null) return null;
            var now = DateTime.UtcNow;
            // Date-only tasks have no countdown
            foreach (var t in tasks)
                if (!t.DateOnly && t.DeadlineUtc > now && (t.DeadlineUtc - now).TotalHours <= 6) return t;
            return null;
        }

        void CheckDeadlines(DateTime now)
        {
            if (tasks == null) return;
            foreach (var t in tasks)
            {
                double mins = (t.DeadlineUtc - now).TotalMinutes;
                if (t.DateOnly || mins <= 0 || mins > 60 || warnedTasks.Contains(t.Id)) continue;
                warnedTasks.Add(t.Id);
                var ts = ShowToast(View.Deadline, 8, 3, false);
                if (ts != null) ts.Data = t;
                break;
            }
        }

        // Web links only; a path would run
        internal static void OpenUrl(string url)
        {
            Uri u;
            if (!Uri.TryCreate(url, UriKind.Absolute, out u) || (u.Scheme != Uri.UriSchemeHttps && u.Scheme != Uri.UriSchemeHttp)) return;
            try { ShellApp.Open(u.AbsoluteUri); } catch (Exception ex) { Log.Write("open url: " + ex.Message); }
        }
    }
}
