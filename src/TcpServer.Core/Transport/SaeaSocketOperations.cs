using System.Net.Sockets;
namespace TcpServer.Core.Transport;
internal sealed class SaeaSocketOperations : IDisposable
{
    private readonly SocketAsyncEventArgs _args = new SocketAsyncEventArgs();
    private TaskCompletionSource<int>? _pending;
    public SaeaSocketOperations() => _args.Completed += OnCompleted;
    public Task<int> Run(Func<SocketAsyncEventArgs, bool> start, byte[] buffer, int offset, int count)
    {
        var completion = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (Interlocked.CompareExchange(ref _pending, completion, null) is not null)
            throw new InvalidOperationException("An I/O operation is already pending.");
        try
        {
            _args.SetBuffer(buffer, offset, count);
            if (!start(_args))
            {
                Complete(_args);
            }
        }
        catch (Exception ex)
        {
            Interlocked.Exchange(ref _pending, null)?.TrySetException(ex);
        }
        return completion.Task;
    }
    private void OnCompleted(object? sender, SocketAsyncEventArgs args) => Complete(args);
    private void Complete(SocketAsyncEventArgs args)
    {
        SocketError error = args.SocketError;
        int count = args.BytesTransferred;
        var completion = Interlocked.Exchange(ref _pending, null);
        if (error == SocketError.Success) completion?.TrySetResult(count);
        else completion?.TrySetException(new SocketException((int)error));
    }
    public void Dispose() => _args.Dispose();
}