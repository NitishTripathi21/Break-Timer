using Microsoft.Win32;

namespace BreakReminder.Services;

public sealed class StartupService
{
    private const string RunKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";
    private const string ValueName = "BreakReminder";
    private readonly LoggingService _log;

    public StartupService(LoggingService log) => _log = log;

    public bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(ValueName) is not null;
        }
    }

    public void SetEnabled(bool enabled)
    {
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
