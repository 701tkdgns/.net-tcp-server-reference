using System.Text.Json;
using Chat.Server.Rooms;
using Chat.Shared;
using TcpServer.Core.Abstractions;
using TcpServer.Protocol.Packets;
using ISession = TcpServer.Core.Abstractions.ISession;
namespace Chat.Server.Handlers;

internal sealed class ChatSessionHandler(RoomDirectory rooms) : ISessionHandler
{
    public ValueTask OnPacketReceivedAsync(ISession session, Packet packet, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        switch((Kind)packet.Opcode)
        {
            case Kind.Join:
                rooms.Join(session, ChatFrame.Decode<Join>(packet));
                break;
            case Kind.Say:
                rooms.Publish(session, ChatFrame.Decode<Say>(packet));
                break;
            case Kind.Leave:
                using (var json = JsonDocument.Parse(packet.Body))
                    if (json.RootElement.ValueKind != JsonValueKind.Object)
                        throw new InvalidDataException("Leave requires an object.");
                rooms.Leave(session, acknowledge: true);
                break;
            default:
                throw new InvalidDataException("Unexpected client opcode.");
        }
        return ValueTask.CompletedTask;
    }

    public ValueTask OnDIsconnectedAsync(ISession session)
    {
        rooms.Leave(session, acknowledge: false);
        return ValueTask.CompletedTask;
    }
}
