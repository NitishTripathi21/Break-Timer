using System.Windows;
using System.Windows.Interop;
using BreakReminder.Interop;

namespace BreakReminder.Services;

public sealed class GlobalHotkeyService : IDisposable
{
    private const int HotkeyId = 0x4252;
    private HwndSource? _source;
    private IntPtr _handle;

    public event Action? HotkeyPressed;
    public bool IsRegistered { get; private set; }

    public bool Attach(Window window)
    {
        _handle = new WindowInteropHelper(window).Handle;
        _source = HwndSource.FromHwnd(_handle);
        _source?.AddHook(WndProc);
        IsRegistered = _handle != IntPtr.Zero && User32.RegisterHotKey(
            _handle, HotkeyId,
            User32.MOD_CONTROL | User32.MOD_ALT | User32.MOD_SHIFT,
            User32.VK_B);
        return IsRegistered;
    }

    private IntPtr WndProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == User32.WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            HotkeyPressed?.Invoke();
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_handle != IntPtr.Zero && IsRegistered) User32.UnregisterHotKey(_handle, HotkeyId);
        _source?.RemoveHook(WndProc);
        _source = null;
        IsRegistered = false;
    }
}
