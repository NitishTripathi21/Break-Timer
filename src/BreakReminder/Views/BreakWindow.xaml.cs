using System.Windows;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Media.Animation;
using BreakReminder.Interop;
using BreakReminder.Services;
using BreakReminder.ViewModels;

namespace BreakReminder.Views;

public partial class BreakWindow : Window
{
    private readonly DisplayService _display;
    private bool _closing;

    public BreakWindow(
        BreakViewModel viewModel,
        CaptureProtectionService captureProtection,
        DisplayService display)
    {
        InitializeComponent();
        DataContext = viewModel;
        _display = display;
        captureProtection.Register(this);
        SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(this).Handle;
            var style = User32.GetWindowLong(handle, User32.GWL_EXSTYLE);
            User32.SetWindowLong(handle, User32.GWL_EXSTYLE, style | User32.WS_EX_NOACTIVATE);
        };
    }

    public void ShowBreak()
    {
        _closing = false;
        Opacity = 0;
        Show();
        UpdateLayout();
        _display.PositionBottomRight(this);
        var animation = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220));
        BeginAnimation(OpacityProperty, animation);
    }

    private void OnHeaderMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;

        try
        {
            DragMove();
            e.Handled = true;
        }
        catch (InvalidOperationException)
        {
            // The popup may be closing at the exact moment the header is clicked.
        }
    }

    public void HideBreak()
    {
        if (!IsVisible || _closing) return;
        _closing = true;
        var animation = new DoubleAnimation(Opacity, 0, TimeSpan.FromMilliseconds(180));
        animation.Completed += (_, _) =>
        {
            Hide();
            Opacity = 1;
            _closing = false;
        };
        BeginAnimation(OpacityProperty, animation);
    }
}
