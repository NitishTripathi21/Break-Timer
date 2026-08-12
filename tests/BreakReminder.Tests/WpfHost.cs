using System.Windows.Threading;

namespace BreakReminder.Tests;

/// <summary>
/// Owns the single WPF <see cref="System.Windows.Application"/> the process is
/// allowed, on one STA thread, and runs work on it.
/// </summary>
/// <remarks>
/// WPF permits one Application per AppDomain, so every test that needs the real
/// application resources has to share this one rather than build its own.
/// </remarks>
internal static class WpfHost
{
    private static readonly object Gate = new();
    private static Dispatcher? _dispatcher;

    /// <summary>
    /// Runs <paramref name="action"/> on the UI thread and waits for it.
    /// Exceptions surface on the calling thread.
    /// </summary>
    public static void Run(Action action)
    {
        EnsureStarted();
        _dispatcher!.Invoke(action);
    }

    private static void EnsureStarted()
    {
        lock (Gate)
        {
            if (_dispatcher is not null) return;

            var ready = new ManualResetEventSlim();
            var thread = new Thread(() =>
            {
                var app = new BreakReminder.App();
                app.InitializeComponent();
                _dispatcher = Dispatcher.CurrentDispatcher;
                ready.Set();

                // Keeps the thread pumping so the Application stays alive for
                // the whole run. The thread is background, so it never holds up
                // process exit.
                Dispatcher.Run();
            })
            {
                IsBackground = true,
                Name = "BreakReminder test UI"
            };

            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            ready.Wait();
        }
    }
}
