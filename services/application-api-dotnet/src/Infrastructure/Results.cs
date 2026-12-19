using System.Security.Cryptography;
using System.Text;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using Strike.Application;
using Strike.Domain;
using Strike.Wire;

namespace Strike.Infrastructure;

public sealed class ResultService(Database db, Keys keys) : Wire.Results.ResultsBase
{
    public override async Task<Receipt> Complete(Result input, ServerCallContext context)
    {
        var token = context.RequestHeaders.GetValue("x-arena-key") ?? "";
        if (context.GetHttpContext().Connection.LocalPort != 5010 ||
            !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(keys.Rpc), Encoding.UTF8.GetBytes(token)))
            throw new RpcException(new Status(StatusCode.Unauthenticated, "Internal service only"));
        return new Receipt { Recorded = await Record(db, input, context.CancellationToken) };
    }

    public static async Task<bool> Record(Database db, Result input, CancellationToken ct)
    {
        var mode = input.Mode switch { "" or "TDM" => 1, "MEDIC" => 2, "ENERGY" => 3,
            "SND" => 4, "FFA" => 5, "GUN" => 6, _ => 0 };
        bool solo = mode is 5 or 6;
        if (mode == 0 || !Guid.TryParse(input.MatchId, out var id) || !Guid.TryParse(input.Mvp, out var mvp) ||
            input.Red is < 0 or > 100 || input.Blue is < 0 or > 100 ||
            input.Players.Count is < 2 or > 16 || !input.Players.Any(p => p.Id == input.Mvp) ||
            (solo ? input.Red != 0 || input.Blue != 0 || input.Players.Any(p => p.Team != "SOLO") :
                !input.Players.Any(p => p.Team == "BLUE") || !input.Players.Any(p => p.Team == "RED") ||
                input.Players.Any(p => p.Team is not ("RED" or "BLUE"))) ||
            input.Players.Any(p => !Guid.TryParseExact(p.Id, "D", out _) ||
                p.Tags < 0 || p.Attempts < p.Tags || p.Attempts > 10000 || p.Eliminations < 0 || p.Eliminations > p.Tags) ||
            input.Players.Select(p => Guid.Parse(p.Id)).Distinct().Count() != input.Players.Count)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid result"));

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var added = await db.Database.ExecuteSqlInterpolatedAsync(
            $"""INSERT INTO "Matches" ("Id","ModeId","SeasonId","Completed") VALUES ({id},{mode},1,now()) ON CONFLICT ("Id") DO NOTHING""", ct);
        if (added == 0) return false;

        // Consistent lock ordering prevents simultaneous results taking opposite locks.
        // A tied solo lead is a draw, even if one player earned MVP on tags.
        Guid? winner = null;
        if (solo)
        {
            int high = input.Players.Max(p => p.Eliminations);
            var leaders = input.Players.Where(p => p.Eliminations == high).ToArray();
            if (leaders.Length == 1) winner = Guid.Parse(leaders[0].Id);
        }
        Guid? best = null, soloWinner = null;
        foreach (var p in input.Players.OrderBy(p => p.Id, StringComparer.Ordinal))
        {
            var uid = Guid.Parse(p.Id);
            bool won = solo ? winner == uid : Progression.Won(p.Team, input.Red, input.Blue);
            int xp = Progression.Award(won, p.Tags);
            int updated = await db.PlayerStatistics.Where(x => x.UserId == uid).ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Xp, x => x.Xp + xp)
                .SetProperty(x => x.Games, x => x.Games + 1)
                .SetProperty(x => x.Wins, x => x.Wins + (won ? 1 : 0))
                .SetProperty(x => x.Tags, x => x.Tags + p.Tags)
                .SetProperty(x => x.Attempts, x => x.Attempts + p.Attempts)
                .SetProperty(x => x.Eliminations, x => x.Eliminations + p.Eliminations), ct);
            if (updated == 0) continue; // Account deleted since the match began.
            if (uid == mvp) best = mvp;
            if (winner == uid) soloWinner = uid;
            db.MatchParticipants.Add(new Entry(id, uid, p.Team, p.Tags, p.Attempts, p.Eliminations, xp));
            for (int a = 1; a <= (won ? 2 : 1); a++)
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"""INSERT INTO "PlayerAchievements" ("UserId","AchievementId") VALUES ({uid},{a}) ON CONFLICT DO NOTHING""", ct);
        }
        db.MatchResults.Add(new Outcome(id, input.Red, input.Blue, best, soloWinner));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }
}
