using TcpServer.Protocol;
using System.Net.Sockets;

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
    }
}
catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
{
    Console.Error.WriteLine(ex.Message);
}

static async Task ReceiveAsync(NetworkStream stream, CancellationToken token)
{
    var header = new byte[Frame.HeaderSize];
    Task<int> Read(byte[] data, int offset, int count) => stream.ReadAsync(data, offset, count, token);
    while (await Frame.ReadAsync(Read, header) is { } packet)
    {
        if (packet.Kind == Kind.Message)
        {
            var msg = Frame.Decode<Message>(packet);
            Console.WriteLine($"[{msg.Channel}/{msg.Room}] {msg.From}> {msg.Text}");
        }
        else
        {
            Console.WriteLine($"[{packet.Kind}] {Frame.Decode<Notice>(packet).Text}");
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
            frame = Frame.Encode(Kind.Join, new Join(fields[1], fields[2], fields[3]));
        }
        else if (line == "/leave") 
        {
            frame = Frame.Encode(Kind.Leave, new { });
        }
        else
        {
            if (line.Length is < 1 or > 512) { Console.WriteLine("Enter 1-512 characters."); continue; }
            frame = Frame.Encode(Kind.Say, new Say(line));
        }
        await stream.WriteAsync(frame, token);
    }
}