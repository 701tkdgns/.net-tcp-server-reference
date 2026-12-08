using Chat.Server;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading.Channels;
using TcpServer.Protocol;

namespace Server;

internal sealed class ChatSession(Socket socket, RoomDirectory rooms)
{
    private readonly Channel<byte[]> outgoing = Channel.CreateBounded<byte[]>(new BoundedChannelOptions(64)
    {
        SingleReader = true, FullMode = BoundedChannelFullMode.Wait    
    });
    private int aborted;
    
    public void Enqueue(byte[] frame)
    {
        if (!outgoing.Writer.TryWrite(frame)) Abort();
    }

    public void Error(string text) => Enqueue(Frame.Encode(Kind.Error, new Notice(text)));

    private void Abort()
    {
        if (Interlocked.Exchange(ref aborted, 1) == 0) socket.Dispose();
    }

    public async Task RunAsync(CancellationToken stopping)
    {
        using var registration = stopping.Register(Abort);
        var sending = SendLoopAsync();
        var receiving = ReceiveLoopAsync();
        try
        {
            await Task.WhenAny(receiving, sending);
        }
        finally
        {
            outgoing.Writer.TryComplete();
            Abort();
            // Both I/O loops must finish before the session is released.
            try
            {
                await Task.WhenAll(receiving, sending);
            }
            finally
            {
                rooms.Leave(this, acknowledge: false);
            }
        }
    }

    private async Task ReceiveLoopAsync()
    {
        using var op = new SocketOperation();
        var header = new byte[Frame.HeaderSize];
        Task<int> Read(byte[] bytes, int offset, int count) => op.Run(socket.ReceiveAsync, bytes, offset, count);
        while(await Frame.ReadAsync(Read, header) is { } packet)
        {
            switch (packet.Kind)
            {
                case Kind.Join: 
                    rooms.Join(this, Frame.Decode<Join>(packet)); 
                    break;
                case Kind.Say:
                    rooms.Publish(this, Frame.Decode<Say>(packet));
                    break;
                case Kind.Leave:
                    {
                        using var json = JsonDocument.Parse(packet.Body);
                        if (json.RootElement.ValueKind != JsonValueKind.Object)
                            throw new InvalidDataException("Leave requires an object.");
                        rooms.Leave(this, acknowledge: true);
                        break;
                    }
                default:
                    throw new InvalidDataException("Unexpected client opcode");
            }
        }
    }

    private async Task SendLoopAsync()
    {
        using var op = new SocketOperation();
        await foreach (byte[] frame in outgoing.Reader.ReadAllAsync())
        {
            int offset = 0;
            while (offset < frame.Length)
            {
                int sent = await op.Run(socket.SendAsync, frame, offset, frame.Length - offset);
                if (sent == 0) throw new EndOfStreamException("Send returned zero.");
                offset += sent;
            }
        }
    }
}
