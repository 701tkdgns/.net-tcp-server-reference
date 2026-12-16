namespace TcpServer.Core.Abstractions;
public interface ITcpSession
{
    public Guid Id { get; }
    public string RemoteAddress { get; }
    public bool TryEnqueue(byte[] frame);
    public void Disconnect();
}
