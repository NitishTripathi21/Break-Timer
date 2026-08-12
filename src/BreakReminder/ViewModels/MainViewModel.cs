using System.Windows;
using BreakReminder.Models;
using BreakReminder.Services;

namespace BreakReminder.ViewModels;

public sealed class MainViewModel : ObservableObject, IDisposable
{
    private readonly RoutineTimerService _timer;
    private readonly AppSettings _settings;
    private readonly RelayCommand _startCommand;
    private readonly RelayCommand _pauseCommand;
    private readonly RelayCommand _resetCommand;
    private readonly RelayCommand _stopCommand;
    private readonly RelayCommand _takeBreakCommand;
    private readonly RelayCommand _restartCommand;
    private RoutineSnapshot _snapshot;
    private string _workMinutesText;
    private string _breakMinutesText;
    private bool _committingText;
    private bool _canControlStartup = true;
    private bool _disposed;

    public MainViewModel(RoutineTimerService timer, AppSettings settings)
    {
        _timer = timer;
        _settings = settings;
        _workMinutesText = settings.WorkMinutes.ToString();
        _breakMinutesText = settings.BreakMinutes.ToString();
        _snapshot = timer.Snapshot;

        _startCommand = new(Start, () => IsStopped);
        _pauseCommand = new(PauseResume, () => !IsStopped);
        _resetCommand = new(() => _timer.ResetCurrentPhase(), () => !IsStopped);
        _stopCommand = new(() => _timer.Stop(), () => !IsStopped);
        _takeBreakCommand = new(() => _timer.TakeBreakNow(), () => IsWorking && !IsStopped);
        _restartCommand = new(() => _timer.Restart(), () => !IsStopped);
        _timer.StateChanged += OnStateChanged;
        _timer.PhaseChanged += _ => RunOnUi(Refresh);
    }

    public event Action? SettingsUpdated;
    public event Action? PrivacyModeChanged;
    public event Action? StartupSettingChanged;

    public RelayCommand StartCommand => _startCommand;
    public RelayCommand PauseCommand => _pauseCommand;
    public RelayCommand ResetCommand => _resetCommand;
    public RelayCommand StopCommand => _stopCommand;
    public RelayCommand TakeBreakCommand => _takeBreakCommand;
    public RelayCommand RestartCommand => _restartCommand;

    public string PhaseLabel => IsStopped ? "READY" : IsBreak ? "TAKE A BREAK" : "WORKING";
    public string StatusLabel => IsStopped ? "Ready" :
        IsPaused ? "Paused" : IsBreak ? "Break remaining" : "Remaining";
    public string RemainingText => _snapshot.Remaining.ToString(@"mm\:ss");
    public double Progress => _snapshot.Progress;
    public bool IsStopped => _snapshot.Status is TimerStatus.Stopped;
    public bool IsPaused => _snapshot.Status is TimerStatus.Paused;
    public bool IsWorking => _snapshot.Phase is RoutinePhase.Work;
    public bool IsBreak => _snapshot.Phase is RoutinePhase.Break;

    // The minute boxes update on every keystroke, so a half-typed value has to be
    // left alone. Only a value that parses is pushed to the model; the text is
    // rewritten to the normalized value on commit (focus loss or Start), never
    // mid-edit, otherwise clearing the box to retype refills it instantly.
    public string WorkMinutesText
    {
        get => _workMinutesText;
        set
        {
            if (!SetProperty(ref _workMinutesText, value) || _committingText) return;
            if (!TryParseMinutes(value, 1, 480, out var minutes)) return;
            _settings.WorkMinutes = minutes;
            SettingsUpdated?.Invoke();
        }
    }

    public string BreakMinutesText
    {
        get => _breakMinutesText;
        set
        {
            if (!SetProperty(ref _breakMinutesText, value) || _committingText) return;
            if (!TryParseMinutes(value, 1, 120, out var minutes)) return;
            _settings.BreakMinutes = minutes;
            SettingsUpdated?.Invoke();
        }
    }

    /// <summary>
    /// Snaps both minute boxes back to the value actually in effect. Call this
    /// when editing ends, so an empty or out-of-range entry resolves visibly.
    /// </summary>
    public void CommitMinuteEdits()
    {
        ApplyTextSettings();
        SettingsUpdated?.Invoke();
    }

    public bool CountActiveUse
    {
        get => _settings.TimingMode is WorkTimingMode.ActiveUse;
        set
        {
            if (value == CountActiveUse) return;
            _settings.TimingMode = value ? WorkTimingMode.ActiveUse : WorkTimingMode.Continuous;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CountContinuous));
            SettingsUpdated?.Invoke();
        }
    }

    public bool CountContinuous
    {
        get => !CountActiveUse;
        set { if (value) CountActiveUse = false; }
    }

    public int IdleThresholdMinutes
    {
        get => _settings.IdleThresholdMinutes;
        set { _settings.IdleThresholdMinutes = Math.Clamp(value, 1, 60); OnPropertyChanged(); SettingsUpdated?.Invoke(); }
    }

    /// <summary>
    /// False when Windows owns the startup entry, which it does for a packaged
    /// build. The switches are shown disabled rather than hidden, so the option
    /// does not simply vanish with no explanation.
    /// </summary>
    public bool CanControlStartup
    {
        get => _canControlStartup;
        set
        {
            if (!SetProperty(ref _canControlStartup, value)) return;
            OnPropertyChanged(nameof(StartupHint));
            OnPropertyChanged(nameof(CanChooseStartupWindow));
        }
    }

    /// <summary>
    /// Whether opening the window at sign-in can be chosen: only when startup
    /// is ours to control and the routine actually starts with Windows.
    /// </summary>
    public bool CanChooseStartupWindow => CanControlStartup && StartWithWindows;

    public string StartupHint => CanControlStartup
        ? "Launches quietly into the notification area when you sign in to Windows."
        : "Managed by Windows for this install. Turn it on under Settings, Apps, Startup.";

    public bool StartWithWindows
    {
        get => _settings.StartWithWindows;
        set
        {
            if (_settings.StartWithWindows == value) return;
            _settings.StartWithWindows = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanChooseStartupWindow));
            SettingsUpdated?.Invoke();
            StartupSettingChanged?.Invoke();
        }
    }

    public bool ShowWindowOnStartup
    {
        get => _settings.ShowWindowOnStartup;
        set => SetModelSetting(() => _settings.ShowWindowOnStartup, value, v => _settings.ShowWindowOnStartup = v);
    }

    public bool ResumePreviousRoutine
    {
        get => _settings.ResumePreviousRoutine;
        set => SetModelSetting(() => _settings.ResumePreviousRoutine, value, v => _settings.ResumePreviousRoutine = v);
    }

    public bool SoundEnabled
    {
        get => _settings.SoundEnabled;
        set => SetModelSetting(() => _settings.SoundEnabled, value, v => _settings.SoundEnabled = v);
    }

    public bool ConfettiEnabled
    {
        get => _settings.ConfettiEnabled;
        set => SetModelSetting(() => _settings.ConfettiEnabled, value, v => _settings.ConfettiEnabled = v);
    }

    public bool ReduceMotion
    {
        get => _settings.ReduceMotion;
        set
        {
            if (_settings.ReduceMotion == value) return;
            _settings.ReduceMotion = value;
            OnPropertyChanged();
            // Reduce motion suppresses confetti too, so the confetti checkbox
            // has to redraw as disabled.
            OnPropertyChanged(nameof(ConfettiEnabled));
            SettingsUpdated?.Invoke();
        }
    }

    public bool CaptureProtectionEnabled
    {
        get => _settings.CaptureProtectionEnabled;
        set => SetModelSetting(() => _settings.CaptureProtectionEnabled, value, v => _settings.CaptureProtectionEnabled = v);
    }

    public bool PresentationPrivacyMode
    {
        get => _settings.PresentationPrivacyMode;
        set
        {
            if (_settings.PresentationPrivacyMode == value) return;
            _settings.PresentationPrivacyMode = value;
            OnPropertyChanged();
            SettingsUpdated?.Invoke();
            PrivacyModeChanged?.Invoke();
        }
    }

    // Does not touch the minute box text: this runs on every SettingsUpdated,
    // which includes mid-edit keystrokes. CommitMinuteEdits owns the rewrite.
    public AppSettings GetSettings()
    {
        _settings.Normalize();
        return _settings.Clone();
    }

    public void Refresh() => OnStateChanged(_timer.Snapshot);

    private void Start()
    {
        ApplyTextSettings();
        _timer.UpdateSettings(_settings);
        _timer.Start();
    }

    private void PauseResume()
    {
        if (IsPaused) _timer.Resume(); else _timer.Pause();
    }

    private void ApplyTextSettings()
    {
        if (int.TryParse(WorkMinutesText, out var work)) _settings.WorkMinutes = work;
        if (int.TryParse(BreakMinutesText, out var rest)) _settings.BreakMinutes = rest;
        _settings.Normalize();

        // Writing the text back re-enters the setters; the flag keeps them from
        // raising a second round of SettingsUpdated for a value already applied.
        _committingText = true;
        try
        {
            WorkMinutesText = _settings.WorkMinutes.ToString();
            BreakMinutesText = _settings.BreakMinutes.ToString();
        }
        finally
        {
            _committingText = false;
        }
    }

    private static bool TryParseMinutes(string text, int minimum, int maximum, out int minutes)
    {
        minutes = 0;
        if (!int.TryParse(text, out var parsed) || parsed < minimum) return false;
        minutes = Math.Clamp(parsed, minimum, maximum);
        return true;
    }

    private void SetModelSetting(Func<bool> get, bool value, Action<bool> set)
    {
        if (get() == value) return;
        set(value);
        OnPropertyChanged();
        SettingsUpdated?.Invoke();
    }

    private void OnStateChanged(RoutineSnapshot snapshot) => RunOnUi(() =>
    {
        _snapshot = snapshot;
        RefreshProperties();
    });

    private void RefreshProperties()
    {
        OnPropertyChanged(nameof(PhaseLabel));
        OnPropertyChanged(nameof(StatusLabel));
        OnPropertyChanged(nameof(RemainingText));
        OnPropertyChanged(nameof(Progress));
        OnPropertyChanged(nameof(IsStopped));
        OnPropertyChanged(nameof(IsPaused));
        OnPropertyChanged(nameof(IsWorking));
        OnPropertyChanged(nameof(IsBreak));
        _startCommand.RaiseCanExecuteChanged();
        _pauseCommand.RaiseCanExecuteChanged();
        _resetCommand.RaiseCanExecuteChanged();
        _stopCommand.RaiseCanExecuteChanged();
        _takeBreakCommand.RaiseCanExecuteChanged();
        _restartCommand.RaiseCanExecuteChanged();
    }

    private static void RunOnUi(Action action)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess()) action();
        else dispatcher.BeginInvoke(action);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _timer.StateChanged -= OnStateChanged;
    }
}
