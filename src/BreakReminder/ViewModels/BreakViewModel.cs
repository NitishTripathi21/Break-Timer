using System.Windows;
using BreakReminder.Models;
using BreakReminder.Services;

namespace BreakReminder.ViewModels;

public sealed class BreakViewModel : ObservableObject, IDisposable
{
    private readonly RoutineTimerService _timer;
    private RoutineSnapshot _snapshot;

    public BreakViewModel(RoutineTimerService timer)
    {
        _timer = timer;
        _snapshot = timer.Snapshot;
        IgnoreCommand = new(() => _timer.IgnoreBreak(), () => IsBreak);
        _timer.StateChanged += OnStateChanged;
    }

    public RelayCommand IgnoreCommand { get; }
    public string RemainingText => _snapshot.Remaining.ToString(@"mm\:ss");
    public bool IsBreak => _snapshot.Phase is RoutinePhase.Break;
    public bool IsPaused => _snapshot.Status is TimerStatus.Paused;
    public string StatusText => IsPaused ? "Break paused" : "break remaining";

    private void OnStateChanged(RoutineSnapshot snapshot)
    {
        var update = () =>
        {
            _snapshot = snapshot;
            OnPropertyChanged(nameof(RemainingText));
            OnPropertyChanged(nameof(IsBreak));
            OnPropertyChanged(nameof(IsPaused));
            OnPropertyChanged(nameof(StatusText));
            IgnoreCommand.RaiseCanExecuteChanged();
        };
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess()) update();
        else dispatcher.BeginInvoke(update);
    }

    public void Dispose() => _timer.StateChanged -= OnStateChanged;
}
