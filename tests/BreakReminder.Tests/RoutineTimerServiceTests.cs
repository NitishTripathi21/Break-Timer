using Microsoft.Win32;
using BreakReminder.Models;
using BreakReminder.Services;

namespace BreakReminder.Tests;

[TestClass]
public sealed class RoutineTimerServiceTests
{
    [TestMethod]
    public void OnlyElapsedBreaksCountForRatingNotSkippedOrRestoredPhases()
    {
        var clock = new FakeClock();
        using var timer = CreateTimer(clock, new FakeActivity { Active = true });
        var completed = 0;
        timer.BreakCompleted += () => completed++;
        timer.Start();
        timer.TakeBreakNow();
        timer.IgnoreBreak();
        timer.Stop();
        timer.Restore(new PersistedRoutineState
        {
            Phase = RoutinePhase.Break, Status = TimerStatus.Running,
            RemainingSeconds = 5, SavedAtUtc = clock.UtcNow.AddMinutes(-5)
        });
        Assert.AreEqual(0, completed);
        timer.TakeBreakNow();
        clock.Advance(TimeSpan.FromMinutes(2));
        timer.Tick();
        timer.Tick();
        Assert.AreEqual(1, completed);
    }

    [TestMethod]
    public void WorkAndBreakTransitionsRepeat()
    {
        var clock = new FakeClock();
        var activity = new FakeActivity { Active = true };
        using var timer = CreateTimer(clock, activity);

        timer.Start();
        clock.Advance(TimeSpan.FromMinutes(5));
        timer.Tick();

        Assert.AreEqual(RoutinePhase.Break, timer.Snapshot.Phase);
        Assert.AreEqual(TimerStatus.Running, timer.Snapshot.Status);

        clock.Advance(TimeSpan.FromMinutes(2));
        timer.Tick();
        Assert.AreEqual(RoutinePhase.Work, timer.Snapshot.Phase);
    }

    [TestMethod]
    public void ActiveUseModePausesWhileIdle()
    {
        var clock = new FakeClock();
        var activity = new FakeActivity { Active = true };
        using var timer = CreateTimer(clock, activity);

        timer.Start();
        clock.Advance(TimeSpan.FromMinutes(2));
        timer.Tick();
        var remainingAfterActiveUse = timer.Snapshot.Remaining;

        activity.Active = false;
        clock.Advance(TimeSpan.FromMinutes(10));
        timer.Tick();

        Assert.AreEqual(remainingAfterActiveUse, timer.Snapshot.Remaining);
    }

    [TestMethod]
    public void PauseFreezesTheCurrentPhase()
    {
        var clock = new FakeClock();
        var activity = new FakeActivity { Active = true };
        using var timer = CreateTimer(clock, activity);

        timer.Start();
        clock.Advance(TimeSpan.FromMinutes(1));
        timer.Tick();
        timer.Pause();
        var paused = timer.Snapshot.Remaining;

        clock.Advance(TimeSpan.FromMinutes(20));
        timer.Tick();

        Assert.AreEqual(TimerStatus.Paused, timer.Snapshot.Status);
        Assert.AreEqual(paused, timer.Snapshot.Remaining);
    }

    [TestMethod]
    public void IgnoringBreakStartsFreshWorkPhase()
    {
        var clock = new FakeClock();
        var activity = new FakeActivity { Active = true };
        using var timer = CreateTimer(clock, activity);

        timer.Start();
        clock.Advance(TimeSpan.FromMinutes(5));
        timer.Tick();
        timer.IgnoreBreak();

        Assert.AreEqual(RoutinePhase.Work, timer.Snapshot.Phase);
        Assert.AreEqual(TimeSpan.FromMinutes(5), timer.Snapshot.Remaining);
    }

    [TestMethod]
    public void LockedSessionContinuesCountingDown()
    {
        var clock = new FakeClock();
        var activity = new FakeActivity { Active = true };
        using var timer = CreateTimer(clock, activity);

        timer.Start();
        clock.Advance(TimeSpan.FromMinutes(1));
        timer.Tick();
        activity.Locked = true;
        var remaining = timer.Snapshot.Remaining;
        clock.Advance(TimeSpan.FromMinutes(15));
        timer.Tick();

        Assert.AreEqual(RoutinePhase.Break, timer.Snapshot.Phase);
        Assert.AreEqual(TimeSpan.FromMinutes(2), timer.Snapshot.Remaining);
        Assert.IsTrue(timer.Snapshot.Remaining < remaining);
    }

    [TestMethod]
    public void SuspendedSessionPreservesRemainingTime()
    {
        var clock = new FakeClock();
        var activity = new FakeActivity { Active = true };
        using var timer = CreateTimer(clock, activity);

        timer.Start();
        clock.Advance(TimeSpan.FromMinutes(1));
        timer.Tick();
        activity.Suspended = true;
        var remaining = timer.Snapshot.Remaining;
        clock.Advance(TimeSpan.FromMinutes(15));
        timer.Tick();

        Assert.AreEqual(RoutinePhase.Work, timer.Snapshot.Phase);
        Assert.AreEqual(remaining, timer.Snapshot.Remaining);
    }

    [TestMethod]
    public void RestoreContinuesFromSavedRemainingTime()
    {
        var clock = new FakeClock();
        var activity = new FakeActivity { Active = true };
        using var original = CreateTimer(clock, activity);
        original.Start();
        clock.Advance(TimeSpan.FromMinutes(1));
        original.Tick();
        var saved = original.ExportState();

        using var restored = CreateTimer(clock, activity);
        restored.Restore(saved);

        Assert.AreEqual(RoutinePhase.Work, restored.Snapshot.Phase);
        Assert.AreEqual(TimerStatus.Running, restored.Snapshot.Status);
        Assert.AreEqual(TimeSpan.FromMinutes(4), restored.Snapshot.Remaining);
    }

    [TestMethod]
    public void RestoreExpiresABreakThatEndedWhileTheAppWasClosed()
    {
        var clock = new FakeClock();
        var activity = new FakeActivity { Active = true };
        using var original = CreateTimer(clock, activity);
        original.Start();
        clock.Advance(TimeSpan.FromMinutes(5));
        original.Tick();
        var saved = original.ExportState();
        Assert.AreEqual(RoutinePhase.Break, saved.Phase);

        clock.Advance(TimeSpan.FromMinutes(30));

        using var restored = CreateTimer(clock, activity);
        restored.Restore(saved);

        Assert.AreEqual(RoutinePhase.Work, restored.Snapshot.Phase);
        Assert.AreEqual(TimeSpan.FromMinutes(5), restored.Snapshot.Remaining);
    }

    [TestMethod]
    public void RestoreKeepsABreakThatIsStillRunning()
    {
        var clock = new FakeClock();
        var activity = new FakeActivity { Active = true };
        using var original = CreateTimer(clock, activity);
        original.Start();
        clock.Advance(TimeSpan.FromMinutes(5));
        original.Tick();
        var saved = original.ExportState();

        clock.Advance(TimeSpan.FromSeconds(20));

        using var restored = CreateTimer(clock, activity);
        restored.Restore(saved);

        Assert.AreEqual(RoutinePhase.Break, restored.Snapshot.Phase);
        Assert.AreEqual(TimeSpan.FromMinutes(2), restored.Snapshot.Remaining);
    }

    [TestMethod]
    public void RestoreDoesNotChargeWorkTimeForTimeTheAppWasClosed()
    {
        var clock = new FakeClock();
        var activity = new FakeActivity { Active = true };
        using var original = CreateTimer(clock, activity);
        original.Start();
        clock.Advance(TimeSpan.FromMinutes(1));
        original.Tick();
        var saved = original.ExportState();

        clock.Advance(TimeSpan.FromHours(3));

        using var restored = CreateTimer(clock, activity);
        restored.Restore(saved);

        Assert.AreEqual(RoutinePhase.Work, restored.Snapshot.Phase);
        Assert.AreEqual(TimeSpan.FromMinutes(4), restored.Snapshot.Remaining);
    }

    [TestMethod]
    public void DisposedTimerIgnoresFurtherCommands()
    {
        var clock = new FakeClock();
        var activity = new FakeActivity { Active = true };
        var timer = CreateTimer(clock, activity);
        timer.Start();
        timer.Pause();
        timer.Dispose();

        timer.Resume();
        timer.ResetCurrentPhase();
        timer.TakeBreakNow();
        timer.IgnoreBreak();
        timer.Stop();
        timer.Tick();

        Assert.AreEqual(TimerStatus.Paused, timer.Snapshot.Status);
        Assert.AreEqual(RoutinePhase.Work, timer.Snapshot.Phase);
    }

    [TestMethod]
    public void OnlyLockAndUnlockChangeTheLockState()
    {
        Assert.IsTrue(WindowsActiveUserService.MapLockState(SessionSwitchReason.SessionLock));
        Assert.IsFalse(WindowsActiveUserService.MapLockState(SessionSwitchReason.SessionUnlock));
        Assert.IsNull(WindowsActiveUserService.MapLockState(SessionSwitchReason.RemoteDisconnect));
        Assert.IsNull(WindowsActiveUserService.MapLockState(SessionSwitchReason.RemoteConnect));
        Assert.IsNull(WindowsActiveUserService.MapLockState(SessionSwitchReason.ConsoleConnect));
    }

    private static RoutineTimerService CreateTimer(FakeClock clock, FakeActivity activity)
    {
        var root = TestPaths.CreateScratchDirectory();
        var settings = new AppSettings { WorkMinutes = 5, BreakMinutes = 2 };
        return new RoutineTimerService(settings, activity, new LoggingService(root), clock, false);
    }

    private sealed class FakeClock : ITimeProvider
    {
        public DateTimeOffset UtcNow { get; private set; } = DateTimeOffset.UtcNow;
        public void Advance(TimeSpan duration) => UtcNow += duration;
    }

    private sealed class FakeActivity : IActiveUserService
    {
        public bool Active { get; set; }
        public bool Locked { get; set; }
        public bool Suspended { get; set; }
        public bool IsSessionLocked => Locked;
        public bool IsSuspended => Suspended;
        public event Action? AvailabilityChanged
        {
            add { }
            remove { }
        }
        public bool IsUserActive(TimeSpan idleThreshold) => Active && !Locked && !Suspended;
        public void Dispose() { }
    }
}
