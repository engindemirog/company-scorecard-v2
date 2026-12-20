using Karne.Application.Abstractions;
using Karne.Domain.Identity;
using Karne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Karne.Infrastructure.Identity;

/// <summary>
/// Kiracı bağlamından önce çalışan kimlik sorguları (giriş, yenileme, oturum geçerliliği).
/// `IgnoreQueryFilters` kullanmaya izinli tek dosya — docs/architecture.md kural 5, plan 0001 Risk 1;
/// mimari testi (RequestTests.IgnoreQueryFilters_IsUsedOnlyInAllowedFiles) bunu doğrular.
/// </summary>
internal sealed class CredentialStore(KarneDbContext db) : ICredentialStore
{
    public Task<User?> FindUserByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        db.Users.IgnoreQueryFilters().SingleOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

    public Task<User?> FindUserByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        db.Users.IgnoreQueryFilters().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);

    public Task<RefreshToken?> FindRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken) =>
        db.RefreshTokens.IgnoreQueryFilters().SingleOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

    public async Task<IReadOnlyList<RefreshToken>> GetSessionAsync(Guid familyId, CancellationToken cancellationToken) =>
        await db.RefreshTokens.IgnoreQueryFilters().Where(t => t.FamilyId == familyId).ToListAsync(cancellationToken).ConfigureAwait(false);

    public Task<bool> IsSessionActiveAsync(Guid familyId, CancellationToken cancellationToken) =>
        db.RefreshTokens.IgnoreQueryFilters().AnyAsync(t => t.FamilyId == familyId && t.RevokedAt == null, cancellationToken);

    public void Add(RefreshToken token) => db.RefreshTokens.Add(token);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
