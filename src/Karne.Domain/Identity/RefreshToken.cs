using Karne.Domain.Common;

namespace Karne.Domain.Identity;

/// <summary>
/// Rotasyonlu yenileme hakkı. Aynı oturumun hakları bir aileyi (FamilyId) paylaşır; yalnız hash saklanır.
/// Kullanılmış bir hak yeniden sunulursa aile iptal edilir (spec 0001, R-4).
/// </summary>
public sealed class RefreshToken : ITenantOwned
{
    public static readonly DomainError Invalid = new(ErrorKind.Unauthorized, "session.invalid", "Oturumunuzun süresi doldu.");
    public static readonly DomainError Reused = new(ErrorKind.Unauthorized, "session.reused", "Oturumunuzun süresi doldu.");

    private RefreshToken()
    {
        TokenHash = string.Empty;
    }

    public RefreshToken(Guid id, Guid tenantId, Guid userId, Guid familyId, string tokenHash, DateTimeOffset createdAt, DateTimeOffset expiresAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);
        Id = id;
        TenantId = tenantId;
        UserId = userId;
        FamilyId = familyId;
        TokenHash = tokenHash;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public Guid UserId { get; private set; }

    public Guid FamilyId { get; private set; }

    public string TokenHash { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? UsedAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    /// <summary>
    /// Hakkı tek seferlik kullanır. Daha önce kullanılmışsa <see cref="Reused"/> döner — çağıran aileyi iptal eder.
    /// </summary>
    public Result Redeem(DateTimeOffset now)
    {
        if (UsedAt is not null)
        {
            return Result.Failure(Reused);
        }

        if (RevokedAt is not null || now >= ExpiresAt)
        {
            return Result.Failure(Invalid);
        }

        UsedAt = now;
        return Result.Success();
    }

    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;
}
