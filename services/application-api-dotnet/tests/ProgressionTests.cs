using Microsoft.EntityFrameworkCore;
using Npgsql;
using Strike.Application;
using Strike.Domain;
using Strike.Infrastructure;
using Strike.Wire;
using Xunit;

public class ProgressionTests
{
    [Theory]
    [InlineData("RED", 2, 1, true)]
    [InlineData("RED", 1, 1, false)]
    [InlineData("BLUE", 4, 1, false)]
    public void Winner(string team, int red, int blue, bool expected)
    {
        Assert.Equal(expected, Progression.Won(team, red, blue));
        Assert.Equal(expected ? 75 : 25, Progression.Award(expected, 5));
    }

    [Fact]
    public async Task DuplicateSubmissionsCommitOnce()
    {
        var connection = new NpgsqlConnectionStringBuilder
        {
            Host = Environment.GetEnvironmentVariable("DB_HOST") ?? "localhost",
            Port = int.Parse(Environment.GetEnvironmentVariable("DB_PORT") ?? "5432"),
            Username = "strike", Database = "strike", Password = Environment.GetEnvironmentVariable("DB_PASSWORD")
        };
        var options = new DbContextOptionsBuilder<Database>().UseNpgsql(connection.ConnectionString).Options;
        await using var db = new Database(options);
        await db.Database.MigrateAsync();
        var a = new User { Username = Guid.NewGuid().ToString("N") };
        var b = new User { Username = Guid.NewGuid().ToString("N") };
        db.AddRange(a,b);
        await db.SaveChangesAsync();
        var id = Guid.NewGuid();
        var result = new Result { MatchId = id.ToString(), Red = 1, Mvp = a.Id.ToString() };
        result.Players.Add(new Participant { Id = a.Id.ToString(), Team = "RED", Tags = 4, Attempts = 4, Eliminations = 1 });
        result.Players.Add(new Participant { Id = b.Id.ToString(), Team = "BLUE" });
        async Task<bool> Submit()
        {
            await using var service = new Database(options);
            return await ResultService.Record(service, result, default);
        }
        try
        {
            Assert.Single(await Task.WhenAll(Submit(), Submit()), x => x);
            db.ChangeTracker.Clear();
            var stats = await db.PlayerStatistics.SingleAsync(x => x.UserId == a.Id);
            Assert.Equal(1, stats.Games);
            Assert.Equal(74, stats.Xp);
            Assert.Equal(2, await db.PlayerAchievements.CountAsync(x => x.UserId == a.Id));
        }
        finally
        {
            await db.Matches.Where(g => g.Id == id).ExecuteDeleteAsync();
            await db.Users.Where(u => u.Id == a.Id || u.Id == b.Id).ExecuteDeleteAsync();
        }
    }
}
