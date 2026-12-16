using System.Net;
using System.Net.Sockets;
using TcpServer.Core.Abstractions;
using TcpServer.Core.Options;
using TcpServer.Core.Sessions;

namespace TcpServer.Core.Transport;
public sealed class TcpServer(TcpServerOptions options, ITcpSessionHandler handler, Action<Exception>? reportError = null)
{
    public async Task RunAsync(CancellationToken stopping)
    {
        if (options.Port is 1 or > 65535 || options.Backlog <= 0 || options.MaxConnections <= 0 || options.SendQueueCapacity <= 0)
            throw new ArgumentOutOfRangeException(nameof(options));

        using var listener = new Socket(options.Address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
        listener.Bind(new IPEndPoint(options.Address, options.Port));
        listener.Listen(options.Backlog);
        var sessions = new List<Task>();
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(stopping);
        try
        {
            while (!lifetime.IsCancellationRequested)
            {
                Socket peer = await listener.AcceptAsync(lifetime.Token);
                sessions.RemoveAll(task => task.IsCompleted);
                if (sessions.Count >= options.MaxConnections) { peer.Dispose(); continue; }
                sessions.Add(RunPeerAsync(peer, lifetime.Token));
            }
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        finally
        {
            lifetime.Cancel();
            lifetime.Dispose();
            await Task.WhenAll(sessions);
        }
    }

    private async Task RunPeerAsync(Socket peer, CancellationToken token)
    {
        using (peer)
        {
            try
            {
                peer.NoDelay = true;
                await new TcpSession(peer, handler, options.SendQueueCapacity).RunAsync(token);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                try
                {
                    reportError?.Invoke(ex);
                }
                catch { }
            }
        }
    }
}