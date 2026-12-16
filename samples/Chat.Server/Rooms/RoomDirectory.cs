using Chat.Shared;
using TcpServer.Core.Abstractions;

namespace Chat.Server.Rooms;

internal sealed class RoomDirectory : IRoomStats
{
    private readonly record struct RoomKey(string Channel, string Room);
    private sealed record Member(RoomKey Key, string Name);
    private readonly object gate = new();
    private readonly Dictionary<RoomKey, HashSet<ITcpSession>> rooms = new();
    private readonly Dictionary<ITcpSession, Member> members = new();

    private static bool Valid(string? value, int max) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= max && !value.Any(char.IsControl);

    private static void Error(ITcpSession session, string text) =>
        session.TryEnqueue(ChatFrame.Encode(Kind.Error, new Notice(text)));

    public void Join(ITcpSession session, Join request)
    {
        if (!Valid(request.Channel, 24) || !Valid(request.Room, 24) || !Valid(request.Name, 20))
        {
            Error(session, "Channel/room: 1-24 characters. Name: 1-20. No control characters.");
            return;
        }
        var key = new RoomKey(request.Channel.Trim(), request.Room.Trim());
        string name = request.Name.Trim();
        lock (gate)
        {
            if (members.ContainsKey(session))
            {
                Error(session, "Leave your current room first.");
                return;
            }
            if (!rooms.TryGetValue(key, out var peers))
            {
                rooms[key] = peers = new();
            }
            if (peers.Any(peer => members[peer].Name == name)) 
            { 
                Error(session, "Name in use."); 
                return; 
            }
            peers.Add(session);
            members.Add(session, new Member(key, name));
            session.TryEnqueue(ChatFrame.Encode(Kind.Joined, new Notice($"Joined {key.Channel}/{key.Room} as {name}")));
        }
    }

    public void Publish(ITcpSession sender, Say request)
    {
        if (!Valid(request.Text, 512)) 
        { 
            Error(sender, "Text: 1-512 characters. No control characters."); 
            return; 
        }
        lock (gate)
        {
            if (!members.TryGetValue(sender, out var member)) 
            { 
                Error(sender, "Join a room first."); 
                return; 
            }
            var key = member.Key;
            var frame = ChatFrame.Encode(Kind.Message, new Message(key.Channel, key.Room, member.Name, request.Text));
            foreach (var peer in rooms[key])
            {
                peer.TryEnqueue(frame);
            }
        }
    }

    public void Leave(ITcpSession session, bool acknowledge)
    {
        lock (gate)
        {
            if (!members.Remove(session, out var member))
            {
                if (acknowledge)
                {
                    Error(session, "No active room.");
                }
                return;
            }
            var peers = rooms[member.Key];
            peers.Remove(session);
            if (peers.Count == 0)
            {
                rooms.Remove(member.Key);
            }
            if (acknowledge)
            {
                session.TryEnqueue(ChatFrame.Encode(Kind.Left, new Notice("Left room.")));
            }
        }
    }

    public object Snapshot()
    {
        lock (gate)
        {
            return new { rooms = rooms.Count, joinedSessions = members.Count };
        }
    }
}
