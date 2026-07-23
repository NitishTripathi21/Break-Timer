using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using BreakReminder.Interop;
using BreakReminder.Services;

namespace BreakReminder.Views;

public partial class StatusWindow : Window
{
    private readonly CaptureProtectionService _captureProtection;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };

    public StatusWindow(CaptureProtectionService captureProtection)
    {
        InitializeComponent();
        _captureProtection = captureProtection;
        _captureProtection.Register(this);
        SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(this).Handle;
            var style = User32.GetWindowLong(handle, User32.GWL_EXSTYLE);
            User32.SetWindowLong(handle, User32.GWL_EXSTYLE, style | User32.WS_EX_NOACTIVATE);
        };
        _timer.Tick += (_, _) => { _timer.Stop(); Hide(); };
    }

    public void ShowMessage(string message)
    {
        MessageText.Text = message;
        Left = (SystemParameters.WorkArea.Width - Width) / 2 + SystemParameters.WorkArea.Left;
        Top = SystemParameters.WorkArea.Bottom - Height - 48;
        Show();
        _timer.Stop();
        _timer.Start();
    }
}
