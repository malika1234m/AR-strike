using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Strike.Application;
using Strike.Domain;
using Strike.Infrastructure;
using System.Text.RegularExpressions;
using System.Threading.RateLimiting;

namespace Strike.Api;

public record Credentials(string Username, string Password);
public record Refresh(string RefreshToken);

public static class Auth
{
    public static Task<User?> LockUser(Database db, Guid id) => db.Users.FromSqlInterpolated(
        $"""SELECT * FROM "Users" WHERE "Id" = {id} FOR UPDATE""").SingleOrDefaultAsync();

    public static void AddSecurity(this IServiceCollection services)
    {
        var keys = new Keys(Keys.Read("JWT_KEY", "/auth/jwt"), Keys.Read("RPC_KEY", "/auth/rpc"));
        services.AddSingleton(keys);
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
        {
            o.MapInboundClaims = false;
            o.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = "ar-strike", ValidAudience = "arena", RoleClaimType = "role",
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256], IssuerSigningKey = keys.SigningKey,
                ValidateIssuerSigningKey = true, ClockSkew = TimeSpan.FromSeconds(5)
            };
            o.Events = new JwtBearerEvents
            {
                OnTokenValidated = async ctx =>
                {
                    var db = ctx.HttpContext.RequestServices.GetRequiredService<Database>();
                    var uid = ctx.Principal!.Id();
                    var family = Guid.Parse(ctx.Principal!.FindFirst("sid")!.Value);
                    var role = ctx.Principal!.FindFirst("role")!.Value;
                    if (!await db.Users.AnyAsync(u => u.Id == uid && !u.Suspended && u.Role == role &&
                        db.RefreshTokens.Any(s => s.Family == family && s.UserId == u.Id && !s.Used && s.Expires > DateTime.UtcNow),
                        ctx.HttpContext.RequestAborted))
                        ctx.Fail("Inactive session");
                }
            };
        });
        services.AddAuthorization();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = 429;
            options.AddPolicy("social", http => RateLimitPartition.GetFixedWindowLimiter(
                http.User.FindFirst("sub")?.Value ?? "anonymous",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
            options.AddPolicy("auth", http => RateLimitPartition.GetFixedWindowLimiter(
                Environment.GetEnvironmentVariable("TRUST_EDGE") == "true" &&
                System.Net.IPAddress.TryParse(http.Request.Headers["X-Real-IP"],out var address)
                    ? address.ToString() : http.Connection.RemoteIpAddress?.ToString() ?? "local",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = int.TryParse(Environment.GetEnvironmentVariable("AUTH_PER_MINUTE"), out var n) ? Math.Clamp(n, 1, 2000) : 45, Window = TimeSpan.FromMinutes(1) }));
        });
    }

    public static void MapAuth(this WebApplication app)
    {
        app.MapGet("/api/v1/session", () => Results.NoContent()).RequireAuthorization();
        var auth = app.MapGroup("/api/v1/auth").RequireRateLimiting("auth");
        auth.MapPost("/guest", (Database db, Keys keys) =>
        {
            var user = new User { Username = "guest_" + Guid.NewGuid().ToString("N")[..10] };
            db.Users.Add(user);
            return Issue(db, keys, user);
        });
        auth.MapPost("/register", async (Credentials input, Database db, Keys keys, IPasswordHasher<User> hasher) =>
        {
            if (!Regex.IsMatch(input.Username ?? "", @"\A[a-zA-Z0-9_]{3,20}\z") ||
                input.Username!.StartsWith("guest_", StringComparison.OrdinalIgnoreCase) ||
                input.Password is not { Length: >= 12 and <= 128 })
                return Results.Problem("Use 3–20 letters, digits or underscores and a 12–128 character password.", statusCode: 400);
            var user = new User { Username = input.Username.ToLowerInvariant() };
            user.PasswordHash = hasher.HashPassword(user, input.Password);
            db.Users.Add(user);
            try { return await Issue(db, keys, user); }
            catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: "23505" })
            { return Results.Conflict(); }
        });
        auth.MapPost("/login", async (Credentials input, Database db, Keys keys, IPasswordHasher<User> hasher) =>
        {
            var name = input.Username?.ToLowerInvariant();
            var user = await db.Users.SingleOrDefaultAsync(u => u.Username == name);
            if (user?.PasswordHash == null || user.Suspended || input.Password is not { Length: >= 1 and <= 128 } ||
                hasher.VerifyHashedPassword(user, user.PasswordHash, input.Password) == PasswordVerificationResult.Failed)
                return Results.Unauthorized();
            return await Issue(db, keys, user);
        });
        auth.MapPost("/refresh", async (Refresh input, Database db, Keys keys) =>
        {
            if (input.RefreshToken is not { Length: 96 }) return Results.Unauthorized();
            var digest = Sessions.Digest(input.RefreshToken);
            await using var tx = await db.Database.BeginTransactionAsync();
            var uid = await db.RefreshTokens.Where(t => t.Digest == digest).Select(t => (Guid?)t.UserId).SingleOrDefaultAsync();
            if (uid == null || await LockUser(db,uid.Value) is not { Suspended: false } user) return Results.Unauthorized();
            var session = await db.RefreshTokens.FromSqlInterpolated(
                $"""SELECT * FROM "RefreshTokens" WHERE "Digest" = {digest} FOR UPDATE""").SingleOrDefaultAsync();
            if (session == null || session.Expires <= DateTime.UtcNow) return Results.Unauthorized();
            if (session.Used)
            {
                await db.RefreshTokens.Where(x => x.Family == session.Family).ExecuteDeleteAsync();
                await tx.CommitAsync();
                return Results.Unauthorized();
            }

            session.Used = true;
            var result = await Issue(db, keys, user, session.Family);
            await tx.CommitAsync();
            return result;
        });
        auth.MapPost("/logout", async (HttpContext ctx, Database db) =>
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            await LockUser(db,ctx.User.Id());
            var family = Guid.Parse(ctx.User.FindFirst("sid")!.Value);
            await db.RefreshTokens.Where(t => t.Family == family).ExecuteDeleteAsync();
            await tx.CommitAsync();
            return Results.NoContent();
        }).RequireAuthorization();
    }

    static async Task<IResult> Issue(Database db, Keys keys, User user, Guid? family = null)
    {
        var (session, tokens) = Sessions.Issue(user, keys, family);
        db.RefreshTokens.Add(session);
        await db.SaveChangesAsync();
        return Results.Ok(tokens);
    }
}
