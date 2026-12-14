using TcpServer.Protocol.Packets;
namespace TcpServer.Core.Abstractions;
public interface ISessionHandler
{
    public ValueTask OnPacketReceivedAsync(ISession session, Packet packet, CancellationToken token);
    public ValueTask OnDisconnectedAsync(ISession session);
}
