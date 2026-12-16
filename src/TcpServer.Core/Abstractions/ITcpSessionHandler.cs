using TcpServer.Protocol.Packets;
namespace TcpServer.Core.Abstractions;
public interface ITcpSessionHandler
{
    public ValueTask OnPacketReceivedAsync(ITcpSession session, Packet packet, CancellationToken token);
    public ValueTask OnDisconnectedAsync(ITcpSession session);
}
