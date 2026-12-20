using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Karne.Application.Abstractions;
using Karne.Domain.Identity;
using Karne.Domain.Tenancy;
using Karne.Infrastructure.Seed;
using Microsoft.Extensions.DependencyInjection;

namespace Karne.IntegrationTests;

[Trait("Category", "Integration")]
public class ScorecardTests(PostgresFixture postgres)
{
    [Fact]
    public async Task GetScorecard_EmptyOrg_ReturnsEmptyHeroes()
    {
        await using var api = await ApiFactory.StartAsync(postgres);
        var client = api.Browser();
        var access = await ApiFactory.AccessTokenAsync(await ApiFactory.LoginAsync(client, DevSeeder.Tenants[0].Email));

        var json = await (await client.SendAsync(ApiFactory.Get("/api/scorecard", access), TestContext.Current.CancellationToken))
            .Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        json.GetProperty("organizationName").GetString().ShouldBe(DevSeeder.Tenants[0].OrgName);
        json.GetProperty("quarterLabel").GetString()!.ShouldMatch("^Q[1-4]$");
        var heroes = json.GetProperty("heroes").EnumerateArray().ToList();
        heroes.Select(h => h.GetProperty("key").GetString())
            .ShouldBe(["target_vs_actual", "open_pipeline", "month_net", "overdue_collections"]);
        heroes.ShouldAllBe(h => h.GetProperty("valueKurus").ValueKind == JsonValueKind.Null);
    }

    [Fact]
    public async Task UnhandledError_ReturnsProblemWithTraceIdOnly()
    {
        await using var api = await ApiFactory.StartAsync(postgres, s => s.AddScoped<ITenantReader, ThrowingReader>());
        var client = api.Browser();
        var access = await ApiFactory.AccessTokenAsync(await ApiFactory.LoginAsync(client, DevSeeder.Tenants[0].Email));

        var res = await client.SendAsync(ApiFactory.Get("/api/scorecard", access), TestContext.Current.CancellationToken);
        var body = await res.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        res.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        res.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        body.ShouldContain("traceId");
        body.ShouldContain("Beklenmeyen bir hata oluştu.");
        body.ShouldNotContain("Exception");
        body.ShouldNotContain("gizli-ic-detay");
        body.ShouldNotContain(" at ");
    }

    [Fact]
    public async Task Responses_CarrySecurityHeaders()
    {
        await using var api = await ApiFactory.StartAsync(postgres);

        var res = await api.Browser().SendAsync(ApiFactory.Get("/api/scorecard", null), TestContext.Current.CancellationToken);

        res.Headers.GetValues("X-Content-Type-Options").ShouldBe(["nosniff"]);
        res.Headers.GetValues("Content-Security-Policy").Single().ShouldContain("frame-ancestors 'none'");
        res.Headers.GetValues("Referrer-Policy").ShouldBe(["no-referrer"]);
        res.Headers.GetValues("Strict-Transport-Security").Single().ShouldStartWith("max-age=31536000");
    }

    private sealed class ThrowingReader : ITenantReader
    {
        public Task<Organization?> FindOrganizationAsync(Guid id, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("gizli-ic-detay");

        public Task<User?> FindUserAsync(Guid id, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("gizli-ic-detay");
    }
}
