using System.Net;
using System.Net.Sockets;

namespace DicomEcho.Core.Tests.Infrastructure;

public static class FreePort
{
    /// <summary>Свободный TCP-порт на 127.0.0.1 (на нём никто не слушает).</summary>
    public static int Get()
    {
        using var listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        listener.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        return ((IPEndPoint)listener.LocalEndPoint!).Port;
    }
}
