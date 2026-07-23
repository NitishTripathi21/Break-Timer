using BreakReminder.Models;
using BreakReminder.Services;

namespace BreakReminder.Tests;

[TestClass]
public sealed class PersistenceServiceTests
{
    [TestMethod]
    public void NewSettingsUsePomodoroDefaults()
    {
        var settings = new AppSettings();

        Assert.AreEqual(30, settings.WorkMinutes);
        Assert.AreEqual(5, settings.BreakMinutes);
        Assert.IsTrue(settings.ResumePreviousRoutine);
    }

    [TestMethod]
    public void SettingsRoundTripNormalizesValues()
    {
        var root = Path.Combine(Path.GetTempPath(), "BreakReminderTests", Guid.NewGuid().ToString("N"));
        var log = new LoggingService(root);
        var service = new SettingsService(log, root);
        service.Save(new AppSettings { WorkMinutes = 999, BreakMinutes = 0 });

        var loaded = service.Load();

        Assert.AreEqual(480, loaded.WorkMinutes);
        Assert.AreEqual(1, loaded.BreakMinutes);
    }

    [TestMethod]
    public void CorruptRuntimeStateFallsBackToNull()
    {
        var root = Path.Combine(Path.GetTempPath(), "BreakReminderTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "runtime-state.json"), "not-json");
        var service = new RuntimeStateService(new LoggingService(root), root);

        Assert.IsNull(service.Load());
    }

    [TestMethod]
    public void RuntimeStateRoundTrips()
    {
        var root = Path.Combine(Path.GetTempPath(), "BreakReminderTests", Guid.NewGuid().ToString("N"));
        var service = new RuntimeStateService(new LoggingService(root), root);
        service.Save(new PersistedRoutineState
        {
            Phase = RoutinePhase.Break,
            Status = TimerStatus.Paused,
            RemainingSeconds = 123,
            WorkMinutes = 50,
            BreakMinutes = 10
        });

        var loaded = service.Load();

        Assert.IsNotNull(loaded);
        Assert.AreEqual(RoutinePhase.Break, loaded!.Phase);
        Assert.AreEqual(TimerStatus.Paused, loaded.Status);
        Assert.AreEqual(123, loaded.RemainingSeconds);
    }
}
