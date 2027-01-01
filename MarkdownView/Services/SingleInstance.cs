using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;

namespace MarkdownView.Services;

/// <summary>
/// Keeps one window per user: a second launch hands its file paths to the first one over a
/// named pipe and exits.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    // string.GetHashCode differs per process, so use a stable hash of the user name.
    private static readonly string Id = "MarkdownView-" + Convert.ToHexString(
        System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(Environment.UserDomainName + "\\" + Environment.UserName)))[..16];
    private readonly Mutex _mutex;
    private readonly CancellationTokenSource _stop = new();

    public bool IsFirst { get; }

    public SingleInstance()
    {
        _mutex = new Mutex(true, @"Local\" + Id, out bool created);
        IsFirst = created;
    }

    /// <summary>Sends paths to the running instance. Returns false if it could not be reached.</summary>
    public static bool TrySend(IEnumerable<string> paths)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", Id, PipeDirection.Out, PipeOptions.CurrentUserOnly);
            client.Connect(2000);
            // Let the running instance bring its window to the front.
            AllowSetForegroundWindow(-1);
            using var writer = new StreamWriter(client, Encoding.UTF8);
            writer.Write(string.Join('\n', paths.Select(Path.GetFullPath)));
            writer.Write("\n\n");
            return true;
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Listens for other launches; <paramref name="onPaths"/> runs on a background thread.</summary>
    public void Listen(Action<string[]> onPaths)
    {
        _ = Task.Run(async () =>
        {
            while (!_stop.IsCancellationRequested)
            {
                try
                {
                    await using var server = new NamedPipeServerStream(Id, PipeDirection.In, 1,
                        PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                    await server.WaitForConnectionAsync(_stop.Token);
                    using var reader = new StreamReader(server, Encoding.UTF8);
                    string text = await reader.ReadToEndAsync(_stop.Token);
                    onPaths(text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (IOException ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Pipe: {ex.Message}");
                }
            }
        });
    }

    public void Dispose()
    {
        _stop.Cancel();
        if (IsFirst)
            _mutex.ReleaseMutex();
        _mutex.Dispose();
    }

    [DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(int processId);
}
