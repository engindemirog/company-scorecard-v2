using Karne.Domain.Identity;

namespace Karne.Application.Abstractions;

/// <summary>İsteği yapan kullanıcı; Api katmanı kimlik bilgisinden (claim) doldurur, istek gövdesinden asla.</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    Guid UserId { get; }

    Guid TenantId { get; }

    Role Role { get; }
}

/// <summary>Kiracı bağlamı. Boşken kiracı filtresi hiçbir satır döndürmez.</summary>
public interface ITenantContext
{
    Guid? TenantId { get; }

    void Bind(Guid tenantId);
}

/// <summary>Varsayılan kiracı bağlamı (istek başına bir örnek).</summary>
public sealed class TenantContext : ITenantContext
{
    public Guid? TenantId { get; private set; }

    public void Bind(Guid tenantId)
    {
        if (TenantId is { } current && current != tenantId)
        {
            throw new InvalidOperationException("Kiracı bağlamı bir istekte değiştirilemez.");
        }

        TenantId = tenantId;
    }
}
