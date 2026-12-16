using OpenTelemetry.Trace;
using OpenTelemetry.Resources;
using Strike.Api;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Strike.Infrastructure;
using Microsoft.AspNetCore.Server.Kestrel.Core;

if (args is ["probe"])
{
    using var client = new HttpClient();
    return (await client.GetAsync("http://127.0.0.1:5011/health/ready")).IsSuccessStatusCode ? 0 : 1;
}

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders().AddJsonConsole().AddFilter("Microsoft.AspNetCore", LogLevel.Warning).AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Warning);
var config = builder.Configuration;
builder.WebHost.ConfigureKestrel(k =>
{
    k.ListenAnyIP(5011, l => l.Protocols = HttpProtocols.Http1);
    k.ListenAnyIP(5010, l => l.Protocols = HttpProtocols.Http2);
    k.Limits.MaxRequestBodySize = 16384;
});
var connection = new NpgsqlConnectionStringBuilder
{
    Host = config["DB_HOST"] ?? "postgres", Port = config.GetValue("DB_PORT", 5432),
    Database = "strike", Username = "strike", Password = config["DB_PASSWORD"] ?? File.ReadAllText("/db/password").Trim()
};
builder.Services.AddDbContext<Database>(o => o.UseNpgsql(connection.ConnectionString));
builder.Services.AddSecurity();
builder.Services.AddHostedService<ExpiredSessions>();
builder.Services.AddGrpc();
if (!string.IsNullOrWhiteSpace(config["OTEL_EXPORTER_OTLP_ENDPOINT"]))
    builder.Services.AddOpenTelemetry().ConfigureResource(r => r.AddService("strike-api"))
        .WithTracing(t => t.AddAspNetCoreInstrumentation().AddOtlpExporter());
builder.Services.AddHttpClient("game", c => { c.BaseAddress = new Uri(config["GAME_HTTP"] ?? "http://game:5012"); c.Timeout = TimeSpan.FromSeconds(2); });
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
var app = builder.Build();
using (var scope = app.Services.CreateScope())
    await scope.ServiceProvider.GetRequiredService<Database>().Database.MigrateAsync();
if (args is ["migrate"]) return 0;
app.Use(Operations.Observe);
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.MapAuth();
app.MapPlayers();
app.MapGrpcService<ResultService>();
app.MapOpenApi();
app.MapGet("/metrics", Operations.Metrics);
app.MapGet("/health/live", () => Results.Ok());
app.MapGet("/health/ready", async (Database db, CancellationToken ct) =>
{
    try
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(2));
        return await db.GameModes.AnyAsync(x => x.Id == 3,deadline.Token) ? Results.Ok() : Results.StatusCode(503);
    }
    catch (Exception ex) when (ex is NpgsqlException or OperationCanceledException or TimeoutException
        or InvalidOperationException { InnerException: NpgsqlException })
    {
        return Results.StatusCode(503);
    }
});
await app.RunAsync();
return 0;
public partial class Program { }
