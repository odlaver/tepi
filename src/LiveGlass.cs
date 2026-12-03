using System;
using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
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

    // One D2D effect with fixed properties
    public sealed class LiveEffect : IGraphicsEffect, IGraphicsEffectSource, IGraphicsEffectD2D1Interop
    {
        static readonly Guid IidValue = new Guid("4BD682DD-7554-40E9-9A9B-82654EDE7E62");
        static readonly Guid IidSource = new Guid("2D8F9DDC-4339-4EB9-9216-F9DEB75658A2");
        readonly Guid clsid;
        readonly object[] props;
        readonly IGraphicsEffectSource[] sources;

        public LiveEffect(string name, Guid clsid, object[] props, IGraphicsEffectSource[] sources)
        {
            Name = name;
            this.clsid = clsid;
            this.props = props;
            this.sources = sources;
        }

        public string Name { get; set; }

        public int GetEffectId(out Guid id) { id = clsid; return 0; }

        public int GetNamedPropertyMapping(string name, out uint index, out int mapping)
        {
            index = 0;
            mapping = 0;
            return unchecked((int)0x80070057);
        }

        public int GetPropertyCount(out uint count) { count = (uint)props.Length; return 0; }

        public int GetProperty(uint index, out IntPtr value)
        {
            IntPtr boxed = LiveGlass.Box(props[index]);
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

    // Glass window blurred live by DWM, kept under a content window
    sealed class LiveGlass : IDisposable
    {
        [ComImport, Guid("29E691FA-4567-4DCA-B319-D0F207EB6807"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ICompositorDesktopInterop
        {
            void CreateDesktopWindowTarget(IntPtr hwnd, [MarshalAs(UnmanagedType.Bool)] bool topmost, out IntPtr target);
        }

        [ComImport, Guid("A1BEA8BA-D726-4663-8129-6B5E7927FFA6"), InterfaceType(ComInterfaceType.InterfaceIsIInspectable)]
        interface ICompositionTarget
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
        [DllImport("coremessaging.dll")] static extern int CreateDispatcherQueueController(QueueOptions o, [MarshalAs(UnmanagedType.IUnknown)] out object c);
        [DllImport("combase.dll")] static extern int WindowsCreateString([MarshalAs(UnmanagedType.LPWStr)] string s, int len, out IntPtr h);
        [DllImport("combase.dll")] static extern int WindowsDeleteString(IntPtr h);
        [DllImport("combase.dll")] static extern int RoGetActivationFactory(IntPtr cls, ref Guid iid, out IntPtr f);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hw, int attr, ref int value, int size);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hw, IntPtr after, int x, int y, int w, int h, int flags);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hw, int cmd);
        const int NoSize = 0x1, NoMove = 0x2, NoZ = 0x4, NoActivate = 0x10;

        static readonly Guid GaussianBlur = new Guid("1FEB6D69-2FE6-4AC9-8C58-1D7F93E7A6A5");
        static readonly Guid ColorMatrix = new Guid("921F03D6-641C-47DF-852D-B4BB6153AE11");

        // Queue lives with the UI thread
        static object queue;
        static IPropertyValueStatics values;
        // Shared while any glass exists
        static Compositor comp;
        static int users;

        ICompositionTarget target;
        ContainerVisual root;
        SpriteVisual glass, veil;
        CompositionRoundedRectangleGeometry shape;
        CompositionGeometricClip clip;
        CompositionBackdropBrush backdrop;
        CompositionEffectFactory factory;
        CompositionEffectBrush brush;
        CompositionColorBrush tint;
        Pane pane;
        Rectangle bounds;
        float blur = -1, saturation = -1, corner;
        bool gone, top;

        // Never hit, never activated
        sealed class Pane : NativeWindow
        {
            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x84) { m.Result = (IntPtr)(-1); return; }
                if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; }
                if (m.Msg == 0x02E0) { m.Result = IntPtr.Zero; return; }
                base.WndProc(ref m);
            }
        }

        // Null when usable, else the reason
        public static string Unusable()
        {
            try
            {
                var v = Environment.OSVersion.Version;
                if (v.Major < 10 || v.Build < 17763) return "windows " + v;
                if (SystemInformation.TerminalServerSession) return "remote session";
                if (SystemInformation.HighContrast) return "high contrast";
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object on = k == null ? null : k.GetValue("EnableTransparency");
                    if (on is int && (int)on == 0) return "transparency effects off";
                }
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        public LiveGlass(Rectangle at, float radius)
        {
            users++;
            try
            {
                pane = new Pane();
                pane.CreateHandle(new CreateParams
                {
                    Style = unchecked((int)0x80000000),
                    ExStyle = 0x00200000 | 0x80 | 0x08000000 | 0x20,
                    X = at.X, Y = at.Y, Width = at.Width, Height = at.Height
                });
                // No DWM frame, border, corner or shadow
                int off = 1, none = unchecked((int)0xFFFFFFFE), square = 1;
                DwmSetWindowAttribute(pane.Handle, 2, ref off, 4);
                DwmSetWindowAttribute(pane.Handle, 34, ref none, 4);
                DwmSetWindowAttribute(pane.Handle, 33, ref square, 4);
                if (queue == null)
                {
                    var o = new QueueOptions { Size = Marshal.SizeOf(typeof(QueueOptions)), Thread = 2, Apartment = 0 };
                    Marshal.ThrowExceptionForHR(CreateDispatcherQueueController(o, out queue));
                }
                if (comp == null) comp = new Compositor();
                IntPtr raw;
                ((ICompositorDesktopInterop)(object)comp).CreateDesktopWindowTarget(pane.Handle, false, out raw);
                target = (ICompositionTarget)Marshal.GetObjectForIUnknown(raw);
                Marshal.Release(raw);

                // Backdrop, then veil, inside one rounded clip
                root = comp.CreateContainerVisual();
                shape = comp.CreateRoundedRectangleGeometry();
                clip = comp.CreateGeometricClip(shape);
                root.Clip = clip;
                backdrop = comp.CreateBackdropBrush();
                glass = comp.CreateSpriteVisual();
                glass.RelativeSizeAdjustment = Vector2.One;
                veil = comp.CreateSpriteVisual();
                veil.RelativeSizeAdjustment = Vector2.One;
                tint = comp.CreateColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
                veil.Brush = tint;
                root.Children.InsertAtTop(glass);
                root.Children.InsertAtTop(veil);
                bounds = at;
                Shape(at.Width, at.Height, radius);
                target.Root = root;
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        // Directly under the content window, same topmost band
        public void Show(IntPtr above, bool topmost)
        {
            if (gone) return;
            Stack(above, topmost);
            ShowWindow(pane.Handle, 4);
        }

        public void Stack(IntPtr above, bool topmost)
        {
            if (gone) return;
            if (topmost != top)
            {
                top = topmost;
                SetWindowPos(pane.Handle, top ? (IntPtr)(-1) : (IntPtr)(-2), 0, 0, 0, 0, NoMove | NoSize | NoActivate);
            }
            SetWindowPos(pane.Handle, above, 0, 0, 0, 0, NoMove | NoSize | NoActivate);
        }

        public void Hide() { if (!gone) ShowWindow(pane.Handle, 0); }

        public void Move(Rectangle at, float radius)
        {
            if (gone || (at == bounds && radius == corner)) return;
            bool sized = at.Size != bounds.Size || radius != corner;
            bounds = at;
            if (sized) Shape(at.Width, at.Height, radius);
            SetWindowPos(pane.Handle, IntPtr.Zero, at.X, at.Y, at.Width, at.Height, NoZ | NoActivate | (sized ? 0 : NoSize));
        }

        // Window pixels; the clip sits half a pixel in
        void Shape(int w, int h, float radius)
        {
            corner = radius;
            root.Size = new Vector2(w, h);
            shape.Offset = new Vector2(0.5f, 0.5f);
            shape.Size = new Vector2(Math.Max(1, w - 1), Math.Max(1, h - 1));
            shape.CornerRadius = new Vector2(radius, radius);
        }

        // Blur in pixels, saturation 1 = unchanged, veil over both
        public void SetLook(float blurPx, float sat, Color over)
        {
            if (gone) return;
            tint.Color = Windows.UI.Color.FromArgb(over.A, over.R, over.G, over.B);
            if (blurPx == blur && sat == saturation) return;
            blur = blurPx;
            saturation = sat;
            var soft = new LiveEffect("Blur", GaussianBlur, new object[] { blurPx, 1u, 1u }, new IGraphicsEffectSource[] { new CompositionEffectSourceParameter("bd") });
            float r = 0.2126f * (1 - sat), g = 0.7152f * (1 - sat), b = 0.0722f * (1 - sat);
            var vivid = new LiveEffect("Vivid", ColorMatrix, new object[] { new[] { r + sat, r, r, 0, g, g + sat, g, 0, b, b, b + sat, 0, 0, 0, 0, 1f, 0, 0, 0, 0 }, 1u, true }, new IGraphicsEffectSource[] { soft });
            var nextFactory = comp.CreateEffectFactory(vivid);
            var next = nextFactory.CreateBrush();
            next.SetSourceParameter("bd", backdrop);
            glass.Brush = next;
            if (brush != null) brush.Dispose();
            if (factory != null) factory.Dispose();
            brush = next;
            factory = nextFactory;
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

        public void Dispose()
        {
            if (gone) return;
            gone = true;
            if (target != null)
            {
                try { target.Root = null; } catch (Exception) { }
                Marshal.ReleaseComObject(target);
                target = null;
            }
            foreach (IDisposable d in new IDisposable[] { veil, glass, brush, factory, tint, backdrop, clip, shape, root })
                if (d != null) d.Dispose();
            veil = glass = null;
            brush = null;
            factory = null;
            tint = null;
            backdrop = null;
            clip = null;
            shape = null;
            root = null;
            if (pane != null) { pane.DestroyHandle(); pane = null; }
            if (--users == 0 && comp != null)
            {
                comp.Dispose();
                comp = null;
            }
        }
    }
}
