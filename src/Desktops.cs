using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace Tepi
{
    // Virtual desktops: which one shows, from registry change events
    sealed class DeskWatch : IDisposable
    {
        [ComImport, Guid("a5cd92ff-29be-454c-8d04-d82879fb3f1b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IVirtualDesktopManager
        {
            [PreserveSig] int IsWindowOnCurrentVirtualDesktop(IntPtr hwnd, out int onCurrent);
            [PreserveSig] int GetWindowDesktopId(IntPtr hwnd, out Guid id);
            [PreserveSig] int MoveWindowToDesktop(IntPtr hwnd, ref Guid id);
        }

        [ComImport, Guid("aa509086-5ca9-4c25-8f95-589d3c07b48a")]
        class VirtualDesktopManagerObject { }

        const string Explorer = @"Software\Microsoft\Windows\CurrentVersion\Explorer";
        const string MainPath = Explorer + @"\VirtualDesktops";
        const int NotifyName = 0x1, NotifyValue = 0x4;

        readonly Action<Action> post;
        readonly int home = Thread.CurrentThread.ManagedThreadId;
        RegistryKey main, session, parent;
        AutoResetEvent signal;
        RegisteredWaitHandle wait;
        volatile bool stopped;
        IVirtualDesktopManager vdm;
        Guid[] ids = new Guid[0];
        Guid current;
        // Windows change desktop shortly after the switch
        static readonly int[] SettleMs = { 150, 500 };
        System.Windows.Forms.Timer settle;
        int settleAt;

        public event Action Changed, Settled;
        public bool Settling { get { return settle != null; } }

        // Posts back to the UI thread
        public DeskWatch(Action<Action> post) { this.post = post; }

        public int Count { get { return Math.Max(1, ids.Length); } }
        public int Index { get { int i = Array.IndexOf(ids, current); return i < 0 ? 0 : i; } }
        public Guid Current { get { return current; } }

        public void Start()
        {
            signal = new AutoResetEvent(false);
            OpenKeys();
            Arm();
            Read();
        }

        // Read once, nothing watched
        public void Look()
        {
            OpenKeys();
            Read();
        }

        void OpenKeys()
        {
            if (main == null) main = Open(MainPath);
            if (session == null) session = Open(Explorer + @"\SessionInfo\" + Process.GetCurrentProcess().SessionId + @"\VirtualDesktops");
            // No desktops key yet: wait for it to appear
            if (main == null && parent == null) parent = Open(Explorer);
            else if (main != null && parent != null) { parent.Dispose(); parent = null; }
        }

        static RegistryKey Open(string path)
        {
            try { return Registry.CurrentUser.OpenSubKey(path); }
            catch (Exception) { return null; }
        }

        // One-shot notifications, armed again after each
        void Arm()
        {
            if (stopped) return;
            try
            {
                if (main != null) Native.RegNotifyChangeKeyValue(main.Handle, false, NotifyValue, signal.SafeWaitHandle, true);
                if (session != null) Native.RegNotifyChangeKeyValue(session.Handle, false, NotifyValue, signal.SafeWaitHandle, true);
                if (parent != null) Native.RegNotifyChangeKeyValue(parent.Handle, false, NotifyName, signal.SafeWaitHandle, true);
                if (wait != null) wait.Unregister(null);
                wait = ThreadPool.RegisterWaitForSingleObject(signal, delegate { if (!stopped) post(Fired); }, null, -1, true);
            }
            catch (Exception ex) { Log.Write("desktops watch: " + ex.Message); }
        }

        void Fired()
        {
            if (stopped) return;
            int was = Index, n = Count;
            Guid id = current;
            OpenKeys();
            Arm();
            Read();
            if (Index == was && Count == n && current == id) return;
            Settle();
            if (Changed != null) Changed();
        }

        void Settle()
        {
            if (settle == null)
            {
                settle = new System.Windows.Forms.Timer();
                settle.Tick += delegate { SettleTick(); };
            }
            settleAt = 0;
            settle.Stop();
            settle.Interval = SettleMs[0];
            settle.Start();
        }

        void SettleTick()
        {
            if (++settleAt < SettleMs.Length) settle.Interval = SettleMs[settleAt];
            else { settle.Dispose(); settle = null; }
            if (Settled != null) Settled();
        }

        void Read()
        {
            byte[] list = Value(main, "VirtualDesktopIDs"), cur = Value(main, "CurrentVirtualDesktop") ?? Value(session, "CurrentVirtualDesktop");
            int n = list == null ? 0 : list.Length / 16;
            var read = new Guid[n];
            var one = new byte[16];
            for (int i = 0; i < n; i++)
            {
                Buffer.BlockCopy(list, i * 16, one, 0, 16);
                read[i] = new Guid(one);
            }
            ids = read;
            current = cur != null && cur.Length >= 16 ? new Guid(Slice(cur)) : Guid.Empty;
        }

        static byte[] Value(RegistryKey k, string name)
        {
            if (k == null) return null;
            try { return k.GetValue(name) as byte[]; }
            catch (Exception) { return null; }
        }

        static byte[] Slice(byte[] b)
        {
            var one = new byte[16];
            Buffer.BlockCopy(b, 0, one, 0, 16);
            return one;
        }

        // Desktop ids matter only while switching
        public WinAt Place(IntPtr h, int cloaked)
        {
            if (cloaked == 0 && !Settling) return WinAt.Here;
            if (cloaked != 0 && cloaked != 2) return WinAt.None;
            Guid id;
            if ((ids.Length < 2 && !Settling) || current == Guid.Empty || !DesktopOf(h, out id) || Array.IndexOf(ids, id) < 0) return cloaked == 0 ? WinAt.Here : WinAt.None;
            if (id != current) return WinAt.Away;
            return cloaked == 0 || (Settling && !Parked(h)) ? WinAt.Here : WinAt.None;
        }

        // Suspended store app: frame without its content
        static bool Parked(IntPtr h)
        {
            var c = new System.Text.StringBuilder(64);
            Native.GetClassName(h, c, 64);
            return c.ToString() == "ApplicationFrameWindow" && FindWindowEx(h, IntPtr.Zero, "Windows.UI.Core.CoreWindow", null) == IntPtr.Zero;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string name);

        // Desktop name, as in Task View
        public string NameOf(IntPtr h)
        {
            Guid id;
            if (!DesktopOf(h, out id)) return null;
            int i = Array.IndexOf(ids, id);
            if (i < 0) return null;
            string name = null;
            try
            {
                if (main != null) using (var k = main.OpenSubKey(@"Desktops\" + id.ToString("B").ToUpperInvariant())) if (k != null) name = k.GetValue("Name") as string;
            }
            catch (Exception) { }
            if (string.IsNullOrWhiteSpace(name)) return Lang.F("Desktop {0}", i + 1);
            name = name.Trim();
            return name.Length > 24 ? name.Substring(0, 23) + "…" : name;
        }

        // Window that lives on another known desktop
        public bool Elsewhere(IntPtr h)
        {
            if (ids.Length < 2 || current == Guid.Empty) return false;
            Guid id;
            if (!DesktopOf(h, out id) || id == Guid.Empty || id == current) return false;
            return Array.IndexOf(ids, id) >= 0;
        }

        // Still in sight, desktop just left
        public bool JustLeft(IntPtr h)
        {
            if (!Settling) return false;
            // The manager answers only its own thread
            return Thread.CurrentThread.ManagedThreadId != home || Elsewhere(h);
        }

        public bool DesktopOf(IntPtr h, out Guid id)
        {
            id = Guid.Empty;
            if (!Manager()) return false;
            try { return vdm.GetWindowDesktopId(h, out id) == 0; }
            catch (Exception) { return false; }
        }

        public int OnCurrent(IntPtr h, out bool on)
        {
            on = false;
            if (!Manager()) return -1;
            int v;
            int hr = vdm.IsWindowOnCurrentVirtualDesktop(h, out v);
            on = v != 0;
            return hr;
        }

        public int MoveTo(IntPtr h, Guid id)
        {
            if (!Manager()) return -1;
            return vdm.MoveWindowToDesktop(h, ref id);
        }

        // COM object only once a window is asked about
        bool Manager()
        {
            if (vdm != null) return true;
            if (stopped) return false;
            try { vdm = (IVirtualDesktopManager)new VirtualDesktopManagerObject(); }
            catch (Exception ex) { Log.Write("desktops manager: " + ex.Message); }
            return vdm != null;
        }

        public void Dispose()
        {
            stopped = true;
            if (wait != null) { wait.Unregister(null); wait = null; }
            if (settle != null) { settle.Dispose(); settle = null; }
            if (main != null) { main.Dispose(); main = null; }
            if (session != null) { session.Dispose(); session = null; }
            if (parent != null) { parent.Dispose(); parent = null; }
            if (signal != null) { signal.Dispose(); signal = null; }
            if (vdm != null) { Marshal.ReleaseComObject(vdm); vdm = null; }
            Changed = Settled = null;
        }
    }

    partial class Island
    {
        DeskWatch desks;

        // Bar marker, or any Dock
        bool DesksWanted
        {
            get { return (topBar != null && settings.GetBool("bar.desktops", false)) || dockWin != null; }
        }

        void ApplyDesktops()
        {
            bool want = DesksWanted;
            if (want && desks == null)
            {
                desks = new DeskWatch(Post);
                desks.Changed += DesktopSwitched;
                desks.Settled += delegate { if (dockWin != null) dockWin.DesktopSwitched(); };
                desks.Start();
            }
            else if (!want && desks != null)
            {
                desks.Dispose();
                desks = null;
            }
            DeskPlace.JustLeft = desks == null ? null : new Func<IntPtr, bool>(desks.JustLeft);
            if (dockWin != null) dockWin.UseDesktops(desks, settings.GetBool("dockbar.alldesktops", false));
            if (topBar != null) topBar.DesksChanged(desks != null && settings.GetBool("bar.desktops", false) ? desks : null);
        }

        void DesktopSwitched()
        {
            if (desks != null && desks.Elsewhere(FocusHome.Last)) FocusHome.Forget();
            if (topBar != null) topBar.DesksChanged(desks != null && settings.GetBool("bar.desktops", false) ? desks : null);
            if (dockWin != null) dockWin.DesktopSwitched();
        }

        sealed partial class DockWindow
        {
            DeskWatch allDesks;

            // All: windows of other desktops count too
            public void UseDesktops(DeskWatch d, bool all)
            {
                if (ReferenceEquals(d, allDesks) && watch.All == all) return;
                allDesks = d;
                watch.All = all;
                watch.Where = d == null ? null : new Func<IntPtr, int, WinAt>((h, cloak) => cloak != 0 && !watch.All && !d.Settling ? WinAt.None : d.Place(h, cloak));
                watch.DeskName = d == null ? null : new Func<IntPtr, string>(d.NameOf);
                DesktopSwitched();
            }

            public void DesktopSwitched()
            {
                if (!IsHandleCreated || closing) return;
                // The Dock is a normal top-level window. Windows keeps it on
                // the desktop where Tepi started unless it follows each switch.
                DeskPlace.FollowCurrent(Handle);
                if (watch.Rescan())
                {
                    Refresh(false);
                    if (card != null && card.Kind == DockCard.WindowsKind) card.Refill();
                }
                // Auto-hide still stays revealed on an empty active desktop.
                if (HideMode == "auto" && StayOnDesktop && DesktopFront()) Reveal(true);
            }
        }

        sealed partial class TopBar
        {
            DeskWatch desksShown;
            const string DesksId = "desks";

            public void DesksChanged(DeskWatch d)
            {
                desksShown = d;
                if (IsDisposed || closing) return;
                drawnSig = "";
                Render();
            }

            string DesksSig() { return desksShown == null ? "" : desksShown.Index + "/" + desksShown.Count; }

            string DesksTip() { return desksShown == null ? null : Lang.F("Desktop {0} dari {1}", desksShown.Index + 1, desksShown.Count); }

            // Dots for the desktops, the shown one filled; click opens Task View
            float DrawDesks(float right, float cy, float H)
            {
                if (desksShown == null) return right;
                int n = desksShown.Count, at = desksShown.Index;
                bool dots = n <= 6;
                var f = Ink.SmallSemi(11f);
                string text = (at + 1) + "/" + n;
                float w = dots ? n * 9f + 16 : p.Measure(text, f) + 18;
                var r = new RectangleF(right - w, 4, w, H - 8);
                Spot(r, DesksId, delegate { ShellVerb("WindowSwitcher"); });
                if (!dots)
                {
                    p.Text(text, f, p.T.Text, r.X + 9, cy, w - 10, StringAlignment.Near);
                    return r.X;
                }
                float x = r.X + 8 + 4.5f;
                for (int i = 0; i < n; i++, x += 9f)
                {
                    if (i == at) p.Circle(x, cy, 3.2f, p.T.Text);
                    else g.DrawEllipse(p.P(Ink.A(p.T.Text, 0.7f), 1.2f), x - 2.8f, cy - 2.8f, 5.6f, 5.6f);
                }
                return r.X;
            }

            static void ShellVerb(string verb)
            {
                try
                {
                    var t = Type.GetTypeFromProgID("Shell.Application");
                    object sh = Activator.CreateInstance(t);
                    t.InvokeMember(verb, System.Reflection.BindingFlags.InvokeMethod, null, sh, null);
                    Marshal.ReleaseComObject(sh);
                }
                catch (Exception ex) { Log.Write("bar " + verb + ": " + ex.Message); }
            }
        }
    }
}
