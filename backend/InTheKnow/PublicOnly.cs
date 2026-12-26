using System.Net;
using System.Net.Sockets;

namespace InTheKnow;

// The SSRF guard at connect time (001 research R5), shared by the feed fetcher and web push (019 research R5): a connection
// is only made when every address of the host is public.
static class PublicOnly
{
    public sealed class BlockedAddressException : Exception;

    public static bool IsBlocked(IPAddress a)
    {
        if (a.IsIPv4MappedToIPv6) a = a.MapToIPv4();
        if (IPAddress.IsLoopback(a) || a.Equals(IPAddress.IPv6Any)) return true;
        if (a.AddressFamily == AddressFamily.InterNetworkV6)
            return a.IsIPv6UniqueLocal || a.IsIPv6LinkLocal || a.IsIPv6Multicast;
        var b = a.GetAddressBytes();
        return b[0] == 0                                  // 0.0.0.0/8, unspecified
            || b[0] == 10                                 // 10.0.0.0/8
            || (b[0] == 172 && (b[1] & 0xF0) == 16)       // 172.16.0.0/12
            || (b[0] == 192 && b[1] == 168)               // 192.168.0.0/16
            || (b[0] == 169 && b[1] == 254)               // 169.254.0.0/16
            || (b[0] == 100 && (b[1] & 0xC0) == 64)       // 100.64.0.0/10
            || b[0] >= 224;                               // multicast, reserved, broadcast
    }

    // For SocketsHttpHandler.ConnectCallback.
    public static async ValueTask<Stream> ConnectAsync(DnsEndPoint host, Func<string, CancellationToken, Task<IPAddress[]>> resolve, CancellationToken ct)
    {
        var addresses = await resolve(host.Host, ct);
        if (addresses.Length == 0 || addresses.Any(IsBlocked)) throw new BlockedAddressException();
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(addresses[0], host.Port, ct);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
