using BlackTeam.BLL;
using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.BLL.Options;
using BlackTeam.Contracts;
using BlackTeam.DAL;
using BlackTeam.UI.Server.Endpoints;
using BlackTeam.UI.Server.Hubs;
using BlackTeam.UI.Server.Notifications;
using BlackTeam.UI.Server.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using static BlackTeam.UI.Server.Services.DataProtectionSessionTokenService;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDal(builder.Configuration);
builder.Services.AddBll();
builder.Services.AddSignalR();

builder.Services.AddScoped<IRealtimeNotifier, SignalRRealtimeNotifier>();
builder.Services.AddSingleton<IConnectionRegistry, InMemoryConnectionRegistry>();

builder.Services.AddHostedService<RoundSessionMonitorService>();
builder.Services.AddDataProtection();
builder.Services.AddSingleton<ISessionTokenService, DataProtectionSessionTokenService>();
builder.Services.Configure<TableTimeoutOptions>(
    builder.Configuration.GetSection(TableTimeoutOptions.SectionName));
builder.Services.AddDataProtection()
    .SetApplicationName("BlackTeam.Blackjack")
    .PersistKeysToBlackjackDatabase();
builder.Services
    .AddAuthentication(SessionTokenAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, SessionTokenAuthenticationHandler>(
        SessionTokenAuthenticationHandler.SchemeName, _ => { });

builder.Services.AddAuthorization();

var app = builder.Build();

await app.Services.InitializeDatabaseAsync();

app.UseHttpsRedirection();
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapHub<GameHub>(HubMethods.HubUrl);
app.MapFallbackToFile("index.html");

app.Run();
