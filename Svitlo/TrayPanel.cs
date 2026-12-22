using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace Svitlo;

public partial class MainWindow
{
    private System.Drawing.Point? trayAnchor;

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowRect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hwnd, out WindowRect rect);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string? title);

    private static Rectangle PanelWorkArea(Forms.Screen screen)
    {
        var bounds = screen.Bounds;
        var work = screen.WorkingArea;
        string className = screen.Primary ? "Shell_TrayWnd" : "Shell_SecondaryTrayWnd";
        var bar = IntPtr.Zero;
        while ((bar = FindWindowEx(IntPtr.Zero, bar, className, null)) != IntPtr.Zero)
        {
            if (Forms.Screen.FromHandle(bar).DeviceName != screen.DeviceName ||
                !GetWindowRect(bar, out var rect)) continue;

            // Explorer slides the taskbar off-screen but keeps its full thickness.
            int width = rect.Right - rect.Left, height = rect.Bottom - rect.Top;
            if (width <= 0 || height <= 0) continue;
            int left = bounds.Left, top = bounds.Top, right = bounds.Right, bottom = bounds.Bottom;
            if (width >= height)
            {
                if (rect.Top + height / 2 < top + bounds.Height / 2) top += height;
                else bottom -= height;
            }
            else
            {
                if (rect.Left + width / 2 < left + bounds.Width / 2) left += width;
                else right -= width;
            }
            var available = Rectangle.Intersect(work, Rectangle.FromLTRB(left, top, right, bottom));
            if (available.Width > 0 && available.Height > 0) return available;
        }
        return work;
    }

    private void PositionPanel()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out var rect)) return;
        var screen = trayAnchor is { } point ? Forms.Screen.FromPoint(point) : Forms.Screen.PrimaryScreen!;
        var work = PanelWorkArea(screen);
        var bounds = screen.Bounds;
        var scale = System.Windows.Media.VisualTreeHelper.GetDpi(this);
        int gap = (int)Math.Ceiling(8 * scale.DpiScaleX);
        MaxHeight = Math.Max(MinHeight, (work.Height - 2 * gap) / scale.DpiScaleY);
        int width = rect.Right - rect.Left, height = rect.Bottom - rect.Top;
        var anchor = trayAnchor ?? new System.Drawing.Point(work.Right, work.Bottom);
        int x = anchor.X - width / 2, y = anchor.Y - height - gap;
        if (work.Top > bounds.Top) y = Math.Max(work.Top, anchor.Y) + gap;
        if (work.Left > bounds.Left || work.Right < bounds.Right)
        {
            x = work.Left > bounds.Left ? work.Left + gap : work.Right - width - gap;
            y = anchor.Y - height / 2;
        }
        x = Math.Clamp(x, work.Left + gap, Math.Max(work.Left + gap, work.Right - width - gap));
        y = Math.Clamp(y, work.Top + gap, Math.Max(work.Top + gap, work.Bottom - height - gap));
        const uint keepSizeOrderAndActivation = 0x0001 | 0x0004 | 0x0010;
        SetWindowPos(hwnd, IntPtr.Zero, x, y, 0, 0, keepSizeOrderAndActivation);
    }
}
