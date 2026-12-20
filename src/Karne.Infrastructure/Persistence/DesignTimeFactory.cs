using Karne.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Karne.Infrastructure.Persistence;

/// <summary>Yalnızca `dotnet ef migrations` için; bağlantı açılmaz.</summary>
internal sealed class DesignTimeFactory : IDesignTimeDbContextFactory<KarneDbContext>
{
    public KarneDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<KarneDbContext>().UseNpgsql("Host=localhost;Database=karne_design").Options, new TenantContext());
}
