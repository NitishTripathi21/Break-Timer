using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using BreakReminder.Interop;

namespace BreakReminder.Services;

public sealed class DisplayService
{
    public Screen GetActiveScreen()
    {
        var foreground = User32.GetForegroundWindow();
        if (foreground != IntPtr.Zero)
        {
            var screen = Screen.FromHandle(foreground);
            if (screen is not null) return screen;
        }

        if (User32.GetCursorPos(out var point))
            return Screen.FromPoint(new System.Drawing.Point(point.X, point.Y));

        return Screen.PrimaryScreen ?? Screen.AllScreens[0];
    }

    public void PositionBottomRight(Window window, int margin = 20)
    {
        var area = GetActiveScreen().WorkingArea;
        var handle = new WindowInteropHelper(window).Handle;
        if (handle != IntPtr.Zero && User32.GetWindowRect(handle, out var rect))
        {
            var width = rect.Right - rect.Left;
            var height = rect.Bottom - rect.Top;
            var left = area.Right - width - margin;
            var top = area.Bottom - height - margin;

            if (area.Width >= width)
                left = Math.Clamp(left, area.Left, area.Right - width);
            else
                left = area.Left;

            if (area.Height >= height)
                top = Math.Clamp(top, area.Top, area.Bottom - height);
            else
                top = area.Top;

            User32.SetWindowPos(
                handle,
                IntPtr.Zero,
                left,
                top,
                0,
                0,
                User32.SWP_NOSIZE | User32.SWP_NOZORDER | User32.SWP_NOACTIVATE);
            return;
        }

        // This is only a pre-handle fallback. ShowBreak positions the window
        // after Show(), so the physical-pixel path above is normally used.
        window.Left = area.Right - window.Width - margin;
        window.Top = area.Bottom - window.Height - margin;
    }
}
