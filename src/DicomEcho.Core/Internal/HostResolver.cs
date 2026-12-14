using System.Net;
using System.Net.Sockets;

namespace DicomEcho.Core.Internal;

internal static class HostResolver
{
    /// <summary>Разрешает имя хоста; IP-адрес возвращается как есть.</summary>
    public static async Task<IPAddress[]> ResolveAsync(string host, ResultBuilder result, CancellationToken cancellationToken)
    {
        if (IPAddress.TryParse(host, out var address))
            return [address];

        // WaitAsync: отмена разрешения имени поддерживается не на всех платформах.
        var addresses = await Dns.GetHostAddressesAsync(host, cancellationToken)
            .WaitAsync(cancellationToken)
            .ConfigureAwait(false);

        if (addresses.Length == 0)
            throw new SocketException((int)SocketError.HostNotFound);

        result.Add($"{host} resolves to {string.Join(", ", addresses.Select(a => a.ToString()))}");
        return addresses;
    }

    public static string Format(IPEndPoint endPoint)
    {
        var address = endPoint.Address.IsIPv4MappedToIPv6 ? endPoint.Address.MapToIPv4() : endPoint.Address;
        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? $"[{address}]:{endPoint.Port}"
            : $"{address}:{endPoint.Port}";
    }
}
