using Microsoft.EntityFrameworkCore;
using Strike.Application;
using Strike.Domain;
using Strike.Infrastructure;
using System.Security.Claims;

namespace Strike.Api;

public record Preferences(string Avatar, bool Haptics);
public record Complaint(Guid Subject, string Reason);
public record Moderation(bool Suspended);
public static class Players
{
    public static void MapPlayers(this WebApplication app)
    {
        var api = app.MapGroup("/api/v1").RequireAuthorization();
        api.MapGet("/players/me", async (Database db, ClaimsPrincipal viewer) =>
            await db.Users.Where(u => u.Id == viewer.Id()).Select(u => new
            {
                u.Id, u.Username, u.Role, u.Profile, u.Stats, Level = 1 + u.Stats.Xp / 250,
                Accuracy = u.Stats.Attempts == 0 ? 0 : (double)u.Stats.Tags / u.Stats.Attempts
            }).SingleAsync());
        api.MapPut("/players/me", async (Database db, ClaimsPrincipal viewer, Preferences input) =>
        {
            if (input.Avatar is not ("orbit" or "nova" or "comet")) return Results.BadRequest();
            var profile = await db.PlayerProfiles.SingleAsync(x => x.UserId == viewer.Id());
            profile.Avatar = input.Avatar;
            profile.Haptics = input.Haptics;
            await db.SaveChangesAsync();
            return Results.Ok(profile);
        });
        api.MapDelete("/players/me", async (Database db, ClaimsPrincipal viewer) =>
        {
            await db.Users.Where(u => u.Id == viewer.Id()).ExecuteDeleteAsync();
            return Results.NoContent();
        });
        api.MapGet("/players/{id:guid}/stats", async (Guid id, Database db) =>
            await db.PlayerStatistics.FindAsync(id) is Stats stats ? Results.Ok(stats) : Results.NotFound());
        api.MapGet("/game-modes", (Database db) => db.GameModes.ToListAsync());
        api.MapGet("/achievements", (Database db, ClaimsPrincipal viewer) =>
            db.Achievements.OrderBy(a => a.Id).Select(a => new { a.Name, Unlocked = db.PlayerAchievements
                .Any(u => u.UserId == viewer.Id() && u.AchievementId == a.Id) }).ToListAsync());
        api.MapGet("/leaderboards", (Database db, int? season) =>
        {
            if (season == null)
                return db.Users.Where(u => !u.Suspended && u.Stats.Games > 0).OrderByDescending(u => u.Stats.Xp)
                    .ThenBy(u => u.Username).Take(50).Select(u => new { u.Username, u.Stats.Xp }).ToListAsync();
            return (from p in db.MatchParticipants
                    join g in db.Matches on p.GameId equals g.Id
                    join u in db.Users on p.UserId equals u.Id
                    where !u.Suspended && g.SeasonId == season
                    group p by u.Username into entries
                    select new { Username = entries.Key, Xp = entries.Sum(x => x.Xp) })
                    .OrderByDescending(row => row.Xp).ThenBy(row => row.Username).Take(50).ToListAsync();
        });
        api.MapGet("/matches/history", (Database db, ClaimsPrincipal viewer) =>
            (from p in db.MatchParticipants join g in db.Matches on p.GameId equals g.Id
             join o in db.MatchResults on p.GameId equals o.GameId
             where p.UserId == viewer.Id() orderby g.Completed descending
             select new { g.Id, g.Completed, o.Red, o.Blue, o.Mvp, p.Team, p.Xp }).Take(50).ToListAsync());
        api.MapGet("/matches/{id:guid}", async (Guid id, Database db, ClaimsPrincipal viewer) =>
        {
            if (!await db.MatchParticipants.AnyAsync(p => p.GameId == id && p.UserId == viewer.Id()))
                return Results.NotFound();
            return Results.Ok(new { Result = await db.MatchResults.FindAsync(id),
                Players = await db.MatchParticipants.Where(p => p.GameId == id).ToListAsync() });
        });
        api.MapPost("/reports", async (Database db, ClaimsPrincipal viewer, Complaint input) =>
        {
            if (input.Subject == viewer.Id() || input.Reason is not { Length: >= 3 and <= 500 } ||
                !await db.Users.AnyAsync(u => u.Id == input.Subject)) return Results.BadRequest();
            db.Reports.Add(new Report(Guid.NewGuid(), viewer.Id(), input.Subject, input.Reason, DateTime.UtcNow));
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireRateLimiting("auth");
        var admin = api.MapGroup("/admin").RequireAuthorization(policy => policy.RequireRole("Admin"));
        admin.MapGet("/live", async (IHttpClientFactory factory, CancellationToken ct) =>
            Results.Content(await factory.CreateClient("game").GetStringAsync("/internal/live", ct), "application/json"));
        admin.MapGet("/summary", async (Database db) => new
        {
            Completed = await db.Matches.CountAsync(),
            Reports = await db.Reports.OrderByDescending(x => x.Created).Take(30).ToListAsync(),
            Accounts = await db.Users.OrderByDescending(x => x.Created).Take(100)
                .Select(x => new { x.Id, x.Username, x.Suspended, x.Role }).ToListAsync()
        });
        admin.MapPut("/accounts/{id:guid}", async (Guid id, Moderation action, Database db, ClaimsPrincipal viewer) =>
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            var target = await db.Users.SingleOrDefaultAsync(u => u.Id == id && u.Role != "Admin");
            if (target == null) return Results.NotFound();
            target.Suspended = action.Suspended;
            if (action.Suspended) await db.RefreshTokens.Where(s => s.UserId == id).ExecuteDeleteAsync();
            db.AuditLogs.Add(new Audit(Guid.NewGuid(), viewer.Id(), action.Suspended ? "suspend" : "restore", id, DateTime.UtcNow));
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Results.NoContent();
        });
    }
}
