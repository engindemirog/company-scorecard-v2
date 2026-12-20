using Karne.Application.Abstractions;
using Karne.Domain.Identity;
using Karne.Domain.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace Karne.Infrastructure.Persistence;

/// <summary>Kiracı filtreli okuma.</summary>
internal sealed class TenantReader(KarneDbContext db) : ITenantReader
{
    public Task<Organization?> FindOrganizationAsync(Guid id, CancellationToken cancellationToken) =>
        db.Organizations.AsNoTracking().SingleOrDefaultAsync(o => o.Id == id, cancellationToken);

    public Task<User?> FindUserAsync(Guid id, CancellationToken cancellationToken) =>
        db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, cancellationToken);
}
