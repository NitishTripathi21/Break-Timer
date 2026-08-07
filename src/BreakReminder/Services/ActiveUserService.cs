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

    /// <summary>
    /// Maps a session switch to the lock state it implies, or null when it
    /// implies nothing. Only lock and unlock describe the lock state: remote
    /// connect/disconnect and console switches happen just as readily while the
    /// session stays locked, so treating them as an unlock reports the user as
    /// present when they are not.
    /// </summary>
    public static bool? MapLockState(SessionSwitchReason reason) => reason switch
    {
        SessionSwitchReason.SessionLock => true,
        SessionSwitchReason.SessionUnlock => false,
        _ => null
    };

    private void OnSessionSwitch(object? sender, SessionSwitchEventArgs e)
    {
        if (MapLockState(e.Reason) is not { } locked) return;
        _isSessionLocked = locked;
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
