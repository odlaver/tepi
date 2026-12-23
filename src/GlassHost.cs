using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Windows.Graphics;
using Windows.Graphics.Effects;
using Windows.UI.Composition;

namespace Tepi
{
    // D2D effect interop, read by the compositor
    [ComImport, Guid("2FC57384-A068-44D7-A331-30982FCF7177"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IGraphicsEffectD2D1Interop
    {
        [PreserveSig] int GetEffectId(out Guid id);
        [PreserveSig] int GetNamedPropertyMapping([MarshalAs(UnmanagedType.LPWStr)] string name, out uint index, out int mapping);
        [PreserveSig] int GetPropertyCount(out uint count);
        [PreserveSig] int GetProperty(uint index, out IntPtr value);
        [PreserveSig] int GetSource(uint index, out IntPtr source);
        [PreserveSig] int GetSourceCount(out uint count);
    }

    // One D2D effect; named scalars stay animatable
    public sealed class LiveEffect : IGraphicsEffect, IGraphicsEffectSource, IGraphicsEffectD2D1Interop
    {
        static readonly Guid IidValue = new Guid("4BD682DD-7554-40E9-9A9B-82654EDE7E62");
        static readonly Guid IidSource = new Guid("2D8F9DDC-4339-4EB9-9216-F9DEB75658A2");
        readonly Guid clsid;
        readonly object[] props;
        readonly string[] names;
        readonly IGraphicsEffectSource[] sources;

        public LiveEffect(string name, Guid clsid, object[] props, string[] names, params IGraphicsEffectSource[] sources)
        {
            Name = name;
            this.clsid = clsid;
            this.props = props;
            this.names = names;
            this.sources = sources;
        }

        public string Name { get; set; }

        public int GetEffectId(out Guid id) { id = clsid; return 0; }

        public int GetNamedPropertyMapping(string name, out uint index, out int mapping)
        {
            for (int i = 0; names != null && i < names.Length; i++)
                if (names[i] == name) { index = (uint)i; mapping = 1; return 0; }
            index = 0;
            mapping = 0;
            return unchecked((int)0x80070057);
        }

        public int GetPropertyCount(out uint count) { count = (uint)props.Length; return 0; }

        public int GetProperty(uint index, out IntPtr value)
        {
            IntPtr boxed = GlassHost.Box(props[index]);
            Guid iid = IidValue;
            int hr = Marshal.QueryInterface(boxed, ref iid, out value);
            Marshal.Release(boxed);
            return hr;
        }

        public int GetSource(uint index, out IntPtr source)
        {
            IntPtr unk = Marshal.GetIUnknownForObject(sources[index]);
            Guid iid = IidSource;
            int hr = Marshal.QueryInterface(unk, ref iid, out source);
            Marshal.Release(unk);
            return hr;
        }

        public int GetSourceCount(out uint count) { count = (uint)sources.Length; return 0; }
    }

    [ComImport, Guid("0657AF73-53FD-47CF-84FF-C8492D2A80A3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IGeometrySource2DInterop
    {
        [PreserveSig] int GetGeometry(out IntPtr geometry);
        [PreserveSig] int TryGetGeometryUsingFactory(IntPtr factory, out IntPtr geometry);
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct GlassPoint { public float X, Y; }

    // GDI+ outline handed to the compositor
    public sealed class GlassGeo : IGeometrySource2D, IGeometrySource2DInterop, IDisposable
    {
        // Unused slots only hold place
        [ComImport, Guid("06152247-6f50-465a-9245-118bfd3b6007"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ID2D1Factory
        {
            void S3(); void S4(); void S5(); void S6(); void S7(); void S8(); void S9();
            void CreatePathGeometry(out ID2D1PathGeometry g);
        }

        [ComImport, Guid("2cd906a5-12e2-11dc-9fed-001143a055f9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ID2D1PathGeometry
        {
            void S3(); void S4(); void S5(); void S6(); void S7(); void S8(); void S9(); void S10();
            void CombineWithGeometry(ID2D1PathGeometry other, int mode, IntPtr transform, float tolerance, ID2D1GeometrySink sink);
            void S12(); void S13(); void S14(); void S15(); void S16();
            void Open(out ID2D1GeometrySink sink);
        }

        [ComImport, Guid("2cd9069f-12e2-11dc-9fed-001143a055f9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ID2D1GeometrySink
        {
            [PreserveSig] void SetFillMode(int mode);
            [PreserveSig] void SetSegmentFlags(int flags);
            [PreserveSig] void BeginFigure(GlassPoint at, int begin);
            [PreserveSig] void AddLines([MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] GlassPoint[] pts, int n);
            [PreserveSig] void AddBeziers([MarshalAs(UnmanagedType.LPArray)] GlassPoint[] pts, int segments);
            [PreserveSig] void EndFigure(int end);
            void Close();
        }

        [DllImport("d2d1.dll")] static extern int D2D1CreateFactory(int type, ref Guid riid, IntPtr opts, out ID2D1Factory f);
        static readonly Guid IidGeometry = new Guid("2cd906a1-12e2-11dc-9fed-001143a055f9");
        static ID2D1Factory factory;
        ID2D1PathGeometry shape;
        IntPtr raw;

        GlassGeo() { }

        // Points scaled by k, then moved
        public static GlassGeo From(PathData data, float k, float dx, float dy)
        {
            var g = new GlassGeo { shape = Blank() };
            ID2D1GeometrySink s;
            g.shape.Open(out s);
            var pts = data.Points;
            var types = data.Types;
            var one = new GlassPoint[1];
            var three = new GlassPoint[3];
            bool open = false;
            s.SetFillMode(1);
            for (int i = 0; i < pts.Length;)
            {
                int t = types[i] & 7;
                if (t == 0)
                {
                    if (open) s.EndFigure(1);
                    s.BeginFigure(At(pts[i], k, dx, dy), 0);
                    open = true;
                    i++;
                }
                else if (t == 1) { one[0] = At(pts[i], k, dx, dy); s.AddLines(one, 1); i++; }
                else
                {
                    for (int j = 0; j < 3; j++) three[j] = At(pts[i + j], k, dx, dy);
                    s.AddBeziers(three, 1);
                    i += 3;
                }
            }
            if (open) s.EndFigure(1);
            s.Close();
            Marshal.ReleaseComObject(s);
            return g;
        }

        // The same outline moved inward by d
        public static GlassGeo Within(PathData data, float k, float dx, float dy, float d)
        {
            var g = new GlassGeo { shape = Blank() };
            ID2D1GeometrySink s;
            g.shape.Open(out s);
            s.SetFillMode(1);
            var pts = data.Points;
            var types = data.Types;
            var loop = new List<GlassPoint>(pts.Length * 3 + 3);
            var last = new GlassPoint();
            for (int i = 0; i < pts.Length;)
            {
                int t = types[i] & 7;
                var at = At(pts[i], k, dx, dy);
                if (t == 0) { Shrink(s, loop, last, d); loop.Clear(); last = at; i++; }
                else if (t == 1) { Straight(loop, last, at); last = at; i++; }
                else
                {
                    loop.Add(last);
                    loop.Add(at);
                    loop.Add(At(pts[i + 1], k, dx, dy));
                    last = At(pts[i + 2], k, dx, dy);
                    i += 3;
                }
            }
            Shrink(s, loop, last, d);
            s.Close();
            Marshal.ReleaseComObject(s);
            return g;
        }

        // Lines as curves: one kind to move
        static void Straight(List<GlassPoint> loop, GlassPoint a, GlassPoint b)
        {
            if (Far(a, b) < 0.01f) return;
            loop.Add(a);
            loop.Add(new GlassPoint { X = a.X + (b.X - a.X) / 3, Y = a.Y + (b.Y - a.Y) / 3 });
            loop.Add(new GlassPoint { X = b.X + (a.X - b.X) / 3, Y = b.Y + (a.Y - b.Y) / 3 });
        }

        // Curve ends slide along their normals
        static void Shrink(ID2D1GeometrySink s, List<GlassPoint> q, GlassPoint last, float d)
        {
            if (q.Count == 0) return;
            Straight(q, last, q[0]);
            int n = q.Count / 3;
            float area = 0;
            for (int i = 0; i < n; i++)
            {
                GlassPoint a = q[i * 3], b = q[(i + 1) % n * 3];
                area += a.X * b.Y - b.X * a.Y;
            }
            if (area < 0) d = -d;
            var head = new GlassPoint[n];
            var tail = new GlassPoint[n];
            for (int i = 0; i < n; i++)
            {
                GlassPoint a = q[i * 3], b = q[i * 3 + 1], c = q[i * 3 + 2], e = q[(i + 1) % n * 3];
                head[i] = Normal(a, Far(a, b) > 0.01f ? b : Far(a, c) > 0.01f ? c : e, d);
                tail[i] = Normal(Far(c, e) > 0.01f ? c : Far(b, e) > 0.01f ? b : a, e, d);
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + n - 1) % n;
                GlassPoint u = tail[j], v = head[i];
                float open = 1 + (u.X * v.X + u.Y * v.Y) / (d * d);
                // Knife tips keep both ends
                if (open > 0.3f) tail[j] = head[i] = new GlassPoint { X = (u.X + v.X) / open, Y = (u.Y + v.Y) / open };
            }
            var one = new GlassPoint[1];
            var three = new GlassPoint[3];
            var pen = new GlassPoint();
            for (int i = 0; i < n; i++)
            {
                GlassPoint a = q[i * 3], b = q[i * 3 + 1], c = q[i * 3 + 2], e = q[(i + 1) % n * 3];
                GlassPoint from = Plus(a, head[i]), to = Plus(e, tail[i]);
                float chord = Far(a, e), f = chord > 0.01f ? Far(from, to) / chord : 1;
                if (i == 0) s.BeginFigure(from, 0);
                else if (Far(pen, from) > 0.01f) { one[0] = from; s.AddLines(one, 1); }
                three[0] = new GlassPoint { X = from.X + (b.X - a.X) * f, Y = from.Y + (b.Y - a.Y) * f };
                three[1] = new GlassPoint { X = to.X + (c.X - e.X) * f, Y = to.Y + (c.Y - e.Y) * f };
                three[2] = pen = to;
                s.AddBeziers(three, 1);
            }
            s.EndFigure(1);
        }

        static float Far(GlassPoint a, GlassPoint b) { return (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y)); }

        static GlassPoint Plus(GlassPoint a, GlassPoint b) { return new GlassPoint { X = a.X + b.X, Y = a.Y + b.Y }; }

        static GlassPoint Normal(GlassPoint a, GlassPoint b, float d)
        {
            float far = Math.Max(1e-4f, Far(a, b));
            return new GlassPoint { X = -(b.Y - a.Y) / far * d, Y = (b.X - a.X) / far * d };
        }

        // One outline, consumes both inputs
        public static GlassGeo Union(GlassGeo a, GlassGeo b)
        {
            var g = new GlassGeo { shape = Blank() };
            ID2D1GeometrySink s;
            g.shape.Open(out s);
            a.shape.CombineWithGeometry(b.shape, 0, IntPtr.Zero, 0.1f, s);
            s.Close();
            Marshal.ReleaseComObject(s);
            a.Dispose();
            b.Dispose();
            return g;
        }

        static ID2D1PathGeometry Blank()
        {
            if (factory == null)
            {
                Guid iid = typeof(ID2D1Factory).GUID;
                Marshal.ThrowExceptionForHR(D2D1CreateFactory(1, ref iid, IntPtr.Zero, out factory));
            }
            ID2D1PathGeometry g;
            factory.CreatePathGeometry(out g);
            return g;
        }

        static GlassPoint At(PointF p, float k, float dx, float dy) { return new GlassPoint { X = p.X * k + dx, Y = p.Y * k + dy }; }

        public int GetGeometry(out IntPtr g)
        {
            if (raw == IntPtr.Zero)
            {
                IntPtr unk = Marshal.GetIUnknownForObject(shape);
                Guid iid = IidGeometry;
                int hr = Marshal.QueryInterface(unk, ref iid, out raw);
                Marshal.Release(unk);
                if (hr != 0) { g = IntPtr.Zero; return hr; }
            }
            Marshal.AddRef(raw);
            g = raw;
            return 0;
        }

        public int TryGetGeometryUsingFactory(IntPtr f, out IntPtr g) { g = IntPtr.Zero; return unchecked((int)0x80004001); }

        public void Dispose()
        {
            if (raw != IntPtr.Zero) { Marshal.Release(raw); raw = IntPtr.Zero; }
            if (shape != null) { Marshal.ReleaseComObject(shape); shape = null; }
        }
    }

    // Shared compositor, UI thread only
    static class GlassHost
    {
        [ComImport, Guid("29E691FA-4567-4DCA-B319-D0F207EB6807"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ICompositorDesktopInterop
        {
            void CreateDesktopWindowTarget(IntPtr hwnd, [MarshalAs(UnmanagedType.Bool)] bool topmost, out IntPtr target);
        }

        [ComImport, Guid("A1BEA8BA-D726-4663-8129-6B5E7927FFA6"), InterfaceType(ComInterfaceType.InterfaceIsIInspectable)]
        public interface ICompositionTarget
        {
            Visual Root { get; set; }
        }

        // Raw PropertyValue factory; slots up to CreateSingleArray
        [ComImport, Guid("629BDBC8-D932-4FF4-96B9-8D96C5C1E858"), InterfaceType(ComInterfaceType.InterfaceIsIInspectable)]
        interface IPropertyValueStatics
        {
            [PreserveSig] int CreateEmpty(out IntPtr r);
            [PreserveSig] int CreateUInt8(byte v, out IntPtr r);
            [PreserveSig] int CreateInt16(short v, out IntPtr r);
            [PreserveSig] int CreateUInt16(ushort v, out IntPtr r);
            [PreserveSig] int CreateInt32(int v, out IntPtr r);
            [PreserveSig] int CreateUInt32(uint v, out IntPtr r);
            [PreserveSig] int CreateInt64(long v, out IntPtr r);
            [PreserveSig] int CreateUInt64(ulong v, out IntPtr r);
            [PreserveSig] int CreateSingle(float v, out IntPtr r);
            void S9(); void S10();
            [PreserveSig] int CreateBoolean([MarshalAs(UnmanagedType.U1)] bool v, out IntPtr r);
            void S12(); void S13(); void S14(); void S15(); void S16(); void S17();
            void S18(); void S19(); void S20(); void S21(); void S22(); void S23(); void S24(); void S25(); void S26();
            [PreserveSig] int CreateSingleArray(int n, [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] float[] v, out IntPtr r);
        }

        [StructLayout(LayoutKind.Sequential)] struct QueueOptions { public int Size, Thread, Apartment; }
        [StructLayout(LayoutKind.Sequential)] struct Msg { public IntPtr H; public uint M; public IntPtr W, L; public uint T; public int X, Y; public uint P; }
        [DllImport("coremessaging.dll")] static extern int CreateDispatcherQueueController(QueueOptions o, [MarshalAs(UnmanagedType.IUnknown)] out object c);
        [DllImport("combase.dll")] static extern int WindowsCreateString([MarshalAs(UnmanagedType.LPWStr)] string s, int len, out IntPtr h);
        [DllImport("combase.dll")] static extern int WindowsDeleteString(IntPtr h);
        [DllImport("combase.dll")] static extern int RoGetActivationFactory(IntPtr cls, ref Guid iid, out IntPtr f);
        [DllImport("user32.dll")] static extern bool PeekMessage(out Msg m, IntPtr h, uint a, uint b, uint flags);
        [DllImport("user32.dll")] static extern IntPtr DispatchMessage(ref Msg m);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string name);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, IntPtr pid);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();

        static readonly Guid GaussianBlur = new Guid("1FEB6D69-2FE6-4AC9-8C58-1D7F93E7A6A5");
        static readonly Guid ColorMatrix = new Guid("921F03D6-641C-47DF-852D-B4BB6153AE11");

        // Queue lives with the UI thread
        static object queue;
        static IntPtr pump;
        static IPropertyValueStatics values;
        static Compositor comp;
        static int users;

        // Null when usable, else the reason
        public static string Unusable()
        {
            if (Broke) return "failed before";
            var v = Environment.OSVersion.Version;
            if (v.Major < 10 || v.Build < 17763) return "windows " + v;
            if (SystemInformation.TerminalServerSession) return "remote session";
            return SystemInformation.HighContrast ? "high contrast" : null;
        }

        // Pane failed: solid until DWM returns
        public static bool Broke { get; private set; }
        public static event Action Failed;

        public static void Fail(Exception ex)
        {
            if (Broke) return;
            Broke = true;
            Log.Write("glass: " + ex.Message);
            if (Failed != null) Failed();
        }

        // Radial brushes came with 1903
        public static readonly bool CanLight = Environment.OSVersion.Version.Build >= 18362;

        public static Compositor Rent()
        {
            if (queue == null)
            {
                var o = new QueueOptions { Size = Marshal.SizeOf(typeof(QueueOptions)), Thread = 2, Apartment = 0 };
                Marshal.ThrowExceptionForHR(CreateDispatcherQueueController(o, out queue));
            }
            if (comp == null)
            {
                if (!Fast()) throw new NotSupportedException("effects are slow or missing on this display");
                comp = new Compositor();
            }
            users++;
            return comp;
        }

        // Same test as the acrylic of Windows
        static bool Fast()
        {
            try
            {
                var can = CompositionCapabilities.GetForCurrentView();
                return can.AreEffectsSupported() && can.AreEffectsFast();
            }
            catch (Exception ex) { Log.Write("glass capabilities: " + ex.Message); return true; }
        }

        // Bumped per DWM restart, kills old panes
        public static int Born { get; private set; }

        public static void Return(int born)
        {
            if (born != Born || users == 0 || --users > 0 || comp == null) return;
            Drop();
        }

        public static void Renew()
        {
            Born++;
            Broke = false;
            users = 0;
            if (comp != null) Drop();
        }

        static void Drop()
        {
            GlassLook.Forget();
            var old = comp;
            comp = null;
            try { old.Dispose(); } catch (Exception ex) { Log.Write("glass: " + ex.Message); }
        }

        public static ICompositionTarget Target(IntPtr hwnd)
        {
            IntPtr raw;
            ((ICompositorDesktopInterop)(object)comp).CreateDesktopWindowTarget(hwnd, false, out raw);
            var t = (ICompositionTarget)Marshal.GetObjectForIUnknown(raw);
            Marshal.Release(raw);
            return t;
        }

        // Commits glass changes now
        public static void Push()
        {
            if (comp == null) return;
            if (pump == IntPtr.Zero && (pump = FindPump()) == IntPtr.Zero) return;
            Msg m;
            // Posted messages only: no foreign calls mid-frame
            for (int i = 0; i < 8 && PeekMessage(out m, pump, 0, 0, 0x00980001); i++) DispatchMessage(ref m);
        }

        // This thread's composition message window
        static IntPtr FindPump()
        {
            uint me = GetCurrentThreadId();
            IntPtr h = IntPtr.Zero;
            while ((h = FindWindowEx(new IntPtr(-3), h, "SystemUserAdapterWindowClass", null)) != IntPtr.Zero)
                if (GetWindowThreadProcessId(h, IntPtr.Zero) == me) return h;
            return IntPtr.Zero;
        }

        // Blurred, recoloured backdrop; the blur stays animatable
        public static CompositionEffectFactory Frost(float blur, float[] matrix)
        {
            var soft = new LiveEffect("Soft", GaussianBlur, new object[] { blur, 1u, 1u }, new[] { "BlurAmount", "Optimization", "BorderMode" }, new CompositionEffectSourceParameter("bd"));
            var ink = new LiveEffect("Ink", ColorMatrix, new object[] { matrix, 1u, true }, null, soft);
            return comp.CreateEffectFactory(ink, new[] { "Soft.BlurAmount" });
        }

        // Boxed value for an effect property
        internal static IntPtr Box(object v)
        {
            if (values == null)
            {
                const string name = "Windows.Foundation.PropertyValue";
                IntPtr h, f;
                Marshal.ThrowExceptionForHR(WindowsCreateString(name, name.Length, out h));
                try
                {
                    Guid iid = typeof(IPropertyValueStatics).GUID;
                    Marshal.ThrowExceptionForHR(RoGetActivationFactory(h, ref iid, out f));
                }
                finally { WindowsDeleteString(h); }
                values = (IPropertyValueStatics)Marshal.GetObjectForIUnknown(f);
                Marshal.Release(f);
            }
            IntPtr r;
            if (v is float) Marshal.ThrowExceptionForHR(values.CreateSingle((float)v, out r));
            else if (v is uint) Marshal.ThrowExceptionForHR(values.CreateUInt32((uint)v, out r));
            else if (v is bool) Marshal.ThrowExceptionForHR(values.CreateBoolean((bool)v, out r));
            else if (v is float[]) Marshal.ThrowExceptionForHR(values.CreateSingleArray(((float[])v).Length, (float[])v, out r));
            else throw new ArgumentException("effect property");
            return r;
        }
    }
}
