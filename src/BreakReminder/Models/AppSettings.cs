namespace BreakReminder.Models;

public sealed class AppSettings
{
    public int WorkMinutes { get; set; } = 30;
    public int BreakMinutes { get; set; } = 5;
    public WorkTimingMode TimingMode { get; set; } = WorkTimingMode.ActiveUse;
    public int IdleThresholdMinutes { get; set; } = 3;
    public bool StartWithWindows { get; set; }

    /// <summary>
    /// Whether starting with Windows opens the window or slips quietly into the
    /// notification area. Off keeps the original behaviour.
    /// </summary>
    public bool ShowWindowOnStartup { get; set; }
    public bool ResumePreviousRoutine { get; set; } = true;
    public bool SoundEnabled { get; set; } = true;
    public bool ConfettiEnabled { get; set; } = true;
    public bool ReduceMotion { get; set; }
    public bool CaptureProtectionEnabled { get; set; } = true;
    public bool PresentationPrivacyMode { get; set; }
    public int CompletedBreaksForRating { get; set; }
    public List<DateOnly> RatingUseDates { get; set; } = [];
    public DateTimeOffset? NextRatingPromptUtc { get; set; }
    public bool RatingPromptDismissed { get; set; }

    public AppSettings Clone()
    {
        var copy = (AppSettings)MemberwiseClone();
        copy.RatingUseDates = [.. RatingUseDates];
        return copy;
    }

    public void Normalize()
    {
        WorkMinutes = Math.Clamp(WorkMinutes, 1, 480);
        BreakMinutes = Math.Clamp(BreakMinutes, 1, 120);
        IdleThresholdMinutes = Math.Clamp(IdleThresholdMinutes, 1, 60);
        CompletedBreaksForRating = Math.Clamp(CompletedBreaksForRating, 0, 5);
        RatingUseDates = (RatingUseDates ?? []).Distinct().Take(3).ToList();
    }
}
