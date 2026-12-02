using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BreakReminder.Models;
using BreakReminder.Services;
using BreakReminder.ViewModels;
using BreakReminder.Views;

namespace BreakReminder.Tests;

/// <summary>
/// Produces the Store listing screenshots. Set BREAKREMINDER_STORE_DIR to a
/// folder to generate them; otherwise this does nothing.
/// </summary>
/// <remarks>
/// The windows are layered, so they cannot be captured from the screen: a grab
/// picks up whatever is in front of them and PrintWindow returns black. They
/// are rendered from the visual tree instead, which also means the timer can be
/// posed at a readable moment rather than caught at whatever it happened to
/// show.
/// </remarks>
[TestClass]
[DoNotParallelize]
public sealed class StoreScreenshots
{
    private const int CanvasWidth = 1366;
    private const int CanvasHeight = 768;

    [TestMethod]
    public void GenerateStoreScreenshots()
    {
        var directory = Environment.GetEnvironmentVariable("BREAKREMINDER_STORE_DIR");
        if (string.IsNullOrWhiteSpace(directory)) return;
        Directory.CreateDirectory(directory);

        WpfHost.Run(() => Compose(directory));
    }

    private static void Compose(string directory)
    {
        var log = new LoggingService(TestPaths.CreateScratchDirectory());
        var capture = new CaptureProtectionService(false, log);
        var display = new DisplayService();

        // Posed mid-work, so the ring is partly swept and the clock reads a
        // believable time rather than a full or empty phase.
        var working = new Pose(log, new AppSettings { WorkMinutes = 30, BreakMinutes = 5 });
        working.Clock.Advance(TimeSpan.FromMinutes(11) + TimeSpan.FromSeconds(18));
        working.Timer.Tick();

        var resting = new Pose(log, new AppSettings { WorkMinutes = 30, BreakMinutes = 5 });
        resting.Timer.TakeBreakNow();
        resting.Clock.Advance(TimeSpan.FromMinutes(1) + TimeSpan.FromSeconds(12));
        resting.Timer.Tick();

        var configured = new Pose(log, new AppSettings
        {
            WorkMinutes = 30,
            BreakMinutes = 5,
            StartWithWindows = true,
            SoundEnabled = true,
            ConfettiEnabled = true,
            CaptureProtectionEnabled = true
        });

        using var workingViewModel = new MainViewModel(working.Timer, working.Settings);
        using var breakViewModel = new BreakViewModel(resting.Timer);
        using var settingsViewModel = new MainViewModel(configured.Timer, configured.Settings) { CanControlStartup = false };
        workingViewModel.Refresh();

        var mainWindow = new MainWindow(workingViewModel, capture, () => { }, () => { });
        var breakWindow = new BreakWindow(breakViewModel, capture, display);
        var settingsWindow = new SettingsWindow(settingsViewModel, capture);

        Save(directory, "01-timer.png", mainWindow, "Work and break periods, on your schedule");
        Save(directory, "02-break.png", breakWindow, "A gentle nudge when it is time to stand up");
        Save(directory, "03-settings.png", settingsWindow, "Your timing, notification and privacy preferences");
        var pomodoro = new Pose(log, new AppSettings { WorkMinutes = 25, BreakMinutes = 5 });
        using var pomodoroViewModel = new MainViewModel(pomodoro.Timer, pomodoro.Settings);
        var pomodoroWindow = new MainWindow(pomodoroViewModel, capture, () => { }, () => { });
        Save(directory, "04-pomodoro.png", pomodoroWindow, "A 25-minute focus session, then a 5-minute break");
        pomodoroWindow.Close();
        pomodoro.Timer.Dispose();
        SaveStoreLogo(directory);

        foreach (var window in new Window[] { mainWindow, breakWindow, settingsWindow }) window.Close();
    }

    private static void Save(string directory, string name, Window window, string caption)
    {
        if (window.Content is not FrameworkElement root) return;

        var width = window.Width;
        var height = double.IsNaN(window.Height) ? 220 : window.Height;
        root.Measure(new Size(width, height));
        root.Arrange(new Rect(new Size(width, height)));
        root.UpdateLayout();

        // Rendered at twice the canvas scale so the window stays crisp after it
        // is placed; Store screenshots are viewed large.
        var shot = new RenderTargetBitmap((int)(width * 2), (int)(height * 2), 192, 192, PixelFormats.Pbgra32);
        shot.Render(root);

        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            var background = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops =
                {
                    new GradientStop(Color.FromRgb(0xED, 0xF6, 0xF7), 0),
                    new GradientStop(Color.FromRgb(0xDC, 0xEC, 0xF0), 0.55),
                    new GradientStop(Color.FromRgb(0xCB, 0xDF, 0xE6), 1)
                }
            };
            context.DrawRectangle(background, null, new Rect(0, 0, CanvasWidth, CanvasHeight));

            var text = new FormattedText(
                caption,
                CultureInfo.GetCultureInfo("en-us"),
                FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI Variable Display, Segoe UI"),
                    FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
                30,
                new SolidColorBrush(Color.FromRgb(0x1B, 0x33, 0x38)),
                96);
            context.DrawText(text, new Point((CanvasWidth - text.Width) / 2, 74));

            // Enlarging past logical size is fine here: the source was rendered
            // at twice the canvas scale, so there is real detail to draw on.
            var available = CanvasHeight - 210.0;
            var scale = Math.Min(1.55, available / height);
            var drawnWidth = width * scale;
            var drawnHeight = height * scale;
            var origin = new Point((CanvasWidth - drawnWidth) / 2, 150 + (available - drawnHeight) / 2);
            context.DrawImage(shot, new Rect(origin, new Size(drawnWidth, drawnHeight)));
        }

        var canvas = new RenderTargetBitmap(CanvasWidth, CanvasHeight, 96, 96, PixelFormats.Pbgra32);
        canvas.Render(visual);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(canvas));
        using var stream = File.Create(Path.Combine(directory, name));
        encoder.Save(stream);
    }

    /// <summary>
    /// The 300x300 logo the Store listing asks for, drawn from the app logo
    /// with a little breathing room so it is not flush to the edge.
    /// </summary>
    private static void SaveStoreLogo(string directory)
    {
        const int side = 300;
        var source = new BitmapImage(new Uri("pack://application:,,,/BreakReminder;component/Assets/Artwork/Logo.png"));

        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            const double inset = side * 0.08;
            context.DrawImage(source, new Rect(inset, inset, side - inset * 2, side - inset * 2));
        }

        var canvas = new RenderTargetBitmap(side, side, 96, 96, PixelFormats.Pbgra32);
        canvas.Render(visual);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(canvas));
        using var stream = File.Create(Path.Combine(directory, "store-logo-300.png"));
        encoder.Save(stream);
    }

    /// <summary>A timer and its settings, held at a chosen moment.</summary>
    private sealed class Pose
    {
        public Pose(LoggingService log, AppSettings settings)
        {
            Settings = settings;
            Timer = new RoutineTimerService(settings, new AlwaysActive(), log, Clock, false);
            Timer.Start();
        }

        public AppSettings Settings { get; }
        public RoutineTimerService Timer { get; }
        public StoppedClock Clock { get; } = new();
    }

    private sealed class StoppedClock : ITimeProvider
    {
        public DateTimeOffset UtcNow { get; private set; } = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);
        public void Advance(TimeSpan span) => UtcNow += span;
    }

    private sealed class AlwaysActive : IActiveUserService
    {
        public bool IsSessionLocked => false;
        public bool IsSuspended => false;
        public event Action? AvailabilityChanged { add { } remove { } }
        public bool IsUserActive(TimeSpan idleThreshold) => true;
        public void Dispose() { }
    }
}
