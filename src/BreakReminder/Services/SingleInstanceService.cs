using System.IO.Pipes;
using System.Text;

namespace BreakReminder.Services;

public sealed class SingleInstanceService : IDisposable
{
    private const string MutexName = "Local\\BreakReminder.SingleInstance";
    private const string PipeName = "BreakReminder.Open";
    private Mutex? _mutex;
    private CancellationTokenSource? _cancellation;

    public bool TryAcquire()
    {
        _mutex = new Mutex(true, MutexName, out var created);
        return created;
    }

    public static void SignalExisting()
    {
        try
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
            client.Connect(500);
            client.Write(Encoding.UTF8.GetBytes("open"));
        }
        catch
        {
            // The first instance may be starting or may have already exited.
        }
    }

    public void StartServer(Action onOpen)
    {
        _cancellation = new CancellationTokenSource();
        _ = Task.Run(async () =>
        {
            while (!_cancellation.IsCancellationRequested)
            {
                try
                {
                    await using var server = new NamedPipeServerStream(
                        PipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous);
                    await server.WaitForConnectionAsync(_cancellation.Token);
                    onOpen();
                }
                catch (OperationCanceledException) { break; }
                catch { /* Retry on the next connection. */ }
            }
        });
    }

    public void Dispose()
    {
        _cancellation?.Cancel();
        _mutex?.ReleaseMutex();
        _mutex?.Dispose();
        _cancellation?.Dispose();
    }
}
