using TcpServer.Protocol.Packets;
namespace TcpServer.Protocol.Serialization;

public static class PacketDecoder
{
    public static async Task<Packet?> ReadAsync(
        Func<byte[], int, int, Task<int>> read, byte[] header)
    {
        if (header.Length != ProtocolConstants.HeaderSize)
            throw new ArgumentException("Invalid header buffer size.", nameof(header));
        if (!await FillAsync(read, header, true)) return null;
        var parsed = PacketHeader.Parse(header);
        byte[] body = new byte[parsed.BodyLength];
        await FillAsync(read, body, false);
        return new Packet(parsed.Opcode, body);
    }

    private static async Task<bool> FillAsync(
        Func<byte[], int, int, Task<int>> read, byte[] buffer, bool allowCleanEof)
    {
        int offset = 0;
        while (offset < buffer.Length)
        {
            int count = await read(buffer, offset, buffer.Length - offset);
            if (count == 0)
            {
                if (allowCleanEof && offset == 0) return false;
                throw new EndOfStreamException("Truncated frame.");
            }
            if (count < 0 || count > buffer.Length - offset)
                throw new IOException("Reader returned an invalid byte count.");
            offset += count;
        }
        return true;
    }
}
