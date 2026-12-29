#if MOTION
// Capture only the isolated test window. Keep per-frame measurements, never the desktop.
using System;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using WindowsRuntimeMarshal = System.Runtime.InteropServices.WindowsRuntime.WindowsRuntimeMarshal;
using System.Threading;
using System.Threading.Tasks;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Graphics.Imaging;

partial class EditorTab
{
    [ComImport, Guid("3628e81b-3cac-4c60-b7f4-23ce0e0c3356"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IWindowItem
    {
        IntPtr CreateForWindow(IntPtr hwnd, ref Guid iid);
    }
    [DllImport("d3d11.dll")]
    static extern int D3D11CreateDevice(IntPtr adapter, int driver, IntPtr software, uint flags,
                                        IntPtr levels, uint count, uint sdk, out IntPtr device,
                                        out uint version, out IntPtr context);
    [DllImport("d3d11.dll")]
    static extern int CreateDirect3D11DeviceFromDXGIDevice(IntPtr dxgi, out IntPtr device);
    [DllImport("dwmapi.dll")]
    static extern int DwmGetWindowAttribute(IntPtr window, int key, out System.Drawing.Rectangle rect,
                                            int bytes);
    static IDirect3DDevice DisplayDevice()
    {
        IntPtr gpu = IntPtr.Zero, context = IntPtr.Zero, dxgi = IntPtr.Zero, device = IntPtr.Zero;
        uint ver;
        try
        {
            int hr = D3D11CreateDevice(IntPtr.Zero, 1, IntPtr.Zero, 32, IntPtr.Zero, 0, 7, out gpu, out ver,
                                       out context);
            if (hr < 0)
                Marshal.ThrowExceptionForHR(D3D11CreateDevice(IntPtr.Zero, 5, IntPtr.Zero, 32, IntPtr.Zero,
                                                              0, 7, out gpu, out ver, out context));
            var iid = new Guid("54EC77FA-1377-44E6-8C32-88FD5F44C84C");
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(gpu, ref iid, out dxgi));
            Marshal.ThrowExceptionForHR(CreateDirect3D11DeviceFromDXGIDevice(dxgi, out device));
            return (IDirect3DDevice)Marshal.GetObjectForIUnknown(device);
        }
        finally
        {
            foreach (var ptr in new[] { device, dxgi, context, gpu })
                if (ptr != IntPtr.Zero)
                    Marshal.Release(ptr);
        }
    }
    sealed class Sample
    {
        public string stage;
        public int brand, contrast, mean, w, h;
        public long ms;
    }
    sealed class FrameMeter : IDisposable
    {
        readonly IDirect3DDevice gpu;
        readonly Direct3D11CaptureFramePool pool;
        readonly GraphicsCaptureSession session;
        readonly Stopwatch watch = Stopwatch.StartNew();
        public readonly List<Sample> values = new List<Sample>();
        public volatile string stage = "idle", error;
        public int x, y;
        volatile bool closed;
        byte[] buffer;
        Windows.Storage.Streams.Buffer data;
        public FrameMeter(WorkspaceWindow win)
        {
            if (!GraphicsCaptureSession.IsSupported())
                throw new Exception("Window frame capture is unavailable");
            var factory =
                (IWindowItem)WindowsRuntimeMarshal.GetActivationFactory(typeof(GraphicsCaptureItem));
            var iid = new Guid("79c3f95b-31f7-4ec2-a464-632ef5d30760");
            var ptr = factory.CreateForWindow(win.Handle, ref iid);
            GraphicsCaptureItem item;
            try
            {
                item = (GraphicsCaptureItem)Marshal.GetObjectForIUnknown(ptr);
            }
            finally
            {
                Marshal.Release(ptr);
            }
            System.Drawing.Rectangle rect;
            Marshal.ThrowExceptionForHR(DwmGetWindowAttribute(win.Handle, 9, out rect, 16));
            var origin = win.PointToScreen(System.Drawing.Point.Empty);
            x = Math.Max(0, origin.X - rect.Left);
            y = Math.Max(0, origin.Y - rect.Top);
            gpu = DisplayDevice();
            pool = Direct3D11CaptureFramePool.CreateFreeThreaded(
                gpu, DirectXPixelFormat.B8G8R8A8UIntNormalized, 5, item.Size);
            pool.FrameArrived += ProcessFrame;
            session = pool.CreateCaptureSession(item);
            session.StartCapture();
        }
        public int Count
        {
            get {
                lock (values) return values.Count;
            }
        }
        void ProcessFrame(Direct3D11CaptureFramePool sender, object arg)
        {
            try
            {
                if (closed)
                    return;
                using (var frame = sender.TryGetNextFrame())
                {
                    if (frame == null)
                        return;
                    var v = new Sample { stage = stage, ms = watch.ElapsedMilliseconds,
                                         w = frame.ContentSize.Width, h = frame.ContentSize.Height };
                    var operation = SoftwareBitmap.CreateCopyFromSurfaceAsync(frame.Surface);
                    var info = (Windows.Foundation.IAsyncInfo)operation;
                    while (info.Status == Windows.Foundation.AsyncStatus.Started)
                        Thread.Sleep(1);
                    using (var bitmap = operation.GetResults())
                    {
                        int w = bitmap.PixelWidth, h = bitmap.PixelHeight;
                        if (buffer == null || buffer.Length != w * h * 4)
                        {
                            buffer = new byte[w * h * 4];
                            data = new Windows.Storage.Streams.Buffer((uint)buffer.Length);
                        }
                        bitmap.CopyToBuffer(data);
                        using (var reader = Windows.Storage.Streams.DataReader.FromBuffer(data))
                            reader.ReadBytes(buffer);
                        int sum = 0, num = 0, low = 255, high = 0;
                        // A persistent patch in the top left: logo and title in all themes, independent of
                        // documents.
                        for (int row = y + 5; row < Math.Min(y + 54, h); row++)
                            for (int col = x + 10; col < Math.Min(w, x + 210); col++)
                            {
                                int i = 4 * (row * w + col), r = buffer[i + 2], g = buffer[i + 1],
                                    b = buffer[i];
                                if (g > r + 39 && b > r + 18 && g > 55)
                                    v.brand++;
                                sum += g;
                                num++;
                                low = Math.Min(low, g);
                                high = Math.Max(high, g);
                            }
                        v.contrast = high - low;
                        v.mean = sum / Math.Max(1, num);
                    }
                    lock (values) values.Add(v);
                }
            }
            catch (Exception e)
            {
                if (!closed)
                    error = e.ToString();
            }
        }
        public void Dispose()
        {
            closed = true;
            pool.FrameArrived -= ProcessFrame;
            session.Dispose();
            pool.Dispose();
            gpu.Dispose();
        }
    }
}
#endif
