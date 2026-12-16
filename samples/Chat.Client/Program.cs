using Chat.Shared;
using System.Net.Sockets;
using System.Text.Json;
using TcpServer.Protocol;
using TcpServer.Protocol.Serialization;

string host = args.ElementAtOrDefault(0) ?? "127.0.0.1";
int port = args.Length > 1 ? int.Parse(args[1]) : 7070;
using var tcp = new TcpClient();
try
{
    await tcp.ConnectAsync(host, port);
    using NetworkStream stream = tcp.GetStream();
    using var stop = new CancellationTokenSource();
    Console.WriteLine("/join channel room name | /leave | /quit | type a message");
    var receive = ReceiveAsync(stream, stop.Token);
    var input = InputAsync(stream, stop.Token);
    try
    {
        await await Task.WhenAny(receive, input);
    }
    finally
    {
        stop.Cancel();
        tcp.Close();
        try
        {
            await receive;
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        catch (IOException) when (stop.IsCancellationRequested) { }
        catch (ObjectDisposedException) when (stop.IsCancellationRequested) { }
        if (input.IsCompleted)
        {
            await input;
        }
        else
        {
            _ = input.ContinueWith(t =>
            {
                _ = t.Exception;
            }, TaskContinuationOptions.OnlyOnFaulted);
        }
    }
}
catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException or JsonException or InvalidDataException)
{
    Console.Error.WriteLine(ex.Message);
}

static async Task ReceiveAsync(NetworkStream stream, CancellationToken token)
{
    var header = new byte[ProtocolConstants.HeaderSize];
    Task<int> Read(byte[] data, int offset, int count) => stream.ReadAsync(data, offset, count, token);
    while (await PacketDecoder.ReadAsync(Read, header) is { } packet)
    {
        if ((Kind)packet.Opcode == Kind.Message)
        {
            var msg = ChatFrame.Decode<Message>(packet);
            Console.WriteLine($"[{msg.Channel}/{msg.Room}] {msg.From}> {msg.Text}");
        }
        else
        {
            Console.WriteLine($"[{(Kind)packet.Opcode}] {ChatFrame.Decode<Notice>(packet).Text}");
        }
    }
}

static async Task InputAsync(NetworkStream stream, CancellationToken token)
{
    while(!token.IsCancellationRequested)
    {
        string? line = await Task.Run(Console.ReadLine, token);
        if (line is null or "/quit") return;
        byte[] frame;
        if (line.StartsWith("/join ", StringComparison.Ordinal))
        {
            string[] fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length != 4) { 
                Console.WriteLine("/join channel room name"); 
                continue; 
            }
            frame = ChatFrame.Encode(Kind.Join, new Join(fields[1], fields[2], fields[3]));
        }
        else if (line == "/leave") 
        {
            frame = ChatFrame.Encode(Kind.Leave, new { });
        }
        else
        {
            if (line.Length is < 1 or > 512) { Console.WriteLine("Enter 1-512 characters."); continue; }
            frame = ChatFrame.Encode(Kind.Say, new Say(line));
        }
        await stream.WriteAsync(frame, token);
    }
}