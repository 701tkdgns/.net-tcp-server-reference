using System.Buffers.Binary;

namespace TcpServer.Protocol.Serialization;

public static class PacketEncoder
{
    public static byte[] Encode(ushort opcode, ReadOnlySpan<byte> body)
    {
        if (body.Length > ProtocolConstants.MaxBody)
            throw new InvalidDataException("Body too large.");
        var frame = new byte[ProtocolConstants.HeaderSize + body.Length];
        BinaryPrimitives.WriteUInt16BigEndian(frame, ProtocolConstants.Version);
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(2), opcode);
        BinaryPrimitives.WriteInt32BigEndian(frame.AsSpan(4), body.Length);
        body.CopyTo(frame.AsSpan(ProtocolConstants.HeaderSize));
        return frame;
    }
}
