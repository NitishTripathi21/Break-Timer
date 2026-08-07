using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using BreakReminder.Interop;
using BreakReminder.Services;
using BreakReminder.ViewModels;

namespace BreakReminder.Views;

public partial class MainWindow : Window
{
    private readonly Action _onHidden;
    private readonly Action _onSettings;
    private bool _allowClose;

    public MainWindow(
        MainViewModel viewModel,
        CaptureProtectionService captureProtection,
        Action onHidden,
        Action onSettings)
    {
        InitializeComponent();
        DataContext = viewModel;
        _onHidden = onHidden;
        _onSettings = onSettings;
        captureProtection.Register(this);
    }

    public void ShowAndActivate()
    {
        var appearing = !IsVisible;
        Show();
        WindowState = WindowState.Normal;
        Activate();
        Topmost = true;
        Topmost = false;
        Focus();

        // Only animate an actual appearance. Re-activating a window already on
        // screen should not make it flicker.
        if (appearing)
        {
            WindowEntrance.Play(this, RootScale, (DataContext as MainViewModel)?.ReduceMotion is true);
        }
    }

    public void CloseForExit()
    {
        _allowClose = true;
        Close();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => HideToTray();

    private void SettingsButton_Click(object sender, RoutedEventArgs e) => _onSettings();

    // The minute boxes accept partial input while being typed. Editing ends on
    // focus loss or Enter, which is where the value snaps to its allowed range.
    private void MinutesBox_LostFocus(object sender, RoutedEventArgs e) =>
        (DataContext as MainViewModel)?.CommitMinuteEdits();

    private void MinutesBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key is not Key.Enter) return;
        (DataContext as MainViewModel)?.CommitMinuteEdits();
        e.Handled = true;
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (FindAncestor<System.Windows.Controls.Button>(e.OriginalSource as DependencyObject) is not null) return;
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private static T? FindAncestor<T>(DependencyObject? source)
        where T : DependencyObject
    {
        while (source is not null)
        {
            if (source is T match) return match;
            source = System.Windows.Media.VisualTreeHelper.GetParent(source);
        }

        return null;
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (_allowClose)
        {
            base.OnClosing(e);
            return;
        }
        e.Cancel = true;
        HideToTray();
    }

    private void HideToTray()
    {
        Hide();
        _onHidden();
    }
}
