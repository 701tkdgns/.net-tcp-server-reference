using System.Text.Json;
using TcpServer.Protocol.Packets;
namespace TcpServer.Protocol.Serialization;

public static class JsonPacketCodec
{
    public static byte[] Encode<T>(ushort opcode, T value) =>
        PacketEncoder.Encode(opcode, JsonSerializer.SerializeToUtf8Bytes(value));

    public static T Decode<T>(Packet packet) where T : class =>
        JsonSerializer.Deserialize<T>(packet.Body) ?? throw new JsonException("Empty JSON value.");
}
