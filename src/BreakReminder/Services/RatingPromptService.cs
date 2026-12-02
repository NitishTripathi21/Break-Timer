using BreakReminder.Models;

namespace BreakReminder.Services;

public sealed class RatingPromptService(AppSettings settings)
{
    public void RecordCompletedBreak(DateTimeOffset now)
    {
        settings.CompletedBreaksForRating = Math.Min(5, settings.CompletedBreaksForRating + 1);
        var date = DateOnly.FromDateTime(now.LocalDateTime);
        if (settings.RatingUseDates.Count < 3 && !settings.RatingUseDates.Contains(date))
            settings.RatingUseDates.Add(date);
    }

    public bool ShouldOffer(DateTimeOffset now) =>
        !settings.RatingPromptDismissed && settings.CompletedBreaksForRating >= 5 &&
        settings.RatingUseDates.Count >= 3 &&
        (settings.NextRatingPromptUtc is null || now >= settings.NextRatingPromptUtc);

    public void Defer(DateTimeOffset now) => settings.NextRatingPromptUtc = now.AddDays(90);

    public void Dismiss() => settings.RatingPromptDismissed = true;
}
