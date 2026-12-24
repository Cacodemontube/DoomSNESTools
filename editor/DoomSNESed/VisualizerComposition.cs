using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DoomSNESed
{
    // Everything that owns a WinForms control or a composition target lives on
    // its UI thread. A texture is shared across visible forms once per tick.
    // No second message loop, overlay window, thread join or nested message pump.
    internal sealed class VisualizerComposition
    {
        const string Library = "DoomSNESAero.dll";
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        static extern int DoomVisualizerPreviewDevice(bool retain);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        static extern int DoomVisualizerCreate(IntPtr window, out IntPtr target);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        static extern int DoomVisualizerLayout(IntPtr target, int width, int height,
            IntPtr pixels, int stride, [In] int[] clips, int count);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        static extern int DoomVisualizerPresent(IntPtr target, [In] byte[] pixels, int stride);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        static extern int DoomVisualizerInspect(IntPtr target, [Out] uint[] info, int count);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        static extern int DoomVisualizerDestroy(IntPtr target);

        static readonly ConditionalWeakTable<Form, VisualizerComposition> owners =
            new ConditionalWeakTable<Form, VisualizerComposition>();
        static readonly List<VisualizerComposition> active = new List<VisualizerComposition>();
        static readonly Stopwatch clock = Stopwatch.StartNew();
        static readonly Timer pulse = new Timer { Interval = 15 };
        static readonly byte[] pixels = new byte[VisualizerAppearance.Width * VisualizerAppearance.Height * 4];
        static double nextFrame, lastAdvance, animationSeconds;
        static bool theming, ticking;
        static int chooserDepth;
        static bool deviceRetained;
        static VisualizerComposition() { pulse.Tick += Tick; }

        readonly Form owner;
        readonly ConditionalWeakTable<Control, object> watched = new ConditionalWeakTable<Control, object>();
        IntPtr target;
        VisualizerSurfaceLayout layout;
        bool dirty = true, showing, failed, layoutQueued;
        internal static bool Capturing;
        internal static int RenderedFrames, SnapshotCaptures;
        internal static long CaptureMilliseconds, LongestCapture;
        internal static string LastFailure;
        internal static int LiveSurfaces { get { return active.Count; } }

        VisualizerComposition(Form form)
        {
            owner = form;
            owner.HandleCreated += Refresh;
            owner.HandleDestroyed += delegate { Stop(); };
            owner.Disposed += delegate { Stop(); };
            owner.VisibleChanged += Refresh;
            owner.ClientSizeChanged += Refresh;
            owner.ControlAdded += GeometryChanged;
            owner.ControlRemoved += GeometryChanged;
            owner.Scroll += GeometryChanged;
        }

        internal static bool Protected(Control c)
        {
            if (c is ProgressBar || c is ThemedProgressBar || c is StorageMeter ||
                c is AudioCapacityBar || c is MusicActivityMeters || c is PictureBox) return true;
            string name = c.GetType().Name;
            return (name == "Backdrop" && c.Parent is AboutDialog) ||
                (name.EndsWith("Preview", StringComparison.Ordinal) && !(c is VisualizerThemePreview)) ||
                c is MapCanvas || c is Scene3D || c is ControllerMappingDiagram || c is NativeMouseDiagram ||
                c is MovementRuntimeHost || (name == "Surface" && c.Parent is NativeHudLayoutEditor);
        }

        internal static bool Present(Form form)
        {
            VisualizerComposition v;
            return form != null && owners.TryGetValue(form, out v) && v.target != IntPtr.Zero;
        }

        internal static uint[] Inspect(Form form)
        {
            VisualizerComposition v;
            if (!owners.TryGetValue(form, out v) || v.target == IntPtr.Zero) return null;
            var info = new uint[5];
            return DoomVisualizerInspect(v.target, info, info.Length) >= 0 ? info : null;
        }

        internal static Bitmap Presentation(Form form)
        {
            VisualizerComposition v;
            if (!owners.TryGetValue(form, out v) || !v.showing || v.layout == null) return null;
            using (var plasma = VisualizerAppearance.BitmapFor(pixels)) return v.layout.Preview(plasma);
        }

        internal static void StyleForm(Form form)
        {
            if (form == null || form.IsDisposed || !VisualizerAppearance.Enabled) return;
#if TOOLS_UNIX
            // X11 has no DirectComposition surface. The shared CPU renderer
            // already supports animating the banner and live RGB preview.
            VisualizerAppearance.EnableFallback(form);
#else
            owners.GetValue(form, f => new VisualizerComposition(f)).Refresh(null, EventArgs.Empty);
#endif
        }

        internal static void RefreshAll(IEnumerable<Form> forms)
        {
            if (!VisualizerAppearance.Enabled) return;
            foreach (var form in forms) StyleForm(form);
        }

        // Creating a fresh D3D device on each preview causes a noticeable
        // stall. Retain the device only during a live chooser session. The
        // scenes are still destroyed with their owners on every transition.
        internal sealed class ThemePreview : IDisposable
        {
            public ThemePreview() { ++chooserDepth; }
            public void Dispose()
            {
                if (--chooserDepth == 0 && deviceRetained)
                {
                    deviceRetained = false;
                    DoomVisualizerPreviewDevice(false);
                }
            }
        }

        internal static void PrepareThemeChange(int mode)
        {
            theming = true;
            if (chooserDepth != 0 && !deviceRetained && active.Count != 0)
            {
                try { deviceRetained = DoomVisualizerPreviewDevice(true) >= 0; }
                catch (EntryPointNotFoundException) { } // older optional helper
            }
            foreach (var entry in active.ToArray()) entry.Stop();
        }
        internal static void EndThemeChange() { theming = false; }

        void Refresh(object sender, EventArgs e)
        {
            if (theming || !VisualizerAppearance.Enabled || owner.IsDisposed || owner.Disposing ||
                !owner.IsHandleCreated || !owner.Visible || owner.WindowState == FormWindowState.Minimized ||
                owner.ClientSize.Width <= 0 || owner.ClientSize.Height <= 0)
            {
                Stop();
                return;
            }
            dirty = true;
            if (target != IntPtr.Zero || failed) return;
            try
            {
                Marshal.ThrowExceptionForHR(DoomVisualizerCreate(owner.Handle, out target));
                active.Add(this);
                if (active.Count == 1) {
                    nextFrame = 0;
                    lastAdvance = clock.Elapsed.TotalSeconds;
                    pulse.Start();
                }
            }
            catch (Exception ex) { Fail(ex); }
        }

        void Fail(Exception ex)
        {
            LastFailure = ex.GetType().Name + " " + ex.Message;
            failed = true;
            Stop();
            VisualizerAppearance.EnableFallback(owner);
        }

        void Stop()
        {
            if (target == IntPtr.Zero) return;
            var prior = target;
            target = IntPtr.Zero;
            showing = false;
            layoutQueued = false;
            active.Remove(this);
            if (active.Count == 0) pulse.Stop();
            if (layout != null) { layout.Dispose(); layout = null; }
            DoomVisualizerDestroy(prior);
        }

        void Changed(object sender, EventArgs e) { dirty = true; }

        void GeometryChanged(object sender, EventArgs e)
        {
            dirty = true;
            if (layoutQueued || !showing || target == IntPtr.Zero || ticking ||
                theming || !owner.IsHandleCreated || owner.Disposing || owner.IsDisposed) return;
            // A tab switch causes many synchronous hide/move/show events. Leave
            // the last complete frame attached until all controls have settled.
            // The new artwork, input cutouts and texture are committed together
            // before the next idle paint, without waiting for a WM_TIMER tick.
            layoutQueued = true;
            owner.BeginInvoke((MethodInvoker)delegate {
                layoutQueued = false;
                if (target != IntPtr.Zero && dirty && !owner.Disposing && !owner.IsDisposed)
                    Tick(null, EventArgs.Empty);
            });
        }

        void Watch(Control c)
        {
            object existing;
            if (c == owner || watched.TryGetValue(c, out existing)) return;
            watched.Add(c, new object());
            c.VisibleChanged += GeometryChanged;
            c.SizeChanged += GeometryChanged;
            c.LocationChanged += GeometryChanged;
            c.ParentChanged += GeometryChanged;
            if (c is Label || c is EditorBanner || c is VisualizerThemePreview)
            {
                c.TextChanged += Changed;
                c.FontChanged += Changed;
                c.ForeColorChanged += Changed;
                c.EnabledChanged += Changed;
                c.PaddingChanged += Changed;
            }
            var tabs = c as TabControl;
            if (tabs != null) tabs.SelectedIndexChanged += GeometryChanged;
            if (c is Panel || c is SplitContainer || tabs != null)
            {
                c.ControlAdded += GeometryChanged;
                c.ControlRemoved += GeometryChanged;
                var panel = c as ScrollableControl;
                if (panel != null) panel.Scroll += GeometryChanged;
            }
        }

        void Capture()
        {
            long start = clock.ElapsedMilliseconds;
            Capturing = true;
            dirty = false;
            try
            {
                if (layout != null) { layout.Dispose(); layout = null; }
                layout = new VisualizerSurfaceLayout(owner, Watch);
                var art = layout.Artwork;
                var bits = art.LockBits(owner.ClientRectangle, ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                try
                {
                    Marshal.ThrowExceptionForHR(DoomVisualizerLayout(target, art.Width, art.Height,
                        bits.Scan0, bits.Stride, layout.Clips, layout.Clips.Length / 4));
                }
                finally { art.UnlockBits(bits); }
                ++SnapshotCaptures;
            }
            finally
            {
                Capturing = false;
                long ms = clock.ElapsedMilliseconds - start;
                CaptureMilliseconds += ms;
                LongestCapture = Math.Max(LongestCapture, ms);
            }
        }

        static void Tick(object sender, EventArgs e)
        {
            if (ticking || theming || active.Count == 0) return;
            ticking = true;
            try
            {
                double now = clock.Elapsed.TotalSeconds;
                bool advance = now >= nextFrame;
                if (advance)
                {
                    nextFrame = Math.Max(nextFrame + 1.0 / 30.0, now + 1.0 / 60.0);
                    // A first visit can spend several frame intervals creating
                    // controls. Do not fast-forward the pattern on the next paint.
                    animationSeconds += Math.Min(now - lastAdvance, 1.0 / 20.0);
                    lastAdvance = now;
                    VisualizerAppearance.Fill(pixels, animationSeconds, ThemePreferences.VisualizerColor);
                }
                for (int i = active.Count - 1; i >= 0; --i)
                {
                    var v = active[i];
                    if (!advance && !v.dirty) continue;
                    try
                    {
                        if (v.dirty) v.Capture();
                        Marshal.ThrowExceptionForHR(DoomVisualizerPresent(v.target, pixels, VisualizerAppearance.Width * 4));
                        v.showing = true;
                        ++RenderedFrames;
                    }
                    catch (Exception ex) { v.Fail(ex); }
                }
            }
            finally { ticking = false; }
        }
    }
}
