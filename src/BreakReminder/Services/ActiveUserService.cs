using Microsoft.Win32;
using System.Runtime.InteropServices;
using BreakReminder.Interop;

namespace BreakReminder.Services;

public interface IActiveUserService : IDisposable
{
    bool IsSessionLocked { get; }
    bool IsSuspended { get; }
    bool IsUserActive(TimeSpan idleThreshold);
    event Action? AvailabilityChanged;
}

public sealed class WindowsActiveUserService : IActiveUserService
{
    private volatile bool _isSessionLocked;
    private volatile bool _isSuspended;

    public bool IsSessionLocked => _isSessionLocked;
    public bool IsSuspended => _isSuspended;
    public event Action? AvailabilityChanged;

    public WindowsActiveUserService()
    {
        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
    }

    public bool IsUserActive(TimeSpan idleThreshold)
    {
        if (IsSessionLocked || IsSuspended) return false;
        var info = new User32.LastInputInfo
        {
            cbSize = (uint)Marshal.SizeOf<User32.LastInputInfo>()
        };
        if (!User32.GetLastInputInfo(ref info)) return false;

        var idleMilliseconds = unchecked((uint)Environment.TickCount - info.dwTime);
        return idleMilliseconds <= idleThreshold.TotalMilliseconds;
    }

    private void OnSessionSwitch(object? sender, SessionSwitchEventArgs e)
    {
        _isSessionLocked = e.Reason is SessionSwitchReason.SessionLock;
        if (e.Reason is SessionSwitchReason.SessionUnlock) _isSessionLocked = false;
        AvailabilityChanged?.Invoke();
    }

    private void OnPowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode is PowerModes.Suspend) _isSuspended = true;
        if (e.Mode is PowerModes.Resume) _isSuspended = false;
        AvailabilityChanged?.Invoke();
    }

    public void Dispose()
    {
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
    }
}
