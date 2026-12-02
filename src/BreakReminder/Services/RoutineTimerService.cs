using BreakReminder.Models;

namespace BreakReminder.Services;

public sealed class RoutineTimerService : IDisposable
{
    private readonly object _gate = new();
    private readonly ITimeProvider _clock;
    private readonly IActiveUserService _activity;
    private readonly LoggingService _log;
    private readonly System.Threading.Timer _timer;
    private readonly bool _runBackgroundTimer;
    private AppSettings _settings;
    private RoutinePhase _phase = RoutinePhase.Stopped;
    private TimerStatus _status = TimerStatus.Stopped;
    private TimeSpan _remaining = TimeSpan.Zero;
    private DateTimeOffset _deadlineUtc;
    private DateTimeOffset _lastTickUtc;
    private bool _disposed;

    public RoutineTimerService(
        AppSettings settings,
        IActiveUserService activity,
        LoggingService log,
        ITimeProvider? clock = null,
        bool runBackgroundTimer = true)
    {
        _settings = settings.Clone();
        _settings.Normalize();
        _activity = activity;
        _log = log;
        _clock = clock ?? new SystemTimeProvider();
        _runBackgroundTimer = runBackgroundTimer;
        _timer = new System.Threading.Timer(_ => Tick(), null, Timeout.Infinite, Timeout.Infinite);
    }

    public event Action<RoutineSnapshot>? StateChanged;
    public event Action<RoutinePhase>? PhaseChanged;
    public event Action? BreakSkipped;
    public event Action? BreakCompleted;
    public event Action<string>? MessageRaised;

    public RoutineSnapshot Snapshot
    {
        get
        {
            lock (_gate) return CreateSnapshotLocked(_clock.UtcNow);
        }
    }

    public AppSettings Settings
    {
        get { lock (_gate) return _settings.Clone(); }
    }

    public void Start()
    {
        RoutinePhase? phaseChanged = null;
        RoutineSnapshot snapshot;
        lock (_gate)
        {
            ThrowIfDisposed();
            if (_status is TimerStatus.Running) return;
            _phase = RoutinePhase.Work;
            _status = TimerStatus.Running;
            StartDeadlineLocked(TimeSpan.FromMinutes(_settings.WorkMinutes));
            phaseChanged = RoutinePhase.Work;
            snapshot = CreateSnapshotLocked(_clock.UtcNow);
            StartLoopLocked();
        }
        Raise(snapshot, phaseChanged);
    }

    public void Restore(PersistedRoutineState state)
    {
        RoutinePhase? phaseChanged = null;
        RoutineSnapshot snapshot;
        lock (_gate)
        {
            ThrowIfDisposed();
            if (state.Phase is RoutinePhase.Stopped || state.RemainingSeconds <= 0)
            {
                _phase = RoutinePhase.Stopped;
                _status = TimerStatus.Stopped;
                _remaining = TimeSpan.Zero;
            }
            else
            {
                _phase = state.Phase;
                _status = state.Status is TimerStatus.Paused ? TimerStatus.Paused : TimerStatus.Running;

                // Clamp against the current settings, not the saved ones, so that
                // shortening a phase while the app was closed takes effect now.
                var maximum = TimeSpan.FromMinutes(_phase is RoutinePhase.Work ? _settings.WorkMinutes : _settings.BreakMinutes);
                _remaining = TimeSpan.FromSeconds(Math.Clamp(state.RemainingSeconds, 0, maximum.TotalSeconds));

                // Time spent with the app closed is not work time, so a work phase
                // resumes untouched. A break is different: if it would have ended
                // while the app was closed, the user was already away from it, so
                // the break counts as taken and a fresh work phase starts.
                if (_phase is RoutinePhase.Break && ElapsedSinceLocked(state.SavedAtUtc) >= _remaining)
                {
                    _phase = RoutinePhase.Work;
                    _status = TimerStatus.Running;
                    _remaining = TimeSpan.FromMinutes(_settings.WorkMinutes);
                }

                if (_status is TimerStatus.Running)
                {
                    StartDeadlineLocked(_remaining);
                    StartLoopLocked();
                }
                phaseChanged = _phase;
            }
            snapshot = CreateSnapshotLocked(_clock.UtcNow);
        }
        Raise(snapshot, phaseChanged);
    }

    public void Pause()
    {
        RoutineSnapshot snapshot;
        lock (_gate)
        {
            if (_disposed || _status is not TimerStatus.Running) return;
            var now = _clock.UtcNow;
            _remaining = RemainingLocked(now);
            _status = TimerStatus.Paused;
            snapshot = CreateSnapshotLocked(now);
        }
        StateChanged?.Invoke(snapshot);
    }

    public void Resume()
    {
        RoutineSnapshot snapshot;
        lock (_gate)
        {
            if (_disposed || _status is not TimerStatus.Paused) return;
            _status = TimerStatus.Running;
            StartDeadlineLocked(_remaining);
            StartLoopLocked();
            snapshot = CreateSnapshotLocked(_clock.UtcNow);
        }
        StateChanged?.Invoke(snapshot);
    }

    public void ResetCurrentPhase()
    {
        RoutineSnapshot snapshot;
        lock (_gate)
        {
            if (_disposed || _phase is RoutinePhase.Stopped) return;
            _remaining = DurationForPhaseLocked();
            if (_status is TimerStatus.Running) StartDeadlineLocked(_remaining);
            snapshot = CreateSnapshotLocked(_clock.UtcNow);
        }
        StateChanged?.Invoke(snapshot);
    }

    public void Stop()
    {
        RoutineSnapshot snapshot;
        lock (_gate)
        {
            if (_disposed) return;
            _phase = RoutinePhase.Stopped;
            _status = TimerStatus.Stopped;
            _remaining = TimeSpan.Zero;
            _timer.Change(Timeout.Infinite, Timeout.Infinite);
            snapshot = CreateSnapshotLocked(_clock.UtcNow);
        }
        Raise(snapshot, RoutinePhase.Stopped);
    }

    public void Restart()
    {
        Stop();
        Start();
    }

    public void TakeBreakNow()
    {
        RoutineSnapshot snapshot;
        lock (_gate)
        {
            if (_disposed || _phase is not RoutinePhase.Work || _status is TimerStatus.Stopped) return;
            _phase = RoutinePhase.Break;
            _status = TimerStatus.Running;
            StartDeadlineLocked(TimeSpan.FromMinutes(_settings.BreakMinutes));
            StartLoopLocked();
            snapshot = CreateSnapshotLocked(_clock.UtcNow);
        }
        MessageRaised?.Invoke("Break started manually.");
        Raise(snapshot, RoutinePhase.Break);
    }

    public void IgnoreBreak()
    {
        RoutineSnapshot snapshot;
        lock (_gate)
        {
            if (_disposed || _phase is not RoutinePhase.Break || _status is TimerStatus.Stopped) return;
            _phase = RoutinePhase.Work;
            _status = TimerStatus.Running;
            StartDeadlineLocked(TimeSpan.FromMinutes(_settings.WorkMinutes));
            StartLoopLocked();
            snapshot = CreateSnapshotLocked(_clock.UtcNow);
        }
        _log.Info("break_skipped");
        BreakSkipped?.Invoke();
        MessageRaised?.Invoke("Break skipped. Work timer restarted.");
        Raise(snapshot, RoutinePhase.Work);
    }

    public void UpdateSettings(AppSettings settings)
    {
        settings.Normalize();
        lock (_gate) _settings = settings.Clone();
    }

    public PersistedRoutineState ExportState()
    {
        lock (_gate)
        {
            var snapshot = CreateSnapshotLocked(_clock.UtcNow);
            return new PersistedRoutineState
            {
                Phase = snapshot.Phase,
                Status = snapshot.Status,
                RemainingSeconds = snapshot.Remaining.TotalSeconds,
                WorkMinutes = _settings.WorkMinutes,
                BreakMinutes = _settings.BreakMinutes,
                SavedAtUtc = snapshot.CapturedAtUtc
            };
        }
    }

    public void Tick()
    {
        RoutinePhase? phaseChanged = null;
        var breakCompleted = false;
        RoutineSnapshot snapshot;
        lock (_gate)
        {
            if (_disposed || _status is not TimerStatus.Running) return;
            var now = _clock.UtcNow;
            var wallDelta = now - _lastTickUtc;
            _lastTickUtc = now;
            if (wallDelta < TimeSpan.Zero) wallDelta = TimeSpan.Zero;

            if (!ShouldCountLocked())
            {
                _deadlineUtc += wallDelta;
            }

            var remaining = RemainingLocked(now);
            if (remaining > TimeSpan.Zero)
            {
                snapshot = CreateSnapshotLocked(now);
            }
            else if (_phase is RoutinePhase.Work)
            {
                _phase = RoutinePhase.Break;
                StartDeadlineLocked(TimeSpan.FromMinutes(_settings.BreakMinutes));
                phaseChanged = RoutinePhase.Break;
                snapshot = CreateSnapshotLocked(now);
            }
            else
            {
                _phase = RoutinePhase.Work;
                StartDeadlineLocked(TimeSpan.FromMinutes(_settings.WorkMinutes));
                phaseChanged = RoutinePhase.Work;
                breakCompleted = true;
                snapshot = CreateSnapshotLocked(now);
            }
        }

        if (breakCompleted) BreakCompleted?.Invoke();
        Raise(snapshot, phaseChanged);
    }

    private bool ShouldCountLocked()
    {
        // A locked workstation is still running, so the routine countdown must
        // continue. Suspend/hibernate remains excluded because elapsed wall
        // time during sleep is not work time.
        if (_activity.IsSuspended) return false;
        if (_phase is RoutinePhase.Break) return true;
        if (_activity.IsSessionLocked) return true;
        return _settings.TimingMode is WorkTimingMode.Continuous ||
               _activity.IsUserActive(TimeSpan.FromMinutes(_settings.IdleThresholdMinutes));
    }

    private TimeSpan ElapsedSinceLocked(DateTimeOffset savedAtUtc)
    {
        var elapsed = _clock.UtcNow - savedAtUtc;
        return elapsed < TimeSpan.Zero ? TimeSpan.Zero : elapsed;
    }

    private void StartDeadlineLocked(TimeSpan duration)
    {
        _remaining = duration;
        _deadlineUtc = _clock.UtcNow + duration;
        _lastTickUtc = _clock.UtcNow;
    }

    private void StartLoopLocked()
    {
        if (_runBackgroundTimer) _timer.Change(TimeSpan.Zero, TimeSpan.FromMilliseconds(250));
    }

    private TimeSpan DurationForPhaseLocked() => _phase is RoutinePhase.Break
        ? TimeSpan.FromMinutes(_settings.BreakMinutes)
        : TimeSpan.FromMinutes(_settings.WorkMinutes);

    private TimeSpan RemainingLocked(DateTimeOffset now)
    {
        if (_status is TimerStatus.Stopped) return TimeSpan.Zero;
        if (_status is TimerStatus.Paused) return _remaining;
        return _deadlineUtc - now;
    }

    private RoutineSnapshot CreateSnapshotLocked(DateTimeOffset now)
    {
        var duration = _phase is RoutinePhase.Work
            ? TimeSpan.FromMinutes(_settings.WorkMinutes)
            : _phase is RoutinePhase.Break
                ? TimeSpan.FromMinutes(_settings.BreakMinutes)
                : TimeSpan.Zero;
        var remaining = RemainingLocked(now);
        if (remaining < TimeSpan.Zero) remaining = TimeSpan.Zero;
        return new RoutineSnapshot(_phase, _status, remaining, duration, now);
    }

    private void Raise(RoutineSnapshot snapshot, RoutinePhase? phaseChanged)
    {
        if (phaseChanged.HasValue) PhaseChanged?.Invoke(phaseChanged.Value);
        StateChanged?.Invoke(snapshot);
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _timer.Dispose();
        }
    }
}
