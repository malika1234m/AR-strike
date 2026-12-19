using Microsoft.EntityFrameworkCore;
using Strike.Domain;

namespace Strike.Infrastructure;

public class Database(DbContextOptions<Database> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Profile> PlayerProfiles => Set<Profile>();
    public DbSet<Stats> PlayerStatistics => Set<Stats>();
    public DbSet<Session> RefreshTokens => Set<Session>();
    public DbSet<Game> Matches => Set<Game>();
    public DbSet<Entry> MatchParticipants => Set<Entry>();
    public DbSet<Outcome> MatchResults => Set<Outcome>();
    public DbSet<Mode> GameModes => Set<Mode>();
    public DbSet<Season> Seasons => Set<Season>();
    public DbSet<Achievement> Achievements => Set<Achievement>();
    public DbSet<Unlock> PlayerAchievements => Set<Unlock>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<Audit> AuditLogs => Set<Audit>();
    public DbSet<Friendship> Friends => Set<Friendship>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(x => x.Username).IsUnique();
        b.Entity<Profile>().HasKey(x => x.UserId);
        b.Entity<Stats>().HasKey(x => x.UserId);
        b.Entity<User>().HasOne(x => x.Profile).WithOne().HasForeignKey<Profile>(x => x.UserId);
        b.Entity<User>().HasOne(x => x.Stats).WithOne().HasForeignKey<Stats>(x => x.UserId);
        b.Entity<Stats>().HasIndex(x => x.Xp);
        b.Entity<Session>().HasKey(x => x.Digest);
        b.Entity<Session>().HasIndex(x => x.Family);
        b.Entity<Session>().HasIndex(x => x.Expires);
        b.Entity<Session>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
        b.Entity<Game>().HasIndex(x => x.Completed);
        b.Entity<Game>().HasOne<Mode>().WithMany().HasForeignKey(x => x.ModeId);
        b.Entity<Game>().HasOne<Season>().WithMany().HasForeignKey(x => x.SeasonId);
        b.Entity<Outcome>().HasKey(x => x.GameId);
        b.Entity<Outcome>().HasOne<Game>().WithOne().HasForeignKey<Outcome>(x => x.GameId);
        b.Entity<Outcome>().HasOne<User>().WithMany().HasForeignKey(x => x.Mvp).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Outcome>().HasOne<User>().WithMany().HasForeignKey(x => x.SoloWinner).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Entry>().HasKey(x => new { x.GameId, x.UserId });
        b.Entity<Entry>().HasOne<Game>().WithMany().HasForeignKey(x => x.GameId);
        b.Entity<Entry>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
        b.Entity<Unlock>().HasKey(x => new { x.UserId, x.AchievementId });
        b.Entity<Unlock>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
        b.Entity<Unlock>().HasOne<Achievement>().WithMany().HasForeignKey(x => x.AchievementId);
        b.Entity<Report>().HasOne<User>().WithMany().HasForeignKey(x => x.Author);
        b.Entity<Report>().HasOne<User>().WithMany().HasForeignKey(x => x.Subject);
        b.Entity<Report>().HasIndex(x => x.Created);
        b.Entity<Friendship>().HasKey(x => new { x.Sender, x.Recipient });
        b.Entity<Friendship>().HasOne<User>().WithMany().HasForeignKey(x => x.Sender);
        b.Entity<Friendship>().HasOne<User>().WithMany().HasForeignKey(x => x.Recipient);
        b.Entity<Audit>().HasIndex(x => x.Created);
        b.Entity<Mode>().HasData(new Mode(1, "Team Deathmatch"), new Mode(2, "Medic"), new Mode(3, "Energy Hunt"),
            new Mode(4, "Search and Destroy"), new Mode(5, "Free-for-All"), new Mode(6, "Gun Game"));
        b.Entity<Season>().HasData(new Season(1, "Launch", DateTime.UnixEpoch));
        b.Entity<Achievement>().HasData(new Achievement(1, "First match"), new Achievement(2, "First victory"));
    }
}
