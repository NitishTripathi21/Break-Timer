using System.Windows;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using BreakReminder.Interop;

namespace BreakReminder.Services;

public sealed class CaptureProtectionService
{
    private readonly HashSet<Window> _windows = [];
    private readonly LoggingService _log;
    private bool _enabled;

    public CaptureProtectionService(bool enabled, LoggingService log)
    {
        _enabled = enabled;
        _log = log;
    }

    public bool Enabled => _enabled;

    public void Register(Window window)
    {
        if (!_windows.Add(window)) return;
        window.SourceInitialized += OnSourceInitialized;
        window.Closed += OnClosed;
        if (new WindowInteropHelper(window).Handle != IntPtr.Zero) Apply(window);
    }

    public void SetEnabled(bool enabled)
    {
        _enabled = enabled;
        foreach (var window in _windows.ToArray()) Apply(window);
    }

    public bool Apply(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero) return false;
        var affinity = _enabled ? User32.WDA_EXCLUDEFROMCAPTURE : User32.WDA_NONE;
        var result = User32.SetWindowDisplayAffinity(handle, affinity);
        if (!result)
        {
            _log.Warn($"SetWindowDisplayAffinity failed for {window.GetType().Name}; Win32 error {Marshal.GetLastWin32Error()}.");
        }
        return result;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        if (sender is Window window) Apply(window);
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        if (sender is not Window window) return;
        window.SourceInitialized -= OnSourceInitialized;
        window.Closed -= OnClosed;
        _windows.Remove(window);
    }
}
