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
                    new StatusWindow(capture, display, () => null),
                    new ConfettiOverlayWindow(capture)
                };

                RenderProof(windows[0], "main");
                RenderProof(windows[1], "settings");
                RenderProof(windows[2], "break");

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

    /// <summary>
    /// Renders a window to a PNG so the layout can be inspected without a
    /// screen. Screen capture cannot be trusted for these windows: they are
    /// layered, so PrintWindow returns black and CopyFromScreen picks up
    /// whatever happens to be in front. Off by default; set
    /// BREAKREMINDER_RENDER_DIR to a folder to collect the images.
    /// </summary>
    private static void RenderProof(Window window, string name)
    {
        var directory = Environment.GetEnvironmentVariable("BREAKREMINDER_RENDER_DIR");
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory)) return;
        if (window.Content is not FrameworkElement root) return;

        // Taken from the window rather than passed in, so resizing a window in
        // XAML cannot leave these renders quietly mismatched.
        var width = (int)window.Width;
        var height = double.IsNaN(window.Height) ? 200 : (int)window.Height;
        var size = new Size(width, height);
        root.Measure(size);
        root.Arrange(new Rect(size));
        root.UpdateLayout();

        var target = new System.Windows.Media.Imaging.RenderTargetBitmap(
            width * 2, height * 2, 192, 192, System.Windows.Media.PixelFormats.Pbgra32);
        target.Render(root);

        var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(target));
        var path = Path.Combine(directory, $"render-{name}.png");
        using var stream = File.Create(path);
        encoder.Save(stream);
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
