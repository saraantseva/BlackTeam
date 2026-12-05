using BlackTeam.BLL;
using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.Contracts;
using BlackTeam.DAL;
using BlackTeam.UI.Server.Hubs;
using BlackTeam.UI.Server.Notifications;
using BlackTeam.UI.Server.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDal(builder.Configuration);
builder.Services.AddBll();
builder.Services.AddSignalR();

builder.Services.AddScoped<IRealtimeNotifier, SignalRRealtimeNotifier>();
builder.Services.AddHostedService<RoundSessionMonitorService>();
builder.Services.AddDataProtection();
builder.Services.AddSingleton<ISessionTokenService, DataProtectionSessionTokenService>();

var app = builder.Build();

await app.Services.InitializeDatabaseAsync();

app.UseHttpsRedirection();
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();

app.MapHub<GameHub>(HubMethods.HubUrl);
app.MapFallbackToFile("index.html");

app.Run();
