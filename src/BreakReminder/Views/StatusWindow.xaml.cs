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
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(4) };

    public StatusWindow(CaptureProtectionService captureProtection, DisplayService display)
    {
        InitializeComponent();
        _captureProtection = captureProtection;
        _display = display;
        _captureProtection.Register(this);
        SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(this).Handle;
            var style = User32.GetWindowLong(handle, User32.GWL_EXSTYLE);
            User32.SetWindowLong(handle, User32.GWL_EXSTYLE, style | User32.WS_EX_NOACTIVATE);
        };
        _timer.Tick += (_, _) => { _timer.Stop(); FadeOut(); };
    }

    /// <summary>
    /// Shows a short message in the notification corner, so it reads as coming
    /// from the tray icon. <paramref name="avoid"/> keeps it clear of a window
    /// that is already on screen, such as the break card.
    /// </summary>
    public void ShowMessage(string message, Window? avoid = null)
    {
        MessageText.Text = message;

        // Release any running fade before setting Opacity, otherwise the
        // animation keeps ownership of the property and the assignment is lost.
        BeginAnimation(OpacityProperty, null);
        Opacity = 0;
        Show();
        UpdateLayout();
        _display.PositionInNotificationCorner(this, avoid);
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)));

        _timer.Stop();
        _timer.Start();
    }

    private void FadeOut()
    {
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
