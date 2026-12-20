using Karne.Application.Abstractions;
using Karne.Domain.Identity;
using Karne.Domain.Tenancy;

namespace Karne.Application.Tests;

internal sealed class FakeHasher : IPasswordHasher
{
    public List<string> VerifiedHashes { get; } = [];

    public string DummyHash => "dummy-hash";

    public string Hash(string password) => "h:" + password;

    public bool Verify(string hash, string password)
    {
        VerifiedHashes.Add(hash);
        return hash == "h:" + password;
    }
}

internal sealed class FakeTokens : ITokenService
{
    private int _n;

    public AccessToken CreateAccessToken(User user, Guid sessionId, DateTimeOffset now) => new($"access-{user.Id}-{sessionId}", now.AddMinutes(15));

    public IssuedRefreshToken CreateRefreshToken(DateTimeOffset now)
    {
        var raw = $"refresh-{++_n}";
        return new IssuedRefreshToken(raw, HashRefreshToken(raw), now.AddDays(14));
    }

    public string HashRefreshToken(string raw) => "rh:" + raw;
}

internal sealed class FakeCredentialStore : ICredentialStore
{
    public List<User> Users { get; } = [];

    public List<RefreshToken> Tokens { get; } = [];

    public int Saves { get; private set; }

    public Task<User?> FindUserByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        Task.FromResult(Users.SingleOrDefault(u => u.Email == normalizedEmail));

    public Task<User?> FindUserByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Users.SingleOrDefault(u => u.Id == userId));

    public Task<RefreshToken?> FindRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken) =>
        Task.FromResult(Tokens.SingleOrDefault(t => t.TokenHash == tokenHash));

    private readonly HashSet<Guid> _redeemed = [];

    /// <summary>Yarışı kaybetmiş gibi davran: başka bir istek hakkı az önce tüketti.</summary>
    public bool LoseNextRedeemRace { get; set; }

    public Task<bool> TryRedeemAsync(Guid tokenId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (LoseNextRedeemRace)
        {
            LoseNextRedeemRace = false;
            _redeemed.Add(tokenId);
            return Task.FromResult(false);
        }

        return Task.FromResult(_redeemed.Add(tokenId));
    }

    public Task RevokeSessionAsync(Guid familyId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        foreach (var t in Tokens.Where(t => t.FamilyId == familyId))
        {
            t.Revoke(now);
        }

        return Task.CompletedTask;
    }

    public Task<bool> IsSessionActiveAsync(Guid familyId, CancellationToken cancellationToken) =>
        Task.FromResult(Tokens.Any(t => t.FamilyId == familyId) && !Tokens.Any(t => t.FamilyId == familyId && t.RevokedAt is not null));

    public void Add(RefreshToken token) => Tokens.Add(token);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        Saves++;
        return Task.CompletedTask;
    }
}

internal sealed class FakeCurrentUser : ICurrentUser
{
    public bool IsAuthenticated { get; init; }

    public Guid UserId { get; init; }

    public Guid TenantId { get; init; }

    public Role Role { get; init; }
}

internal sealed class FakeTenantReader : ITenantReader
{
    public List<Organization> Organizations { get; } = [];

    public Task<Organization?> FindOrganizationAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Organizations.SingleOrDefault(o => o.Id == id));

    public Task<User?> FindUserAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult<User?>(null);
}
