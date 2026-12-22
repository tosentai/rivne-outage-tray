using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Svitlo;

public partial class MainWindow
{
    private readonly LiquidGlassEffect liquidGlass = new();

    private void InitializeLiquidGlass()
    {
        GlassSurface.Effect = liquidGlass;
        MouseMove += (_, e) =>
        {
            var point = e.GetPosition(GlassSurface);
            liquidGlass.Light = new System.Windows.Point(point.X / Math.Max(1, ActualWidth), point.Y / Math.Max(1, ActualHeight));
        };
        SizeChanged += (_, _) => liquidGlass.Aspect = ActualHeight / Math.Max(1, ActualWidth);
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, CaptureBackdrop);
            else
            {
                Opacity = 0;
                GlassSurface.Background = null;
            }
        };
    }

    // Sample only the panel footprint while the window is invisible. Keep the
    // snapshot in memory until dismissal so the panel never samples itself.
    private void CaptureBackdrop()
    {
        if (!IsVisible) return;
        try
        {
            UpdateLayout();
            PositionPanel();
            var hwnd = new WindowInteropHelper(this).Handle;
            if (!GetWindowRect(hwnd, out var rect)) return;
            int width = rect.Right - rect.Left, height = rect.Bottom - rect.Top;
            if (width <= 0 || height <= 0) return;
            using var bitmap = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
            using (var graphics = Graphics.FromImage(bitmap))
                graphics.CopyFromScreen(rect.Left, rect.Top, 0, 0, bitmap.Size);
            var data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, bitmap.PixelFormat);
            try
            {
                var source = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgr32, null, data.Scan0, data.Stride * height, data.Stride);
                source.Freeze();
                GlassSurface.Background = new ImageBrush(source) { Stretch = Stretch.Fill };
            }
            finally { bitmap.UnlockBits(data); }
        }
        catch (Win32Exception) { GlassSurface.Background = null; }
        finally { Opacity = 1; }
    }
}
