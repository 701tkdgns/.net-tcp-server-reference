namespace TcpServer.Core.Abstractions;
public interface ISession
{
    public Guid Id { get; }
    public string RemoteAddress { get; }
    public bool TryEnqueue(byte[] frame);
    public void Disconnect();
}
