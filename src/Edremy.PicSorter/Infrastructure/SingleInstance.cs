using System.IO;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text.Json;

namespace Edremy.PicSorter.Infrastructure;

public sealed class SingleInstance : IDisposable
{
    private readonly Mutex mutex;
    private readonly string pipeName;
    private readonly CancellationTokenSource lifetime = new();
    public bool IsPrimary { get; }
    public SingleInstance()
    {
        var user = WindowsIdentity.GetCurrent().User!.Value.Replace('-', '_');
        pipeName = "Edremy.PicSorter." + user;
        mutex = new Mutex(true, @"Local\" + pipeName, out var created);
        IsPrimary = created;
    }
    public async Task ForwardAsync(string? source)
    {
        using var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.Out, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        await pipe.ConnectAsync(5000);
        await using var writer = new StreamWriter(pipe);
        await writer.WriteLineAsync(JsonSerializer.Serialize(source));
    }
    public void Listen(Action<string?> receive) => _ = ListenAsync(receive);
    private async Task ListenAsync(Action<string?> receive)
    {
        while (!lifetime.IsCancellationRequested)
        {
            try
            {
                await using var pipe = new NamedPipeServerStream(pipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(lifetime.Token);
                using var reader = new StreamReader(pipe);
                var buffer = new char[32768];
                var count = 0;
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
                timeout.CancelAfter(TimeSpan.FromSeconds(3));
                while (count < buffer.Length)
                {
                    var read = await reader.ReadAsync(buffer.AsMemory(count, 1), timeout.Token);
                    if (read == 0 || buffer[count] == '\n') break;
                    count += read;
                }
                if (count >= buffer.Length) continue;
                var source = JsonSerializer.Deserialize<string?>(new string(buffer, 0, count));
                receive(source);
            }
            catch (Exception ex) when (ex is IOException or OperationCanceledException or JsonException) { }
        }
    }
    public void Dispose()
    {
        lifetime.Cancel();
        if (IsPrimary) mutex.ReleaseMutex();
        mutex.Dispose(); lifetime.Dispose();
    }
}
