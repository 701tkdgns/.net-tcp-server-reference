using System.Threading.Channels;
namespace TcpServer.Core.Queues;

internal sealed class SendQueue
{
    private readonly Channel<byte[]> _channel;
    public SendQueue(int capacity)
    {
        _channel = Channel.CreateBounded<byte[]>(new BoundedChannelOptions(capacity)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.Wait
        });
    }
    public bool TryEnqueue(byte[] frame) => _channel.Writer.TryWrite(frame);
    public IAsyncEnumerable<byte[]> ReadAllAsync(CancellationToken token) => _channel.Reader.ReadAllAsync(token);
    public void Complete() => _channel.Writer.TryComplete();
}
