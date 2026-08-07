using System.Windows;
using BreakReminder.Models;
using BreakReminder.Services;
using BreakReminder.ViewModels;
using BreakReminder.Views;

namespace BreakReminder.Tests;

/// <summary>
/// Loads every window against the real application resources. A StaticResource
/// that does not resolve is a XAML-load failure at runtime, not a compile error,
/// so nothing else in the build catches it.
/// </summary>
/// <remarks>
/// Runs alone: it creates the single WPF <see cref="Application"/> instance, and
/// it has to do that on an STA thread.
/// </remarks>
[TestClass]
[DoNotParallelize]
public sealed class WindowLoadTests
{
    [TestMethod]
    public void EveryWindowLoadsAgainstTheApplicationResources()
    {
        Exception? failure = null;

        var thread = new Thread(() =>
        {
            App? app = null;
            try
            {
                app = new App();
                app.InitializeComponent();

                var log = new LoggingService(TestPaths.CreateScratchDirectory());
                var settings = new AppSettings();
                var capture = new CaptureProtectionService(false, log);
                var display = new DisplayService();
                using var activity = new StubUser();
                using var timer = new RoutineTimerService(settings, activity, log, null, false);
                using var mainViewModel = new MainViewModel(timer, settings);
                using var breakViewModel = new BreakViewModel(timer);

                var windows = new Window[]
                {
                    new MainWindow(mainViewModel, capture, () => { }, () => { }),
                    new SettingsWindow(mainViewModel, capture),
                    new BreakWindow(breakViewModel, capture, display),
                    new StatusWindow(capture, display),
                    new ConfettiOverlayWindow(capture)
                };

                foreach (var window in windows) window.Close();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                // Releases Application.Current so the rest of the assembly runs
                // without a dispatcher that nothing is pumping.
                try { app?.Shutdown(); } catch { /* nothing was started */ }
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.IsNull(failure, $"A window failed to load: {failure}");
    }

    private sealed class StubUser : IActiveUserService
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
