using Chat.Server;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace Server;

internal sealed class ChatListener(RoomDirectory rooms, IConfiguration config, ILogger<ChatListener> log) : BackgroundService
{
    private readonly Socket listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        var port = config.GetValue("Chat:Port", 7070);
        listener.Bind(new IPEndPoint(IPAddress.Any, port));
        listener.Listen(128);
        log.LogInformation("TCP listening on {Endpoint}", listener.LocalEndPoint);
        return base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var sessions = new List<Task>();
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        try
        {
            while (!lifetime.IsCancellationRequested)
            {
                Socket peer = await listener.AcceptAsync(lifetime.Token);
                sessions.RemoveAll(session => session.IsCompleted);
                if (sessions.Count >= 256) { peer.Dispose(); continue; }
                sessions.Add(RunPeerAsync(peer, lifetime.Token));
            }
        }
        catch(OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        finally
        {
            lifetime.Cancel();
            listener.Dispose();
            await Task.WhenAll(sessions);
        }
    }

    private async Task RunPeerAsync(Socket peer, CancellationToken stopping)
    {
        using (peer)
        {
            try
            {
                peer.NoDelay = true;
                await new ChatSession(peer, rooms).RunAsync(stopping);
            }
            catch (Exception ex) when (ex is SocketException or IOException or ObjectDisposedException or JsonException or InvalidDataException)
            {
                log.LogDebug(ex, "TCP session closed");
            }
            catch (Exception ex)
            {
                log.LogError(ex, "Unexpected session failure");
            }
        }
    }
}