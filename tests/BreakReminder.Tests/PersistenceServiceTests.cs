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
        Assert.IsTrue(settings.ConfettiEnabled);
    }

    [TestMethod]
    public void SavingUnchangedSettingsSkipsTheWrite()
    {
        var root = TestPaths.CreateScratchDirectory();
        var service = new SettingsService(new LoggingService(root), root);
        var settings = new AppSettings { WorkMinutes = 25 };
        service.Save(settings);

        var path = Path.Combine(root, "settings.json");
        File.Delete(path);
        service.Save(settings);

        Assert.IsFalse(File.Exists(path), "An unchanged save should not touch the disk.");

        settings.WorkMinutes = 26;
        service.Save(settings);

        Assert.IsTrue(File.Exists(path), "A changed save must still be written.");
    }

    [TestMethod]
    public void SettingsRoundTripNormalizesValues()
    {
        var root = TestPaths.CreateScratchDirectory();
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
        var root = TestPaths.CreateScratchDirectory();
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "runtime-state.json"), "not-json");
        var service = new RuntimeStateService(new LoggingService(root), root);

        Assert.IsNull(service.Load());
    }

    [TestMethod]
    public void RuntimeStateRoundTrips()
    {
        var root = TestPaths.CreateScratchDirectory();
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
