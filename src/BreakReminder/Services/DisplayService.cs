using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using BreakReminder.Interop;

namespace BreakReminder.Services;

/// <summary>
/// The screen corner that Windows toasts rise from, which follows the taskbar.
/// </summary>
public enum NotificationCorner
{
    BottomRight,
    TopRight,
    BottomLeft
}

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

    /// <summary>
    /// Works out where Windows would raise a toast on the screen that owns the
    /// notification area. The taskbar can sit on any edge, and the tray sits at
    /// its far end, so the corner flips with it.
    /// </summary>
    public static NotificationCorner GetNotificationCorner()
    {
        var screen = Screen.PrimaryScreen ?? Screen.AllScreens[0];
        var bounds = screen.Bounds;
        var work = screen.WorkingArea;

        // A taskbar on top pushes the working area down; on the left it pushes
        // it right. A bottom or right taskbar both keep toasts bottom-right.
        if (work.Top > bounds.Top) return NotificationCorner.TopRight;
        if (work.Left > bounds.Left) return NotificationCorner.BottomLeft;
        return NotificationCorner.BottomRight;
    }

    /// <summary>
    /// Places <paramref name="window"/> where Windows would show a toast, so app
    /// messages appear to come from the tray icon. When <paramref name="avoid"/>
    /// is on screen and would be covered, the window stacks clear of it.
    /// </summary>
    public void PositionInNotificationCorner(Window window, Window? avoid = null, int margin = 16)
    {
        var screen = Screen.PrimaryScreen ?? Screen.AllScreens[0];
        var area = screen.WorkingArea;
        var corner = GetNotificationCorner();
        var handle = new WindowInteropHelper(window).Handle;

        if (handle == IntPtr.Zero || !User32.GetWindowRect(handle, out var rect))
        {
            // Pre-handle fallback only. ShowMessage positions after Show(), so the
            // physical-pixel path below is the one normally taken.
            window.Left = corner is NotificationCorner.BottomLeft
                ? area.Left + margin
                : area.Right - window.Width - margin;
            window.Top = corner is NotificationCorner.TopRight
                ? area.Top + margin
                : area.Bottom - window.Height - margin;
            return;
        }

        var width = rect.Right - rect.Left;
        var height = rect.Bottom - rect.Top;
        var left = corner is NotificationCorner.BottomLeft
            ? area.Left + margin
            : area.Right - width - margin;
        var top = corner is NotificationCorner.TopRight
            ? area.Top + margin
            : area.Bottom - height - margin;

        top = ShiftClearOf(avoid, corner, left, top, width, height, margin);

        if (area.Width >= width) left = Math.Clamp(left, area.Left, area.Right - width);
        else left = area.Left;

        if (area.Height >= height) top = Math.Clamp(top, area.Top, area.Bottom - height);
        else top = area.Top;

        User32.SetWindowPos(
            handle,
            IntPtr.Zero,
            left,
            top,
            0,
            0,
            User32.SWP_NOSIZE | User32.SWP_NOZORDER | User32.SWP_NOACTIVATE);
    }

    /// <summary>
    /// Moves the candidate position away from the taskbar edge if it would land
    /// on top of a window that is already showing, such as the break card.
    /// </summary>
    private static int ShiftClearOf(
        Window? avoid,
        NotificationCorner corner,
        int left,
        int top,
        int width,
        int height,
        int margin)
    {
        if (avoid is null || !avoid.IsVisible) return top;

        var avoidHandle = new WindowInteropHelper(avoid).Handle;
        if (avoidHandle == IntPtr.Zero || !User32.GetWindowRect(avoidHandle, out var other)) return top;

        var overlaps = left < other.Right && left + width > other.Left &&
                       top < other.Bottom && top + height > other.Top;
        if (!overlaps) return top;

        return corner is NotificationCorner.TopRight
            ? other.Bottom + margin
            : other.Top - height - margin;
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
