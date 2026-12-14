using System.Net;
namespace TcpServer.Core.Options;

public sealed record TcpServerOptions
{
    public IPAddress Address { get; init; } = IPAddress.Loopback;
    public int Port { get; init; } = 7070;
    public int Backlog { get; init; } = 128;
    public int MaxConnections { get; init; } = 256;
    public int SendQueueCapacity { get; init; } = 64;
}
