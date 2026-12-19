using Microsoft.EntityFrameworkCore;
using Strike.Infrastructure;
using System.Diagnostics;

namespace Strike.Api;

public static class Operations
{
    static long requests, errors, milliseconds;
    public static async Task Observe(HttpContext context, RequestDelegate next)
    {
        var start = Stopwatch.GetTimestamp();
        var id = context.GetEndpoint()?.DisplayName?.Contains("Complete") == true &&
            Guid.TryParse(context.Request.Headers["X-Correlation-ID"], out var match) ? match : Guid.NewGuid();
        context.TraceIdentifier = id.ToString("N");
        context.Response.Headers["X-Correlation-ID"] = context.TraceIdentifier;
        try { await next(context); }
        finally
        {
            Interlocked.Increment(ref requests);
            if (context.Response.StatusCode >= 500) Interlocked.Increment(ref errors);
            Interlocked.Add(ref milliseconds, (long)Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }
    }
    public static string Metrics() =>
        $"strike_api_requests_total {Interlocked.Read(ref requests)}\nstrike_api_errors_total {Interlocked.Read(ref errors)}\n" +
        $"strike_api_duration_ms_total {Interlocked.Read(ref milliseconds)}\nstrike_api_allocated_bytes_total {GC.GetTotalAllocatedBytes()}\n";

    public static async Task<IResult> Summary(Database db, string? q, int? page, CancellationToken ct)
    {
        const int size = 20;
        var skip = Math.Clamp(page ?? 0, 0, 5000) * size;
        var search = q?.Trim().ToLowerInvariant() ?? "";
        if (search.Length > 40) return Results.BadRequest();
        var users = db.Users.Where(x => x.Username.Contains(search));
        var start = Stopwatch.GetTimestamp();
        var connections = await db.Database.SqlQuery<int>(
            $"""SELECT count(*)::integer AS "Value" FROM pg_stat_activity WHERE datname = current_database()""").SingleAsync(ct);
        var probe = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        return Results.Ok(new
        {
            Version = Environment.GetEnvironmentVariable("RELEASE_VERSION") ?? "local",
            Connections = connections, DatabaseMs = probe,
            ApiRequests = Interlocked.Read(ref requests), ApiErrors = Interlocked.Read(ref errors),
            ApiMeanMs = Interlocked.Read(ref milliseconds) / (double)Math.Max(1, Interlocked.Read(ref requests)),
            Completed = await db.Matches.CountAsync(ct),
            Total = await users.CountAsync(ct),
            ReportTotal = await db.Reports.CountAsync(ct),
            AuditTotal = await db.AuditLogs.CountAsync(ct),
            Reports = await db.Reports.OrderByDescending(x => x.Created).ThenBy(x => x.Id).Skip(skip).Take(size).ToListAsync(ct),
            Audit = await db.AuditLogs.OrderByDescending(x => x.Created).ThenBy(x => x.Id).Skip(skip).Take(size).ToListAsync(ct),
            Accounts = await users.OrderByDescending(x => x.Created).ThenBy(x => x.Id).Skip(skip).Take(size)
                .Select(x => new { x.Id, x.Username, x.Suspended, x.Role }).ToListAsync(ct)
        });
    }
}

public sealed class ExpiredSessions(IServiceScopeFactory scopes, ILogger<ExpiredSessions> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(10));
        while (await timer.WaitForNextTickAsync(ct))
        {
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<Database>();
            try
            {
                await db.RefreshTokens.Where(t => t.Expires < DateTime.UtcNow).OrderBy(t => t.Expires)
                    .Take(2000).ExecuteDeleteAsync(ct);
            }
            catch (System.Data.Common.DbException) { logger.LogWarning("Session cleanup deferred"); }
        }
    }
}
