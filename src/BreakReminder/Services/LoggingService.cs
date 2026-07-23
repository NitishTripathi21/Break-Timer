namespace BreakReminder.Services;

public sealed class LoggingService
{
    private readonly string _path;
    private readonly object _gate = new();

    public LoggingService(string? root = null)
    {
        var directory = root ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BreakReminder");
        Directory.CreateDirectory(Path.Combine(directory, "logs"));
        _path = Path.Combine(directory, "logs", "app.log");
    }

    public void Info(string message) => Write("INFO", message);
    public void Warn(string message) => Write("WARN", message);
    public void Error(string message, Exception? exception = null) =>
        Write("ERROR", exception is null ? message : $"{message}: {exception}");

    private void Write(string level, string message)
    {
        try
        {
            lock (_gate)
            {
                File.AppendAllText(_path,
                    $"{DateTimeOffset.UtcNow:O} [{level}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // Logging must never take down the reminder process.
        }
    }
}
