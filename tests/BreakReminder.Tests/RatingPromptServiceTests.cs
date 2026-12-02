using BreakReminder.Models;
using BreakReminder.Services;

namespace BreakReminder.Tests;

[TestClass]
public sealed class RatingPromptServiceTests
{
    [TestMethod]
    public void RequiresFiveBreaksAcrossThreeDistinctDaysAndSurvivesReload()
    {
        var settings = new AppSettings();
        var prompt = new RatingPromptService(settings);
        var now = new DateTimeOffset(2026, 11, 20, 12, 0, 0, TimeSpan.Zero);
        for (var i = 0; i < 5; i++) prompt.RecordCompletedBreak(now);
        Assert.IsFalse(prompt.ShouldOffer(now));
        prompt.RecordCompletedBreak(now.AddDays(1));
        Assert.IsFalse(prompt.ShouldOffer(now.AddDays(1)));
        prompt.RecordCompletedBreak(now.AddDays(2));
        Assert.IsTrue(prompt.ShouldOffer(now.AddDays(2)));

        var storage = new SettingsService(new LoggingService(TestPaths.CreateScratchDirectory()), TestPaths.CreateScratchDirectory());
        storage.Save(settings);
        var restored = storage.Load();
        Assert.IsTrue(new RatingPromptService(restored).ShouldOffer(now.AddDays(2)));
        settings.Clone().RatingUseDates.Clear();
        Assert.AreEqual(3, settings.RatingUseDates.Count);
    }

    [TestMethod]
    public void LaterWaitsNinetyDaysAndNeverPersists()
    {
        var now = DateTimeOffset.UtcNow;
        var settings = new AppSettings
        {
            CompletedBreaksForRating = 5,
            RatingUseDates = [new(2026, 11, 20), new(2026, 11, 21), new(2026, 11, 22)]
        };
        var prompt = new RatingPromptService(settings);
        prompt.Defer(now);
        Assert.IsFalse(prompt.ShouldOffer(now.AddDays(89)));
        Assert.IsTrue(prompt.ShouldOffer(now.AddDays(90)));
        prompt.Dismiss();
        var storage = new SettingsService(new LoggingService(TestPaths.CreateScratchDirectory()), TestPaths.CreateScratchDirectory());
        storage.Save(settings);
        Assert.IsFalse(new RatingPromptService(storage.Load()).ShouldOffer(now.AddYears(1)));
    }
}
