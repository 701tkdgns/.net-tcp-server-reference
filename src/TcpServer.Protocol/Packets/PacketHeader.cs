using System.Buffers.Binary;
namespace TcpServer.Protocol.Packets;

public readonly record struct PacketHeader(ushort Opcode, int BodyLength)
{
    public static PacketHeader Parse(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length != ProtocolConstants.HeaderSize ||
            BinaryPrimitives.ReadUInt16BigEndian(bytes) != ProtocolConstants.Version)
            throw new InvalidDataException("Invalid header or version.");
        int length = BinaryPrimitives.ReadInt32BigEndian(bytes[4..]);
        if (length is < 0 or > ProtocolConstants.MaxBody)
            throw new InvalidDataException("Invalid body length.");
        return new(BinaryPrimitives.ReadUInt16BigEndian(bytes[2..]), length);
    }
}
