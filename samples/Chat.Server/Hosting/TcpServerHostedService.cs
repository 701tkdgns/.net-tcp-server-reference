using System.Net;
using TcpServer.Core.Abstractions;
using TcpServer.Core.Options;
using TcpServer.Core.Transport;
namespace Chat.Server.Hosting;

internal sealed class TcpServerHostedService(ISessionHandler handler, IConfiguration config, ILogger<TcpServerHostedService> log) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var options = new TcpServerOptions
        {
            Address = IPAddress.Parse(config.GetValue("Chat:Address", "127.0.0.1")!),
            Port = config.GetValue("Chat:Port", 7070),
            Backlog = config.GetValue("Chat:Backlog", 128),
            MaxConnections = config.GetValue("Chat:MaxConnections", 256),
            SendQueueCapacity = config.GetValue("Chat:SendQueueCapacity", 64)
        };
        var server = new TcpServer(options, handler, ex => log.LogDebug(ex, "TCP session closed"));
        log.LogInformation("Starting TCP server on {Address}:{Port}", options.Address, options.Port);
        return server.RunAsync(stoppingToken);
    }
}
