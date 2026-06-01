using Cupid.Contracts;
using Cupid.Server.Hubs;
using Cupid.Server.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();
builder.Services.AddSingleton<PersonRegistry>();

var app = builder.Build();

app.MapHub<CupidHub>("/cupidHub");
app.Run("http://localhost:5000");
//app.Run();
