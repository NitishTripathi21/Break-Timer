using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using BreakReminder.Interop;
using BreakReminder.Services;

namespace BreakReminder.Views;

public partial class StatusWindow : Window
{
    private readonly CaptureProtectionService _captureProtection;
    private readonly DisplayService _display;
    private readonly Func<Window?> _avoid;
    private readonly DispatcherTimer _dismiss = new() { Interval = TimeSpan.FromSeconds(4) };

    // The break card can disappear while a message is still on screen, so the
    // position is re-checked rather than fixed once when the toast opens.
    private readonly DispatcherTimer _reposition = new() { Interval = TimeSpan.FromMilliseconds(200) };

    /// <param name="avoid">
    /// Supplies the window the toast must not cover, or null when there is
    /// nothing to avoid. Called repeatedly, so it reflects the break card
    /// appearing and disappearing rather than its state at one instant.
    /// </param>
    public StatusWindow(CaptureProtectionService captureProtection, DisplayService display, Func<Window?> avoid)
    {
        InitializeComponent();
        _captureProtection = captureProtection;
        _display = display;
        _avoid = avoid;
        _captureProtection.Register(this);
        SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(this).Handle;
            var style = User32.GetWindowLong(handle, User32.GWL_EXSTYLE);
            User32.SetWindowLong(handle, User32.GWL_EXSTYLE, style | User32.WS_EX_NOACTIVATE);
        };
        _dismiss.Tick += (_, _) => { _dismiss.Stop(); FadeOut(); };
        _reposition.Tick += (_, _) => Reposition();
    }

    /// <summary>
    /// Shows a short message in the notification corner, so it reads as coming
    /// from the tray icon.
    /// </summary>
    public void ShowMessage(string message)
    {
        MessageText.Text = message;

        // Release any running fade before setting Opacity, otherwise the
        // animation keeps ownership of the property and the assignment is lost.
        BeginAnimation(OpacityProperty, null);
        Opacity = 0;
        Show();
        UpdateLayout();
        Reposition();
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)));

        _dismiss.Stop();
        _dismiss.Start();
        _reposition.Start();
    }

    private void Reposition() => _display.PositionInNotificationCorner(this, _avoid());

    private void FadeOut()
    {
        _reposition.Stop();
        var animation = new DoubleAnimation(Opacity, 0, TimeSpan.FromMilliseconds(220));
        animation.Completed += (_, _) =>
        {
            Hide();
            BeginAnimation(OpacityProperty, null);
            Opacity = 1;
        };
        BeginAnimation(OpacityProperty, animation);
    }
}
