using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Karne.Infrastructure.Seed;

namespace Karne.IntegrationTests;

/// <summary>Komşu kiracı paketi (brief §8): her uç için başka kiracının kaydı → 404, yokmuş gibi.</summary>
[Trait("Category", "Integration")]
public class IsolationTests(PostgresFixture postgres)
{
    [Fact]
    public async Task OtherTenantOrganization_Returns404SameAsMissing()
    {
        await using var api = await ApiFactory.StartAsync(postgres);
        var client = api.Browser();
        var access = await ApiFactory.AccessTokenAsync(await ApiFactory.LoginAsync(client, DevSeeder.Tenants[0].Email));

        var other = await client.SendAsync(ApiFactory.Get($"/api/organizations/{DevSeeder.Tenants[1].OrgId}", access), TestContext.Current.CancellationToken);
        var missing = await client.SendAsync(ApiFactory.Get($"/api/organizations/{Guid.CreateVersion7()}", access), TestContext.Current.CancellationToken);
        var own = await client.SendAsync(ApiFactory.Get($"/api/organizations/{DevSeeder.Tenants[0].OrgId}", access), TestContext.Current.CancellationToken);

        own.StatusCode.ShouldBe(HttpStatusCode.OK);
        other.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await WithoutTrace(other)).ShouldBe(await WithoutTrace(missing));
    }

    [Fact]
    public async Task Scorecard_ShowsOnlyOwnOrgName()
    {
        await using var api = await ApiFactory.StartAsync(postgres);
        var clientA = api.Browser();
        var clientB = api.Browser();
        var accessA = await ApiFactory.AccessTokenAsync(await ApiFactory.LoginAsync(clientA, DevSeeder.Tenants[0].Email));
        var accessB = await ApiFactory.AccessTokenAsync(await ApiFactory.LoginAsync(clientB, DevSeeder.Tenants[1].Email));

        var a = await (await clientA.SendAsync(ApiFactory.Get("/api/scorecard", accessA), TestContext.Current.CancellationToken)).Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var b = await (await clientB.SendAsync(ApiFactory.Get("/api/scorecard", accessB), TestContext.Current.CancellationToken)).Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        a.ShouldContain(DevSeeder.Tenants[0].OrgName);
        a.ShouldNotContain(DevSeeder.Tenants[1].OrgName);
        b.ShouldContain(DevSeeder.Tenants[1].OrgName);
        b.ShouldNotContain(DevSeeder.Tenants[0].OrgName);
    }

    private static async Task<string> WithoutTrace(HttpResponseMessage res)
    {
        var json = await res.Content.ReadFromJsonAsync<JsonElement>();
        return string.Join("|", json.EnumerateObject().Where(p => p.Name != "traceId").Select(p => $"{p.Name}={p.Value}"));
    }
}
