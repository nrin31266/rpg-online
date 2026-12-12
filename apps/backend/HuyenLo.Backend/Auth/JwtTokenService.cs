using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace HuyenLo.Backend.Auth;

public sealed class JwtTokenService
{
    private readonly byte[] keyBytes;
    private readonly SigningCredentials credentials;
    private readonly int accessTokenMinutes;

    public JwtTokenService(IConfiguration config)
    {
        string secret = config["HuyenLo:JwtSecret"] ?? "dev-only-jwt-secret-change-me-minimum-32-chars";
        if (secret.Length < 32)
            secret = secret.PadRight(32, '_');
        keyBytes = Encoding.UTF8.GetBytes(secret);
        credentials = new SigningCredentials(new SymmetricSecurityKey(keyBytes), SecurityAlgorithms.HmacSha256);
        accessTokenMinutes = Math.Clamp(config.GetValue("HuyenLo:AccessTokenMinutes", 15), 5, 120);
    }

    public SymmetricSecurityKey SigningKey => new(keyBytes);

    public (string AccessToken, DateTimeOffset ExpiresAtUtc) IssueAccessToken(long accountId, string username)
    {
        var now = DateTimeOffset.UtcNow;
        var expires = now.AddMinutes(accessTokenMinutes);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, accountId.ToString()),
            new Claim(ClaimTypes.NameIdentifier, accountId.ToString()),
            new Claim(JwtRegisteredClaimNames.UniqueName, username),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };
        var token = new JwtSecurityToken(
            issuer: "HuyenLo.Backend",
            audience: "HuyenLo.Client",
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: credentials);
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    public static (string RawToken, string HashHex) IssueRefreshToken()
    {
        string raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        return (raw, HashToken(raw));
    }

    public static string HashToken(string raw)
    {
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes);
    }
}
