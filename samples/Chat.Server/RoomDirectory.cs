using Server;
using TcpServer.Protocol;

namespace Chat.Server;

internal sealed class RoomDirectory : IRoomStats
{
    private readonly record struct RoomKey(string Channel, string Room);
    private sealed record Member(RoomKey Key, string Name);
    private readonly object gate = new();
    private readonly Dictionary<RoomKey, HashSet<ChatSession>> rooms = new();
    private readonly Dictionary<ChatSession, Member> members = new();

    private static bool Valid(string? value, int max) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= max && !value.Any(char.IsControl);

    public void Join(ChatSession session, Join request)
    {
        if (!Valid(request.Channel, 24) || !Valid(request.Room, 24) || !Valid(request.Name, 20))
        {
            session.Error("Channel/room: 1-24 characters. Name: 1-20. No control characters.");
            return;
        }
        var key = new RoomKey(request.Channel.Trim(), request.Room.Trim());
        string name = request.Name.Trim();
        lock (gate)
        {
            if (members.ContainsKey(session)) { session.Error("Leave your current room first."); return; }
            if (!rooms.TryGetValue(key, out var peers)) rooms[key] = peers = new();
            if (peers.Any(peer => members[peer].Name == name)) { session.Error("Name in use."); return; }
            peers.Add(session);
            members.Add(session, new Member(key, name));
            session.Enqueue(Frame.Encode(Kind.Joined, new Notice($"Joined {key.Channel}/{key.Room} as {name}")));
        }
    }

    public void Publish(ChatSession sender, Say request)
    {
        if (!Valid(request.Text, 512)) { sender.Error("Text: 1-512 characters. No control characters."); return; }
        lock (gate)
        {
            if (!members.TryGetValue(sender, out var member)) { sender.Error("Join a room first."); return; }
            var key = member.Key;
            var frame = Frame.Encode(Kind.Message, new Message(key.Channel, key.Room, member.Name, request.Text));
            foreach (var peer in rooms[key]) peer.Enqueue(frame);
        }
    }

    public void Leave(ChatSession session, bool acknowledge)
    {
        lock (gate)
        {
            if (!members.Remove(session, out var member))
            {
                if (acknowledge) session.Error("No active room.");
                return;
            }
            var peers = rooms[member.Key];
            peers.Remove(session);
            if (peers.Count == 0) rooms.Remove(member.Key);
            if (acknowledge) session.Enqueue(Frame.Encode(Kind.Left, new Notice("Left room.")));
        }
    }

    public object Snapshot()
    {
        lock (gate) return new { rooms = rooms.Count, joinedSessions = members.Count };
    }
}
