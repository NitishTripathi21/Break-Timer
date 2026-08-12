using BreakReminder.Models;
using BreakReminder.Services;
using BreakReminder.ViewModels;

namespace BreakReminder.Tests;

[TestClass]
public sealed class MainViewModelTests
{
    [TestMethod]
    public void ClearingTheWorkBoxLeavesItClearedWhileTyping()
    {
        using var scope = CreateViewModel();

        scope.ViewModel.WorkMinutesText = string.Empty;

        Assert.AreEqual(string.Empty, scope.ViewModel.WorkMinutesText);
    }

    [TestMethod]
    public void AHalfTypedValueRaisesNoSettingsUpdate()
    {
        using var scope = CreateViewModel();
        var updates = 0;
        scope.ViewModel.SettingsUpdated += () => updates++;

        scope.ViewModel.WorkMinutesText = string.Empty;
        scope.ViewModel.WorkMinutesText = "0";

        Assert.AreEqual(0, updates);
    }

    [TestMethod]
    public void TypedMinutesReachTheSettingsWithoutRewritingTheText()
    {
        using var scope = CreateViewModel();

        scope.ViewModel.WorkMinutesText = "4";
        scope.ViewModel.WorkMinutesText = "45";

        Assert.AreEqual("45", scope.ViewModel.WorkMinutesText);
        Assert.AreEqual(45, scope.ViewModel.GetSettings().WorkMinutes);
    }

    [TestMethod]
    public void CommittingAnEmptyBoxRestoresTheValueInEffect()
    {
        using var scope = CreateViewModel();
        scope.ViewModel.WorkMinutesText = "45";
        scope.ViewModel.WorkMinutesText = string.Empty;

        scope.ViewModel.CommitMinuteEdits();

        Assert.AreEqual("45", scope.ViewModel.WorkMinutesText);
        Assert.AreEqual(45, scope.ViewModel.GetSettings().WorkMinutes);
    }

    [TestMethod]
    public void CommittingAnOutOfRangeValueClampsBothTextAndSetting()
    {
        using var scope = CreateViewModel();
        scope.ViewModel.WorkMinutesText = "999";
        scope.ViewModel.BreakMinutesText = "0";

        scope.ViewModel.CommitMinuteEdits();

        Assert.AreEqual("480", scope.ViewModel.WorkMinutesText);
        Assert.AreEqual("1", scope.ViewModel.BreakMinutesText);
        Assert.AreEqual(480, scope.ViewModel.GetSettings().WorkMinutes);
        Assert.AreEqual(1, scope.ViewModel.GetSettings().BreakMinutes);
    }

    [TestMethod]
    public void ReduceMotionRepublishesTheConfettiSetting()
    {
        using var scope = CreateViewModel();
        var changed = new List<string>();
        scope.ViewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName ?? string.Empty);

        scope.ViewModel.ReduceMotion = true;

        CollectionAssert.Contains(changed, nameof(MainViewModel.ConfettiEnabled));
    }

    [TestMethod]
    public void OpeningTheWindowAtStartupNeedsStartupItselfToBeOn()
    {
        using var scope = CreateViewModel();
        scope.ViewModel.CanControlStartup = true;

        Assert.IsFalse(scope.ViewModel.CanChooseStartupWindow, "Nothing to open if the app never starts with Windows.");

        scope.ViewModel.StartWithWindows = true;
        Assert.IsTrue(scope.ViewModel.CanChooseStartupWindow);
    }

    [TestMethod]
    public void WindowsOwningStartupDisablesBothStartupChoices()
    {
        using var scope = CreateViewModel();
        scope.ViewModel.StartWithWindows = true;

        scope.ViewModel.CanControlStartup = false;

        Assert.IsFalse(scope.ViewModel.CanChooseStartupWindow);
        StringAssert.Contains(scope.ViewModel.StartupHint, "Settings");
    }

    private static Scope CreateViewModel()
    {
        var root = TestPaths.CreateScratchDirectory();
        var settings = new AppSettings();
        var activity = new InactiveUser();
        var timer = new RoutineTimerService(settings, activity, new LoggingService(root), null, false);
        return new Scope(new MainViewModel(timer, settings), timer, activity);
    }

    private sealed class Scope(MainViewModel viewModel, RoutineTimerService timer, InactiveUser activity) : IDisposable
    {
        public MainViewModel ViewModel { get; } = viewModel;

        public void Dispose()
        {
            ViewModel.Dispose();
            timer.Dispose();
            activity.Dispose();
        }
    }

    private sealed class InactiveUser : IActiveUserService
    {
        public bool IsSessionLocked => false;
        public bool IsSuspended => false;
        public event Action? AvailabilityChanged
        {
            add { }
            remove { }
        }
        public bool IsUserActive(TimeSpan idleThreshold) => false;
        public void Dispose() { }
    }
}
