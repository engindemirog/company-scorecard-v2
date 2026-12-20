using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Karne.Application.Abstractions;
using Karne.Domain.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Karne.Infrastructure.Identity;

public sealed class JwtOptions
{
    public const string Section = "Jwt";

    public string Issuer { get; set; } = "karne";

    public string Audience { get; set; } = "karne-web";

    /// <summary>En az 32 bayt; ortama özel sır (docs/security.md). Repoda yoktur.</summary>
    public string SigningKey { get; set; } = string.Empty;

    public TimeSpan AccessLifetime { get; set; } = TimeSpan.FromMinutes(15);

    public TimeSpan RefreshLifetime { get; set; } = TimeSpan.FromDays(14);

    public SymmetricSecurityKey Key() => new(Encoding.UTF8.GetBytes(SigningKey));
}

/// <summary>Claim adları — Api bunları okur.</summary>
public static class KarneClaims
{
    public const string Tenant = "tid";
    public const string Session = "sid";
    public const string Role = "role";
}

internal sealed class JwtTokenService(IOptions<JwtOptions> options) : ITokenService
{
    private readonly JwtOptions _options = options.Value;

    public AccessToken CreateAccessToken(User user, Guid sessionId, DateTimeOffset now)
    {
        var expires = now.Add(_options.AccessLifetime);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(KarneClaims.Tenant, user.TenantId.ToString()),
                new Claim(KarneClaims.Session, sessionId.ToString()),
                new Claim(KarneClaims.Role, user.Role.ToString()),
            ]),
            SigningCredentials = new SigningCredentials(_options.Key(), SecurityAlgorithms.HmacSha256),
        });
        return new AccessToken(token, expires);
    }

    public IssuedRefreshToken CreateRefreshToken(DateTimeOffset now)
    {
        var raw = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
        return new IssuedRefreshToken(raw, HashRefreshToken(raw), now.Add(_options.RefreshLifetime));
    }

    public string HashRefreshToken(string raw) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
}
