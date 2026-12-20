using Karne.Domain.Identity;
using Karne.Domain.Tenancy;

namespace Karne.Application.Abstractions;

public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string hash, string password);

    /// <summary>Kayıtlı olmayan e-postada da doğrulama süresi harcanması için sabit bir hash (spec 0001, R-2).</summary>
    string DummyHash { get; }
}

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);

public sealed record IssuedRefreshToken(string Raw, string Hash, DateTimeOffset ExpiresAt);

public interface ITokenService
{
    AccessToken CreateAccessToken(User user, Guid sessionId, DateTimeOffset now);

    IssuedRefreshToken CreateRefreshToken(DateTimeOffset now);

    string HashRefreshToken(string raw);
}

/// <summary>
/// Kiracı bağlamı olmadan kimlik araması: giriş, yenileme, oturum geçerliliği.
/// Kiracı filtresini kapatmaya izinli tek yer (docs/architecture.md, kural 5).
/// </summary>
public interface ICredentialStore
{
    Task<User?> FindUserByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);

    Task<User?> FindUserByIdAsync(Guid userId, CancellationToken cancellationToken);

    Task<RefreshToken?> FindRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>
    /// Hakkı veritabanında atomik olarak tüketir (yalnız kullanılmamış ve iptal edilmemişse). Eşzamanlı iki istekten
    /// yalnız biri true alır; false alan yeniden kullanımdır (spec 0001, R-4; review 1 M-1).
    /// </summary>
    Task<bool> TryRedeemAsync(Guid tokenId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Oturumun (ailenin) tüm haklarını tek sorguda iptal eder.</summary>
    Task RevokeSessionAsync(Guid familyId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>
    /// Oturum açık mı: ailede en az bir hak var ve hiçbiri iptal edilmemiş. İptal aile düzeyindedir; böylece yarışta
    /// iptalden sonra eklenen hak da ölü doğar.
    /// </summary>
    Task<bool> IsSessionActiveAsync(Guid familyId, CancellationToken cancellationToken);

    void Add(RefreshToken token);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

/// <summary>Kiracı filtreli okuma: yalnız geçerli kiracının kaydı görünür.</summary>
public interface ITenantReader
{
    Task<Organization?> FindOrganizationAsync(Guid id, CancellationToken cancellationToken);

    Task<User?> FindUserAsync(Guid id, CancellationToken cancellationToken);
}
