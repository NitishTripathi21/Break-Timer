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

    /// <summary>
    /// True while the break card is on screen and not already fading out. The
    /// status toast uses this to decide whether it has to sit clear of it.
    /// </summary>
    public bool IsShowingBreak => IsVisible && !_closing;

    public void ShowBreak()
    {
        _closing = false;
        Opacity = 0;
        Show();
        UpdateLayout();
        _display.PositionBottomRight(this);
        RaiseToFront();
        var animation = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220));
        BeginAnimation(OpacityProperty, animation);
    }

    /// <summary>
    /// Lifts the card above the other windows as it appears, then drops the
    /// always-on-top flag again straight away. A break you never see is no
    /// reminder at all, but pinning the card over everything for its whole
    /// duration is its own annoyance.
    /// </summary>
    private void RaiseToFront()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero) return;

        // NOACTIVATE keeps the caret where it is; this must never interrupt
        // whatever the user is typing.
        const uint flags = User32.SWP_NOMOVE | User32.SWP_NOSIZE | User32.SWP_NOACTIVATE;
        User32.SetWindowPos(handle, User32.HWND_TOPMOST, 0, 0, 0, 0, flags);
        User32.SetWindowPos(handle, User32.HWND_NOTOPMOST, 0, 0, 0, 0, flags);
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
