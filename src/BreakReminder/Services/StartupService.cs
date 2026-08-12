using Microsoft.Win32;
using BreakReminder.Interop;

namespace BreakReminder.Services;

public sealed class StartupService
{
    private const string RunKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";
    private const string ValueName = "BreakReminder";
    private readonly LoggingService _log;

    public StartupService(LoggingService log) => _log = log;

    /// <summary>
    /// False when running from an MSIX package. Windows redirects registry
    /// writes there, so writing the Run key would appear to succeed and then do
    /// nothing at sign-in. A packaged build declares a startupTask in its
    /// manifest instead, which the user turns on from Settings, Apps, Startup.
    /// </summary>
    public bool IsSupported { get; } = !AppModel.IsPackaged();

    public bool IsEnabled
    {
        get
        {
            if (!IsSupported) return false;
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(ValueName) is not null;
        }
    }

    public void SetEnabled(bool enabled)
    {
        if (!IsSupported)
        {
            _log.Info("Startup is managed by Windows for a packaged build; the Run key was not written.");
            return;
        }

        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (enabled)
            {
                var executable = Environment.ProcessPath ?? string.Empty;
                key.SetValue(ValueName, $"\"{executable}\" --startup");
            }
            else
            {
                key.DeleteValue(ValueName, false);
            }
        }
        catch (Exception ex)
        {
            _log.Error("Unable to update startup registration", ex);
        }
    }
}
