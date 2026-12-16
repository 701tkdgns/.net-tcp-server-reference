using System.Net.Sockets;
using TcpServer.Core.Abstractions;
using TcpServer.Core.Queues;
using TcpServer.Core.Transport;
using TcpServer.Protocol;
using TcpServer.Protocol.Serialization;
namespace TcpServer.Core.Sessions;

internal sealed class TcpSession : ITcpSession
{
    private readonly Socket _socket;
    private readonly ITcpSessionHandler _handler;
    private readonly SendQueue _outgoing;
    private int _closed;
    public Guid Id { get; } = Guid.NewGuid();
    public string RemoteAddress { get; }

    public TcpSession(Socket socket, ITcpSessionHandler handler, int queueCapacity)
    {
        _socket = socket;
        _handler = handler;
        _outgoing = new SendQueue(queueCapacity);
        RemoteAddress = socket.RemoteEndPoint?.ToString() ?? "unknown";
    }

    public bool TryEnqueue(byte[] frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (frame.Length < ProtocolConstants.HeaderSize ||
            frame.Length > ProtocolConstants.HeaderSize + ProtocolConstants.MaxBody)
            throw new ArgumentException("Invalid frame size.", nameof(frame));
        if (Volatile.Read(ref _closed) != 0) return false;
        if (_outgoing.TryEnqueue(frame)) return true;
        Disconnect(); 
        return false;
    }

    public void Disconnect()
    {
        if (Interlocked.Exchange(ref _closed, 1) != 0) return;
        _outgoing.Complete();
        _socket.Dispose();
    }

    public async Task RunAsync(CancellationToken stopping)
    {
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(stopping);
        using var registration = stopping.Register(Disconnect);
        Task sending = SendLoopAsync(lifetime.Token);
        Task receiving = ReceiveLoopAsync(lifetime.Token);
        try 
        { 
            await Task.WhenAny(receiving, sending); 
        }
        finally
        {
            lifetime.Cancel();
            Disconnect();
            try { await Task.WhenAll(receiving, sending); }
            finally { await _handler.OnDisconnectedAsync(this); }
        }
    }

    private async Task ReceiveLoopAsync(CancellationToken token)
    {
        using var op = new SaeaSocketOperations();
        byte[] header = new byte[ProtocolConstants.HeaderSize];
        Task<int> Read(byte[] bytes, int offset, int count) =>
            op.Run(_socket.ReceiveAsync, bytes, offset, count);
        while (!token.IsCancellationRequested && await PacketDecoder.ReadAsync(Read, header) is { } packet)
            await _handler.OnPacketReceivedAsync(this, packet, token);
    }

    private async Task SendLoopAsync(CancellationToken token)
    {
        using var op = new SaeaSocketOperations();
        await foreach (byte[] frame in _outgoing.ReadAllAsync(token))
        {
            int offset = 0;
            while (offset < frame.Length)
            {
                token.ThrowIfCancellationRequested();
                int sent = await op.Run(_socket.SendAsync, frame, offset, frame.Length - offset);
                if (sent == 0) throw new EndOfStreamException("Send returned zero.");
                offset += sent; 
            }
        }
    }
}
