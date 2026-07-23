using System.Text.Json;
using BreakReminder.Models;

namespace BreakReminder.Services;

public sealed class RuntimeStateService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _path;
    private readonly LoggingService _log;

    public RuntimeStateService(LoggingService log, string? root = null)
    {
        _log = log;
        var directory = root ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BreakReminder");
        Directory.CreateDirectory(directory);
        _path = Path.Combine(directory, "runtime-state.json");
    }

    public PersistedRoutineState? Load()
    {
        try
        {
            if (!File.Exists(_path)) return null;
            return JsonSerializer.Deserialize<PersistedRoutineState>(File.ReadAllText(_path));
        }
        catch (Exception ex)
        {
            _log.Error("Unable to load runtime state", ex);
            return null;
        }
    }

    public void Save(PersistedRoutineState state)
    {
        state.SavedAtUtc = DateTimeOffset.UtcNow;
        var temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(state, JsonOptions));
        if (File.Exists(_path)) File.Replace(temporary, _path, null);
        else File.Move(temporary, _path);
    }
}
