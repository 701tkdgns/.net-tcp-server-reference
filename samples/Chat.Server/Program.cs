using Chat.Server.Handlers;
using Chat.Server.Hosting;
using Chat.Server.Rooms;
using Server;
using TcpServer.Core.Abstractions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSingleton<RoomDirectory>();
builder.Services.AddSingleton<IRoomStats>(
    services => services.GetRequiredService<RoomDirectory>());
builder.Services.AddSingleton<ISessionHandler, ChatSessionHandler>();
builder.Services.AddHostedService<TcpServerHostedService>();

var app = builder.Build();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
