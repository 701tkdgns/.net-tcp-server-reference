using System.Buffers.Binary;
using System.Text.Json;

namespace TcpServer.Protocol;
public static class Frame
{
    public const int HeaderSize = 8;
    public const int MaxBody = 8192;
    private const ushort Version = 1;

    public static byte[] Encode<T>(Kind kind, T value)
    {
        byte[] body = JsonSerializer.SerializeToUtf8Bytes(value);
        if (body.Length > MaxBody) throw new InvalidDataException("Body too large.");
        byte[] frame = new byte[HeaderSize + body.Length];
        BinaryPrimitives.WriteUInt16BigEndian(frame, Version);
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(2), (ushort)kind);
        BinaryPrimitives.WriteInt32BigEndian(frame.AsSpan(4), body.Length);
        body.CopyTo(frame, HeaderSize);
        return frame;
    }

    public static (Kind Kind, int Length) ParseHeader(ReadOnlySpan<byte> header)
    {
        if (header.Length != HeaderSize || BinaryPrimitives.ReadUInt16BigEndian(header) != Version)
            throw new InvalidDataException("Invalid header or version.");
        int length = BinaryPrimitives.ReadInt32BigEndian(header[4..]);
        if (length is < 0 or > MaxBody) throw new InvalidDataException("Invalid body length.");
        return ((Kind)BinaryPrimitives.ReadUInt16BigEndian(header[2..]), length);
    }

    public static T Decode<T>(Packet packet) where T : class =>
        JsonSerializer.Deserialize<T>(packet.Body) ?? throw new JsonException("Empty JSON value.");

    // Each read contract returns at most count bytes. EOF is clean only between frames.
    public static async Task<Packet?> ReadAsync(Func<byte[], int, int, Task<int>> read, byte[] header)
    {
        if (!await FillAsync(read, header, allowCleanEof: true)) return null;
        var (kind, length) = ParseHeader(header);
        byte[] body = new byte[length];
        await FillAsync(read, body, allowCleanEof: false);
        return new Packet(kind, body);
    }

    private static async Task<bool> FillAsync(Func<byte[], int, int, Task<int>> read,
        byte[] buffer, bool allowCleanEof)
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
            offset += count;
        }
        return true;
    }
}
