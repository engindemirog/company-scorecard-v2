using Karne.Application.Abstractions;
using Karne.Domain.Common;
using Karne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Karne.Architecture.Tests;

/// <summary>
/// Kiracıya ait her entity'nin kiracı filtresi vardır — yeni entity'de filtrenin unutulması sessiz sızıntıdır
/// (docs/architecture.md; review 1 I-1). Model bağlantı açılmadan kurulur.
/// </summary>
public class TenantFilterModelTests
{
    [Fact]
    public void EveryTenantOwnedEntity_HasAQueryFilter()
    {
        using var db = new KarneDbContext(
            new DbContextOptionsBuilder<KarneDbContext>().UseNpgsql("Host=model-only").Options, new TenantContext());

        var entities = db.Model.GetEntityTypes().Where(e => typeof(ITenantOwned).IsAssignableFrom(e.ClrType)).ToList();

        entities.ShouldNotBeEmpty();
        entities.Where(e => e.GetDeclaredQueryFilters().Count == 0).Select(e => e.ClrType.Name).ShouldBeEmpty();
    }
}
