using System.Net.Sockets;

namespace Chat.Server;

// Exactly one calling loop per instance. Receive and send own separate instances.
internal sealed class SocketOperation : IDisposable
{
    private readonly SocketAsyncEventArgs args = new();
    private TaskCompletionSource<int>? pending;

    public SocketOperation() => args.Completed += OnCompleted;

    public Task<int> Run(Func<SocketAsyncEventArgs, bool> start, byte[] bytes, int offset, int count)
    {
        args.SetBuffer(bytes, offset, count);
        var completion = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        pending = completion;
        if (!start(args)) Finish(args); // Synchronous completion never raises Completed.
        return completion.Task;
    }

    private void OnCompleted(object? sender, SocketAsyncEventArgs result) => Finish(result);

    private void Finish(SocketAsyncEventArgs result)
    {
        var completion = pending!;
        pending = null;
        if (result.SocketError == SocketError.Success) completion.SetResult(result.BytesTransferred);
        else completion.SetException(new SocketException((int)result.SocketError));
    }

    public void Dispose() => args.Dispose();
}
