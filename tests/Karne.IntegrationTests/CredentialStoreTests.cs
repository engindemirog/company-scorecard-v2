using Karne.Application.Abstractions;
using Karne.Domain.Identity;
using Karne.Infrastructure.Persistence;
using Karne.Infrastructure.Seed;
using Microsoft.Extensions.DependencyInjection;

namespace Karne.IntegrationTests;

/// <summary>Hak tüketimi veritabanında atomiktir: aynı hakkı iki bağımsız bağlam tüketemez (review 1 M-1, review 2 I-1).</summary>
[Trait("Category", "Integration")]
public class CredentialStoreTests(PostgresFixture postgres)
{
    [Fact]
    public async Task TryRedeem_SameTokenFromTwoContexts_OnlyFirstSucceeds()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var sp = PostgresFixture.Services(await postgres.CreateDatabaseAsync());
        await DevSeeder.SeedAsync(sp, "Parola-123", ct);
        var owner = DevSeeder.Tenants[0];
        var now = new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero);
        var token = new RefreshToken(Guid.CreateVersion7(), owner.OrgId, owner.UserId, Guid.CreateVersion7(), new string('a', 64), now, now.AddDays(14));
        await using (var setup = sp.CreateAsyncScope())
        {
            var store = setup.ServiceProvider.GetRequiredService<ICredentialStore>();
            store.Add(token);
            await store.SaveChangesAsync(ct);
        }

        await using var first = sp.CreateAsyncScope();
        await using var second = sp.CreateAsyncScope();
        var a = first.ServiceProvider.GetRequiredService<ICredentialStore>();
        var b = second.ServiceProvider.GetRequiredService<ICredentialStore>();
        // İki bağlam da hakkı "kullanılmamış" görür — bellekteki kontrol yarışı kaçırırdı.
        (await a.FindRefreshTokenAsync(token.TokenHash, ct))!.UsedAt.ShouldBeNull();
        (await b.FindRefreshTokenAsync(token.TokenHash, ct))!.UsedAt.ShouldBeNull();
        first.ServiceProvider.GetRequiredService<KarneDbContext>().ShouldNotBeSameAs(second.ServiceProvider.GetRequiredService<KarneDbContext>());

        (await a.TryRedeemAsync(token.Id, now, ct)).ShouldBeTrue();
        (await b.TryRedeemAsync(token.Id, now, ct)).ShouldBeFalse();
    }
}
