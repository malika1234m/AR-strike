namespace Strike.Domain;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Username { get; set; }
    public string? PasswordHash { get; set; }
    public string Role { get; set; } = "Player";
    public bool Suspended { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public Profile Profile { get; set; } = new();
    public Stats Stats { get; set; } = new();
}

public class Profile
{
    public Guid UserId { get; set; }
    public string Avatar { get; set; } = "orbit";
    public bool Haptics { get; set; } = true;
}

public class Stats
{
    public Guid UserId { get; set; }
    public int Xp { get; set; }
    public int Games { get; set; }
    public int Wins { get; set; }
    public int Tags { get; set; }
    public int Attempts { get; set; }
    public int Eliminations { get; set; }
}

public class Session
{
    public required string Digest { get; set; }
    public Guid Family { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public DateTime Expires { get; set; } = DateTime.UtcNow.AddDays(14);
    public bool Used { get; set; }
}

public record Mode(int Id, string Name);
public record Season(int Id, string Name, DateTime Starts);
public record Achievement(int Id, string Name);
public record Unlock(Guid UserId, int AchievementId);
public record Game(Guid Id, int ModeId, int SeasonId, DateTime Completed);
public record Outcome(Guid GameId, int Red, int Blue, Guid? Mvp, Guid? SoloWinner = null);
public record Entry(Guid GameId, Guid UserId, string Team, int Tags, int Attempts, int Eliminations, int Xp);
public record Report(Guid Id, Guid Author, Guid Subject, string Reason, DateTime Created);
public record Audit(Guid Id, Guid Actor, string Action, Guid Subject, DateTime Created);
public record Friendship(Guid Sender, Guid Recipient, bool Accepted);
