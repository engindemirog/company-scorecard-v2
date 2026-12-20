using Karne.Application.Abstractions;
using Karne.Domain.Common;
using Karne.Domain.Identity;

namespace Karne.Application.Identity;

/// <summary>Açılan ya da yenilenen oturum: erişim token'ı + yeni yenileme hakkı.</summary>
public sealed record SessionResult(AccessToken Access, IssuedRefreshToken Refresh);

public static class IdentityErrors
{
    /// <summary>Yanlış parola ve kayıtlı olmayan e-posta için aynı yanıt (spec 0001, R-2).</summary>
    public static readonly DomainError InvalidCredentials =
        new(ErrorKind.Unauthorized, "auth.invalid_credentials", "E-posta veya parola hatalı.");
}

/// <summary>Oturum açma ve döndürme ortak adımı.</summary>
internal static class SessionIssuer
{
    public static SessionResult Issue(User user, Guid sessionId, ICredentialStore store, ITokenService tokens, DateTimeOffset now)
    {
        var refresh = tokens.CreateRefreshToken(now);
        store.Add(new RefreshToken(Guid.CreateVersion7(), user.TenantId, user.Id, sessionId, refresh.Hash, now, refresh.ExpiresAt));
        return new SessionResult(tokens.CreateAccessToken(user, sessionId, now), refresh);
    }
}
