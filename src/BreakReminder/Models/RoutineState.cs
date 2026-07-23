namespace BreakReminder.Models;

public sealed class PersistedRoutineState
{
    public int Version { get; set; } = 1;
    public RoutinePhase Phase { get; set; } = RoutinePhase.Stopped;
    public TimerStatus Status { get; set; } = TimerStatus.Stopped;
    public double RemainingSeconds { get; set; }
    public int WorkMinutes { get; set; }
    public int BreakMinutes { get; set; }
    public DateTimeOffset SavedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed record RoutineSnapshot(
    RoutinePhase Phase,
    TimerStatus Status,
    TimeSpan Remaining,
    TimeSpan Duration,
    DateTimeOffset CapturedAtUtc)
{
    public double Progress => Duration <= TimeSpan.Zero
        ? 0
        : Math.Clamp(1 - Remaining.TotalSeconds / Duration.TotalSeconds, 0, 1);
}
