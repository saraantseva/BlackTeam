using BlackTeam.BLL;
using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.Contracts;
using BlackTeam.DAL;
using BlackTeam.DAL.Persistence;
using BlackTeam.DAL.Persistence.Seed;
using BlackTeam.UI.Server.Hubs;
using BlackTeam.UI.Server.Notifications;
using BlackTeam.UI.Server.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDal(builder.Configuration);
builder.Services.AddBll();
builder.Services.AddSignalR();

builder.Services.AddScoped<IRealtimeNotifier, SignalRRealtimeNotifier>();
builder.Services.AddHostedService<RoundSessionMonitorService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BlackjackDbContext>();
    await db.Database.MigrateAsync();
    await DatabaseSeeder.SeedAsync(db);
}

app.UseHttpsRedirection();
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();

app.MapHub<GameHub>(HubMethods.HubUrl);
app.MapFallbackToFile("index.html");

app.Run();
