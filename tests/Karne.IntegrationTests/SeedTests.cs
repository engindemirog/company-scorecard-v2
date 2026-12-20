using Karne.Application.Abstractions;
using Karne.Infrastructure.Persistence;
using Karne.Infrastructure.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Karne.IntegrationTests;

[Trait("Category", "Integration")]
public class SeedTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Seed_RunTwice_CreatesTwoOrgsTwoOwners()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var sp = PostgresFixture.Services(await postgres.CreateDatabaseAsync());

        await DevSeeder.SeedAsync(sp, "Parola-123", ct);
        await DevSeeder.SeedAsync(sp, "Parola-123", ct);

        await using var scope = sp.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<KarneDbContext>();
        (await db.Organizations.IgnoreQueryFilters().CountAsync(ct)).ShouldBe(2);
        (await db.Users.IgnoreQueryFilters().CountAsync(ct)).ShouldBe(2);
    }

    [Fact]
    public async Task Seed_WithoutPassword_Fails()
    {
        await using var sp = PostgresFixture.Services(await postgres.CreateDatabaseAsync());

        await Should.ThrowAsync<InvalidOperationException>(() => DevSeeder.SeedAsync(sp, null, TestContext.Current.CancellationToken));
    }
}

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
