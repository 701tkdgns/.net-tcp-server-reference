namespace TcpServer.Protocol.Packets;
public sealed record Packet(
    ushort Opcode, 
    byte[] Body
);
