namespace TcpServer.Protocol;

public enum Kind:ushort
{
    Join = 1,
    Say = 2,
    Leave = 3,
    Joined = 101,
    Message = 102,
    Left = 103,
    Error = 104
}

public sealed record Join(string Channel, string Room, string Name);
public sealed record Say(string Text);
public sealed record Notice(string Text);
public sealed record Message(string Channel, string Room, string From, string Text);
public sealed record Packet(Kind Kind, byte[] Body);
