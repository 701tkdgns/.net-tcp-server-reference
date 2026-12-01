using Chat.Server;
using Server;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSingleton<RoomDirectory>();
builder.Services.AddSingleton<IRoomStats>(
    services => services.GetRequiredService<RoomDirectory>());
builder.Services.AddHostedService<ChatListener>();

var app = builder.Build();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
