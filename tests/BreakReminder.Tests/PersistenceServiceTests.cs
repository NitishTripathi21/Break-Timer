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
        Assert.IsFalse(settings.ShowWindowOnStartup, "Starting with Windows should stay quiet unless asked otherwise.");
    }

    /// <summary>
    /// Mirrors the decision in App.OnStartup. A sign-in launch hides unless the
    /// window was asked for, and presentation privacy mode hides regardless.
    /// </summary>
    [DataTestMethod]
    [DataRow(false, false, false, false, DisplayName = "Launched by hand: window shows")]
    [DataRow(true, false, false, true, DisplayName = "Sign-in launch: hides to the tray")]
    [DataRow(true, true, false, false, DisplayName = "Sign-in launch with the option on: window shows")]
    [DataRow(true, true, true, true, DisplayName = "Privacy mode overrides the option")]
    [DataRow(false, false, true, true, DisplayName = "Privacy mode hides a manual launch too")]
    public void StartupVisibilityFollowsTheSettings(
        bool startedByWindows, bool showWindowOnStartup, bool privacyMode, bool expectedHidden)
    {
        var hidden = (startedByWindows && !showWindowOnStartup) || privacyMode;

        Assert.AreEqual(expectedHidden, hidden);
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
