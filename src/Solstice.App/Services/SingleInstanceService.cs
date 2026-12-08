using System.IO;
using System.IO.Pipes;

namespace Solstice.App.Services;

public sealed class SingleInstanceService : IDisposable
{
    private const string MutexName = "Local\\SolsticeDesktop_SingleInstance_v1";
    private const string PipeName = "SolsticeDesktop_ActivatePipe_v1";

    private Mutex? _mutex;
    private CancellationTokenSource? _cts;

    public event Action? SecondInstanceActivated;

    public bool TryAcquirePrimary()
    {
        _mutex = new Mutex(true, MutexName, out bool createdNew);
        if (!createdNew)
        {
            SignalExistingInstance();
            return false;
        }

        _cts = new CancellationTokenSource();
        Task.Run(() => ListenLoopAsync(_cts.Token));
        return true;
    }

    private static void SignalExistingInstance()
    {
        try
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
            client.Connect(500);
            using var writer = new StreamWriter(client) { AutoFlush = true };
            writer.WriteLine("SHOW");
        }
        catch { }
    }

    private async Task ListenLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var server = new NamedPipeServerStream(PipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                await server.WaitForConnectionAsync(ct);
                using var reader = new StreamReader(server);
                string? msg = await reader.ReadLineAsync(ct);
                if (msg == "SHOW")
                {
                    SecondInstanceActivated?.Invoke();
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                await Task.Delay(250, ct);
            }
        }
    }

    public void Dispose()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        try { _mutex?.ReleaseMutex(); } catch { }
        _mutex?.Dispose();
    }
}
