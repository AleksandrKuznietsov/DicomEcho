using System.Net;
using System.Net.Sockets;

namespace DicomEcho.Core.Tests.Infrastructure;

/// <summary>TCP-сервер, который принимает соединения и ничего не отвечает (имитация зависшего узла).</summary>
public sealed class SilentTcpServer : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly List<Socket> _clients = [];
    private readonly CancellationTokenSource _cts = new();

    public SilentTcpServer()
    {
        _listener.Start();
        _ = AcceptLoopAsync();
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    private async Task AcceptLoopAsync()
    {
        try
        {
            while (!_cts.IsCancellationRequested)
            {
                var client = await _listener.AcceptSocketAsync(_cts.Token);
                lock (_clients)
                    _clients.Add(client);
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException)
        {
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _listener.Stop();
        lock (_clients)
        {
            foreach (var client in _clients)
                client.Dispose();
        }

        _cts.Dispose();
    }
}
