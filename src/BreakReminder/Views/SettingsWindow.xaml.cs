using System.Windows;
using System.Windows.Input;
using BreakReminder.Services;
using BreakReminder.ViewModels;

namespace BreakReminder.Views;

public partial class SettingsWindow : Window
{
    private bool _allowClose;
    public event Action? RateRequested;

    public SettingsWindow(
        MainViewModel viewModel,
        CaptureProtectionService captureProtection)
    {
        InitializeComponent();
        DataContext = viewModel;
        captureProtection.Register(this);
    }

    public void ShowAndActivate()
    {
        var appearing = !IsVisible;
        if (appearing)
        {
            PositionNextToOwner();
            Show();
        }

        WindowState = WindowState.Normal;
        Activate();
        Topmost = true;
        Topmost = false;
        Focus();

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

    private void PositionNextToOwner()
    {
        if (Owner is not Window owner) return;

        var workArea = SystemParameters.WorkArea;
        var left = owner.Left + owner.ActualWidth + 12;
        if (left + Width > workArea.Right) left = owner.Left - Width - 12;
        if (left < workArea.Left) left = workArea.Left + 12;

        var top = Math.Clamp(owner.Top, workArea.Top + 12, workArea.Bottom - Height - 12);
        Left = left;
        Top = top;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Hide();
    private void RateButton_Click(object sender, RoutedEventArgs e) => RateRequested?.Invoke();

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (FindAncestor<System.Windows.Controls.Button>(e.OriginalSource as DependencyObject) is not null) return;
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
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
        Hide();
    }
}
