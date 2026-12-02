using System.Media;
using System.Windows;
using Forms = System.Windows.Forms;
using System.Windows.Threading;
using BreakReminder.Models;
using BreakReminder.Services;
using BreakReminder.ViewModels;
using BreakReminder.Views;

namespace BreakReminder;

public partial class App : System.Windows.Application
{
    private LoggingService? _log;
    private SettingsService? _settingsService;
    private RuntimeStateService? _runtimeStateService;
    private SingleInstanceService? _singleInstance;
    private WindowsActiveUserService? _activity;
    private RoutineTimerService? _timer;
    private MainViewModel? _mainViewModel;
    private MainWindow? _mainWindow;
    private SettingsWindow? _settingsWindow;
    private BreakWindow? _breakWindow;
    private BreakViewModel? _breakViewModel;
    private CaptureProtectionService? _captureProtection;
    private DisplayService? _display;
    private TrayIconService? _tray;
    private StartupService? _startup;
    private GlobalHotkeyService? _hotkey;
    private StatusWindow? _statusWindow;
    private RatingPromptService? _ratingPrompt;
    private bool _showingRatingPrompt;
    private readonly List<ConfettiOverlayWindow> _confettiWindows = [];
    private DispatcherTimer? _persistenceTimer;
    private bool _exiting;
    private bool _firstCloseNoticeShown;
    private RoutinePhase _lastPhase = RoutinePhase.Stopped;
    private RoutinePhase _lastPersistedPhase = RoutinePhase.Stopped;
    private TimerStatus _lastPersistedStatus = TimerStatus.Stopped;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _log = new LoggingService();

        // A tray app is expected to survive the day. An unhandled exception on
        // the dispatcher would otherwise take the routine down silently.
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;

        _singleInstance = new SingleInstanceService();
        if (!_singleInstance.TryAcquire())
        {
            SingleInstanceService.SignalExisting();
            Shutdown();
            return;
        }

        _singleInstance.StartServer(() => Dispatcher.BeginInvoke(ShowMainWindow));
        _settingsService = new SettingsService(_log);
        var settings = _settingsService.Load();
        _ratingPrompt = new RatingPromptService(settings);
        _runtimeStateService = new RuntimeStateService(_log);
        _activity = new WindowsActiveUserService();
        _timer = new RoutineTimerService(settings, _activity, _log);
        _captureProtection = new CaptureProtectionService(settings.CaptureProtectionEnabled || settings.PresentationPrivacyMode, _log);
        _display = new DisplayService();
        _startup = new StartupService(_log);
        _mainViewModel = new MainViewModel(_timer, settings)
        {
            // A packaged build cannot write the Run key, so the switches are
            // shown disabled rather than silently doing nothing.
            CanControlStartup = _startup.IsSupported
        };
        _mainViewModel.SettingsUpdated += SaveSettingsAndApply;
        _mainViewModel.PrivacyModeChanged += OnPrivacyModeChanged;
        _mainViewModel.StartupSettingChanged += OnStartupSettingChanged;

        _mainWindow = new MainWindow(_mainViewModel, _captureProtection, OnMainWindowHidden, ShowSettingsWindow);
        _settingsWindow = new SettingsWindow(_mainViewModel, _captureProtection);
        _settingsWindow.RateRequested += OpenStoreReview;
        _breakViewModel = new BreakViewModel(_timer);
        _breakWindow = new BreakWindow(_breakViewModel, _captureProtection, _display);
        // Evaluated each time the toast checks its position, so it sits clear of
        // the break card only while that card is actually up, and drops back to
        // the corner once it goes.
        _statusWindow = new StatusWindow(
            _captureProtection,
            _display,
            () => _breakWindow?.IsShowingBreak is true ? _breakWindow : null);
        foreach (var screen in Forms.Screen.AllScreens)
            _confettiWindows.Add(new ConfettiOverlayWindow(_captureProtection));

        _tray = new TrayIconService(
            ShowMainWindow,
            ShowSettingsFromTray,
            () => RunOnUi(PauseResume),
            () => RunOnUi(() => _timer.TakeBreakNow()),
            () => RunOnUi(() => _timer.ResetCurrentPhase()),
            () => RunOnUi(() => _timer.Restart()),
            () => RunOnUi(() => _timer.Stop()),
            () => RunOnUi(() => _mainViewModel.PresentationPrivacyMode = !_mainViewModel.PresentationPrivacyMode),
            () => RunOnUi(() => _mainViewModel.StartWithWindows = !_mainViewModel.StartWithWindows),
            () => RunOnUi(ExitApplication));

        _timer.StateChanged += OnTimerStateChanged;
        _timer.PhaseChanged += OnPhaseChanged;
        _timer.BreakCompleted += OnBreakCompleted;
        _timer.MessageRaised += message => RunOnUi(() => ShowStatus(message));
        _hotkey = new GlobalHotkeyService();

        // A sign-in launch goes to the notification area unless the user asked
        // for the window. Presentation privacy mode always wins: its whole point
        // is that nothing appears on screen.
        var startedByWindows = e.Args.Contains("--startup", StringComparer.OrdinalIgnoreCase);
        var launchHidden = (startedByWindows && !settings.ShowWindowOnStartup) || settings.PresentationPrivacyMode;

        // Create the window handle before registering the hotkey and capture affinity.
        _mainWindow.Show();
        if (launchHidden) _mainWindow.Hide();
        if (!_hotkey.Attach(_mainWindow)) _log.Warn("Global hotkey Ctrl+Alt+Shift+B could not be registered.");
        _hotkey.HotkeyPressed += OnHotkeyPressed;

        _persistenceTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        _persistenceTimer.Tick += (_, _) => SaveRuntimeState();
        _persistenceTimer.Start();

        _tray.Update(_timer.Snapshot, settings.PresentationPrivacyMode, _startup.IsEnabled);
        if (settings.PresentationPrivacyMode) _tray.Visible = false;

        if (settings.ResumePreviousRoutine)
        {
            var previous = _runtimeStateService.Load();
            if (previous is not null) _timer.Restore(previous);
        }

        if (!launchHidden) _mainWindow.ShowAndActivate();
    }

    private void OnTimerStateChanged(RoutineSnapshot snapshot)
    {
        RunOnUi(() =>
        {
            _tray?.Update(snapshot, _mainViewModel?.PresentationPrivacyMode ?? false, _startup?.IsEnabled ?? false);
            if (snapshot.Phase != _lastPersistedPhase || snapshot.Status != _lastPersistedStatus)
            {
                _lastPersistedPhase = snapshot.Phase;
                _lastPersistedStatus = snapshot.Status;
                SaveRuntimeState();
            }
            if (_mainWindow?.IsActive is true && snapshot.Status is not TimerStatus.Running)
                MaybeOfferRating();
        });
    }

    private void OnBreakCompleted() => RunOnUi(() =>
    {
        _ratingPrompt?.RecordCompletedBreak(DateTimeOffset.Now);
        SaveRatingSettings();
    });

    private void SaveRatingSettings()
    {
        if (_mainViewModel is null || _settingsService is null) return;
        try { _settingsService.Save(_mainViewModel.GetSettings()); }
        catch (Exception ex) { _log?.Error("Unable to save rating preference", ex); }
    }

    private void MaybeOfferRating()
    {
        if (_exiting || _showingRatingPrompt || _mainWindow?.IsActive is not true ||
            _mainViewModel?.PresentationPrivacyMode is true ||
            _timer?.Snapshot.Status is TimerStatus.Running ||
            _ratingPrompt?.ShouldOffer(DateTimeOffset.UtcNow) is not true) return;

        _showingRatingPrompt = true;
        try
        {
            // Persist the cooldown before showing UI, including dismissal via X or Escape.
            _ratingPrompt.Defer(DateTimeOffset.UtcNow);
            SaveRatingSettings();
            var prompt = new RatingPromptWindow { Owner = _mainWindow };
            _captureProtection?.Register(prompt);
            prompt.ShowDialog();
            if (prompt.Choice is RatingPromptChoice.Never) _ratingPrompt.Dismiss();
            else if (prompt.Choice is RatingPromptChoice.Rate) OpenStoreReview();
            SaveRatingSettings();
        }
        finally { _showingRatingPrompt = false; }
    }

    private void OpenStoreReview()
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                "ms-windows-store://review/?ProductId=9NLBJ8LQDWR0") { UseShellExecute = true });
            // Opening the Store is not proof that a review was submitted.
            _ratingPrompt?.Dismiss();
            SaveRatingSettings();
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            _log?.Error("Unable to open Microsoft Store reviews", ex);
            ShowStatus("Microsoft Store could not open. Please try again later from Settings.");
        }
    }

    private void OnPhaseChanged(RoutinePhase phase)
    {
        RunOnUi(() =>
        {
            var previousPhase = _lastPhase;
            _lastPhase = phase;
            if (phase is RoutinePhase.Break)
            {
                _breakWindow?.ShowBreak();
                var settings = _mainViewModel?.GetSettings();
                if (settings?.ConfettiEnabled is true && settings.ReduceMotion is not true)
                {
                    for (var i = 0; i < _confettiWindows.Count && i < Forms.Screen.AllScreens.Length; i++)
                        _confettiWindows[i].Play(Forms.Screen.AllScreens[i].Bounds);
                }
                if (settings?.SoundEnabled is true) SystemSounds.Exclamation.Play();
            }
            else if (phase is RoutinePhase.Work)
            {
                _breakWindow?.HideBreak();
                foreach (var overlay in _confettiWindows) overlay.Stop();
                if (previousPhase is RoutinePhase.Break && _timer?.Snapshot.Status is TimerStatus.Running)
                    ShowStatus("Break complete. Work timer restarted.");
            }
            else
            {
                _breakWindow?.HideBreak();
                foreach (var overlay in _confettiWindows) overlay.Stop();
            }
            SaveRuntimeState();
        });
    }

    private void OnHotkeyPressed()
    {
        RunOnUi(() =>
        {
            if (!_mainViewModel!.PresentationPrivacyMode)
            {
                _mainViewModel.PresentationPrivacyMode = true;
                return;
            }

            if (!_mainWindow!.IsVisible)
            {
                ShowMainWindow();
                ShowStatus("Presentation Privacy Mode is active.");
            }
            else
            {
                _mainViewModel.PresentationPrivacyMode = false;
                ShowMainWindow();
            }
        });
    }

    private void OnPrivacyModeChanged()
    {
        var enabled = _mainViewModel!.PresentationPrivacyMode;
        _captureProtection!.SetEnabled(enabled || _mainViewModel.CaptureProtectionEnabled);
        _tray!.Visible = !enabled;
        SaveSettingsAndApply();
        ShowStatus(enabled ? "Presentation Privacy Mode enabled." : "Presentation Privacy Mode disabled.");
    }

    private void OnStartupSettingChanged()
    {
        _startup!.SetEnabled(_mainViewModel!.StartWithWindows);
        SaveSettingsAndApply();
    }

    private void SaveSettingsAndApply()
    {
        var settings = _mainViewModel!.GetSettings();
        _timer!.UpdateSettings(settings);

        // Applying the settings must not depend on the write succeeding: another
        // process holding settings.json is no reason to drop the user's change.
        try { _settingsService!.Save(settings); }
        catch (Exception ex) { _log?.Error("Unable to save settings", ex); }

        _captureProtection!.SetEnabled(settings.CaptureProtectionEnabled || settings.PresentationPrivacyMode);
        _tray?.Update(_timer.Snapshot, settings.PresentationPrivacyMode, _startup!.IsEnabled);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _log?.Error("Unhandled UI exception", e.Exception);
        e.Handled = true;
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        _log?.Error("Unhandled background exception", e.ExceptionObject as Exception);
    }

    private void PauseResume()
    {
        if (_timer!.Snapshot.Status is TimerStatus.Paused) _timer.Resume();
        else _timer.Pause();
    }

    private void ShowMainWindow()
    {
        RunOnUi(() =>
        {
            _mainWindow?.ShowAndActivate();
            MaybeOfferRating();
        });
    }

    private void OnMainWindowHidden()
    {
        _settingsWindow?.Hide();
        if (_firstCloseNoticeShown) return;
        _firstCloseNoticeShown = true;
        ShowStatus("Break Timer! is still running in the notification area.");
    }

    // The settings window positions itself beside the main window, so the tray
    // entry brings that one up first rather than leaving settings floating alone.
    private void ShowSettingsFromTray()
    {
        RunOnUi(() =>
        {
            ShowMainWindow();
            ShowSettingsWindow();
        });
    }

    private void ShowSettingsWindow()
    {
        RunOnUi(() =>
        {
            if (_settingsWindow is null) return;

            if (_mainWindow is not null && _settingsWindow.Owner is null)
            {
                _settingsWindow.Owner = _mainWindow;
            }

            _settingsWindow.ShowAndActivate();
        });
    }

    // One notification only, and it is ours: the in-app card fades itself out,
    // where a Windows balloon would linger in the Action Center. It is placed in
    // the notification corner so it still reads as coming from the tray icon.
    private void ShowStatus(string message)
    {
        _statusWindow?.ShowMessage(message);
    }

    private void SaveRuntimeState()
    {
        if (_runtimeStateService is not null && _timer is not null)
        {
            try { _runtimeStateService.Save(_timer.ExportState()); }
            catch (Exception ex) { _log?.Error("Unable to save runtime state", ex); }
        }
    }

    private void ExitApplication()
    {
        if (_exiting) return;
        _exiting = true;
        SaveRuntimeState();
        _persistenceTimer?.Stop();
        _timer?.Stop();
        if (_timer is not null) _timer.BreakCompleted -= OnBreakCompleted;
        if (_settingsWindow is not null) _settingsWindow.RateRequested -= OpenStoreReview;
        foreach (var overlay in _confettiWindows) overlay.Stop();
        _breakWindow?.Close();
        _statusWindow?.Close();
        _settingsWindow?.CloseForExit();
        _mainWindow?.CloseForExit();
        _tray?.Dispose();
        _hotkey?.Dispose();
        _breakViewModel?.Dispose();
        _mainViewModel?.Dispose();
        _timer?.Dispose();
        _activity?.Dispose();
        _singleInstance?.Dispose();
        Shutdown();
    }

    private void RunOnUi(Action action)
    {
        if (Dispatcher.CheckAccess()) action();
        else Dispatcher.BeginInvoke(action);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (!_exiting && _timer is not null) SaveRuntimeState();
        base.OnExit(e);
    }
}
