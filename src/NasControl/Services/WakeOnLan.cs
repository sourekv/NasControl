using System.Net;
using System.Net.Sockets;

namespace NasControl.Services;

public static class WakeOnLan
{
    public const int Port = 9;

    /// <summary>Accepts AA:BB:CC:DD:EE:FF, AA-BB-..., AABB.CCDD.EEFF or AABBCCDDEEFF.</summary>
    public static bool TryParseMac(string? text, out byte[] mac)
    {
        mac = Array.Empty<byte>();
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var hex = new string(text.Where(c => c is not (':' or '-' or '.' or ' ')).ToArray());
        if (hex.Length != 12 || !hex.All(Uri.IsHexDigit))
            return false;

        mac = Convert.FromHexString(hex);
        return true;
    }

    /// <summary>Magic packet: 6 x 0xFF followed by the MAC repeated 16 times (102 bytes).</summary>
    public static byte[] BuildMagicPacket(byte[] mac)
    {
        if (mac.Length != 6)
            throw new ArgumentException("MAC must have 6 bytes.", nameof(mac));

        var packet = new byte[6 + 16 * 6];
        Array.Fill(packet, (byte)0xFF, 0, 6);
        for (var i = 0; i < 16; i++)
            Buffer.BlockCopy(mac, 0, packet, 6 + i * 6, 6);
        return packet;
    }

    /// <summary>Sends the magic packet to broadcast:9. Repeated a few times because UDP may be lost.</summary>
    public static async Task SendAsync(byte[] mac, IPAddress broadcast)
    {
        var packet = BuildMagicPacket(mac);
        using var udp = new UdpClient(AddressFamily.InterNetwork) { EnableBroadcast = true };
        var target = new IPEndPoint(broadcast, Port);
        for (var i = 0; i < 3; i++)
        {
            await udp.SendAsync(packet, target).ConfigureAwait(false);
            await Task.Delay(100).ConfigureAwait(false);
        }
    }
}
