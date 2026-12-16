using Microsoft.EntityFrameworkCore;
using Net.Codecrete.QrCodeGenerator;
using Strike.Application;
using Strike.Domain;
using Strike.Infrastructure;
using System.Security.Claims;

namespace Strike.Api;

public record Invitation(string Code);

public static class Social
{
    static async Task<HashSet<Guid>?> Online(IHttpClientFactory factory, Guid[] ids, CancellationToken ct)
    {
        if (ids.Length == 0) return [];
        try
        {
            using var response = await factory.CreateClient("game").PostAsJsonAsync("/internal/presence", ids, ct);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<HashSet<Guid>>(ct);
        }
        catch (HttpRequestException) { return null; }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return null; }
    }

    public static void MapSocial(this RouteGroupBuilder api)
    {
        api.MapPost("/invitations", (Invitation input) =>
        {
            if (input.Code is not { Length: 8 } || input.Code.Any(c => !"ABCDEFGHIJKLMNOPQRSTUVWXYZ234567".Contains(c)))
                return Results.BadRequest();
            var qr = QrCode.EncodeText("arstrike://join/" + input.Code, QrCode.Ecc.Medium);
            var row = Enumerable.Range(0, qr.Size);
            return Results.Ok(row.Select(y => new string(row.Select(x => qr.GetModule(x, y) ? '1' : '0').ToArray())).ToArray());
        }).RequireRateLimiting("social");

        api.MapPost("/friends/{id:guid}", async (Database db, Guid id, ClaimsPrincipal viewer, CancellationToken ct) =>
        {
            var me = viewer.Id();
            if (id == me) return Results.BadRequest();
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            // Serialize crossing invitations and bound fan-out. Both users must still exist.
            var users = await db.Users.FromSqlInterpolated(
                $"""SELECT * FROM "Users" WHERE "Id" IN ({id},{me}) AND NOT "Suspended" ORDER BY "Id" FOR UPDATE""")
                .ToListAsync(ct);
            if (users.Count != 2) return Results.NotFound();
            var pair = db.Friends.Where(f => (f.Sender == id && f.Recipient == me) || (f.Sender == me && f.Recipient == id));
            if (await pair.AnyAsync(ct))
                await pair.Where(f => f.Recipient == me).ExecuteUpdateAsync(x => x.SetProperty(f => f.Accepted, true), ct);
            else
            {
                foreach (var user in users)
                    if (await db.Friends.CountAsync(f => f.Sender == user.Id || f.Recipient == user.Id, ct) >= 100)
                        return Results.Conflict();
                db.Friends.Add(new Friendship(me, id, false));
                await db.SaveChangesAsync(ct);
            }
            await tx.CommitAsync(ct);
            return Results.NoContent();
        }).RequireRateLimiting("social");
        api.MapDelete("/friends/{id:guid}", async (Database db, Guid id, ClaimsPrincipal viewer, CancellationToken ct) =>
        {
            var me = viewer.Id();
            await db.Friends.Where(f => (f.Sender == id && f.Recipient == me) || (f.Sender == me && f.Recipient == id))
                .ExecuteDeleteAsync(ct);
            return Results.NoContent();
        });
        api.MapGet("/friends", async (Database db, ClaimsPrincipal viewer, IHttpClientFactory factory, CancellationToken ct) =>
        {
            var me = viewer.Id();
            var rows = await (from f in db.Friends
                join u in db.Users on (f.Sender == me ? f.Recipient : f.Sender) equals u.Id
                where (f.Sender == me || f.Recipient == me) && !u.Suspended
                orderby u.Username
                select new { u.Id, u.Username, Pending = !f.Accepted, Incoming = !f.Accepted && f.Recipient == me })
                .Take(100).ToArrayAsync(ct);
            var online = await Online(factory, rows.Where(x => !x.Pending).Select(x => x.Id).ToArray(), ct);
            return rows.Select(x => new { x.Id, x.Username, x.Pending, x.Incoming, Online = online?.Contains(x.Id) });
        });
        api.MapGet("/players/me", async (Database db, ClaimsPrincipal viewer, IHttpClientFactory factory, CancellationToken ct) =>
        {
            var me = viewer.Id();
            var today = DateTime.UtcNow.Date;
            var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
            var matches = from p in db.MatchParticipants join g in db.Matches on p.GameId equals g.Id
                          where p.UserId == me select new { g.Completed, p.Xp };
            var friends = await db.Friends.Where(f => (f.Sender == me || f.Recipient == me) && f.Accepted)
                .Select(f => f.Sender == me ? f.Recipient : f.Sender).Take(100).ToArrayAsync(ct);
            var connected = (await Online(factory, friends, ct))?.Count;
            var data = await db.Users.Where(u => u.Id == me).Select(u => new
            {
                u.Id, u.Username, u.Role, u.Profile, u.Stats, Level = 1 + u.Stats.Xp / 250,
                Accuracy = u.Stats.Attempts == 0 ? 0 : (double)u.Stats.Tags / u.Stats.Attempts,
                Today = matches.Count(x => x.Completed >= today), Week = matches.Count(x => x.Completed >= monday),
                LastXp = matches.OrderByDescending(x => x.Completed).Select(x => (int?)x.Xp).FirstOrDefault(),
                Awards = db.PlayerAchievements.Count(x => x.UserId == me)
            }).SingleAsync(ct);
            return new { data.Id, data.Username, data.Role, data.Profile, data.Stats, data.Level, data.Accuracy,
                data.Today, data.Week, data.Awards, Last = data.LastXp.HasValue ? $"+{data.LastXp} XP" : "No games", OnlineFriends = connected };
        });
    }
}
