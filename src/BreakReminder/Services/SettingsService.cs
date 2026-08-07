using System.Text.Json;
using BreakReminder.Models;

namespace BreakReminder.Services;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _path;
    private readonly LoggingService _log;
    private string? _lastWritten;

    public SettingsService(LoggingService log, string? root = null)
    {
        _log = log;
        var directory = root ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BreakReminder");
        Directory.CreateDirectory(directory);
        _path = Path.Combine(directory, "settings.json");
    }

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(_path)) return new AppSettings();
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_path)) ?? new AppSettings();
            settings.Normalize();
            _lastWritten = JsonSerializer.Serialize(settings, JsonOptions);
            return settings;
        }
        catch (Exception ex)
        {
            _log.Error("Unable to load settings; using defaults", ex);
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        settings.Normalize();
        var content = JsonSerializer.Serialize(settings, JsonOptions);

        // Every checkbox and every keystroke in the minute boxes raises a save.
        // Skipping unchanged content keeps that off the disk.
        if (content == _lastWritten) return;

        AtomicWrite(_path, content);
        _lastWritten = content;
    }

    private void AtomicWrite(string destination, string content)
    {
        var temporary = destination + ".tmp";
        File.WriteAllText(temporary, content);
        if (File.Exists(destination)) File.Replace(temporary, destination, null);
        else File.Move(temporary, destination);
    }
}
