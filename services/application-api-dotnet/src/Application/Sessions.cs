using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Strike.Domain;

namespace Strike.Application;

public record Keys(string Jwt, string Rpc)
{
    public static string Read(string name, string path)
    {
        var value = Environment.GetEnvironmentVariable(name) ?? File.ReadAllText(path).Trim();
        return value.Length >= 32 ? value : throw new InvalidOperationException($"Weak {name}");
    }
    public SymmetricSecurityKey SigningKey => new(Encoding.UTF8.GetBytes(Jwt));
}

public record Tokens(string AccessToken, string RefreshToken, Guid Id, string Username, DateTime Expires);
public static class Sessions
{
    public static string Digest(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public static (Session Session, Tokens Tokens) Issue(User user, Keys keys, Guid? family = null)
    {
        var raw = Convert.ToHexString(RandomNumberGenerator.GetBytes(48));
        var session = new Session { Digest = Digest(raw), UserId = user.Id, Family = family ?? Guid.NewGuid() };
        var expiry = DateTime.UtcNow.AddMinutes(20);
        var jwt = new JwtSecurityToken("ar-strike", "arena", [
            new Claim("sub", user.Id.ToString()), new Claim("name", user.Username),
            new Claim("role", user.Role), new Claim("sid", session.Family.ToString())
        ], DateTime.UtcNow, expiry, new SigningCredentials(keys.SigningKey, SecurityAlgorithms.HmacSha256));
        return (session, new Tokens(new JwtSecurityTokenHandler().WriteToken(jwt), raw, user.Id, user.Username, expiry));
    }

    public static Guid Id(this ClaimsPrincipal principal) => Guid.Parse(principal.FindFirstValue("sub")!);
}
