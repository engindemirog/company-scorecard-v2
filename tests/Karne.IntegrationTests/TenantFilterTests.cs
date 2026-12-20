using Karne.Application.Abstractions;
using Karne.Infrastructure.Persistence;
using Karne.Infrastructure.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Karne.IntegrationTests;

[Trait("Category", "Integration")]
public class TenantFilterTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Filter_ShowsOnlyBoundTenant_AndNothingWhenUnbound()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var sp = PostgresFixture.Services(await postgres.CreateDatabaseAsync());
        await DevSeeder.SeedAsync(sp, "Parola-123", ct);
        var a = DevSeeder.Tenants[0];

        await using (var unbound = sp.CreateAsyncScope())
        {
            var db = unbound.ServiceProvider.GetRequiredService<KarneDbContext>();
            (await db.Organizations.CountAsync(ct)).ShouldBe(0);
            (await db.Users.CountAsync(ct)).ShouldBe(0);
        }

        await using var bound = sp.CreateAsyncScope();
        bound.ServiceProvider.GetRequiredService<ITenantContext>().Bind(a.OrgId);
        var dbA = bound.ServiceProvider.GetRequiredService<KarneDbContext>();
        (await dbA.Organizations.Select(o => o.Name).ToListAsync(ct)).ShouldBe([a.OrgName]);
        (await dbA.Users.Select(u => u.Email).ToListAsync(ct)).ShouldBe([a.Email]);
    }
}
