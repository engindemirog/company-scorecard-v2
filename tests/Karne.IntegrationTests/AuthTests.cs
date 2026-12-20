using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Karne.Infrastructure.Seed;

namespace Karne.IntegrationTests;

[Trait("Category", "Integration")]
public class AuthTests(PostgresFixture postgres)
{
    private static readonly (Guid OrgId, string OrgName, int FiscalStart, Guid UserId, string Email, string UserName) A = DevSeeder.Tenants[0];

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsSessionWithOrgUserAndRole()
    {
        await using var api = await ApiFactory.StartAsync(postgres);
        var client = api.Browser();

        var login = await ApiFactory.LoginAsync(client, A.Email);
        var access = await ApiFactory.AccessTokenAsync(login);
        var me = await (await client.SendAsync(ApiFactory.Get("/api/me", access), TestContext.Current.CancellationToken))
            .Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        me.GetProperty("organizationName").GetString().ShouldBe(A.OrgName);
        me.GetProperty("name").GetString().ShouldBe(A.UserName);
        me.GetProperty("role").GetString().ShouldBe("Owner");
        var cookie = login.Headers.GetValues("Set-Cookie").Single();
        cookie.ShouldContain("httponly", Case.Insensitive);
        cookie.ShouldContain("secure", Case.Insensitive);
        cookie.ShouldContain("samesite=strict", Case.Insensitive);
        cookie.ShouldContain("path=/api/auth", Case.Insensitive);
    }

    [Fact]
    public async Task Login_WrongPasswordAndUnknownEmail_ReturnIdenticalProblem()
    {
        await using var api = await ApiFactory.StartAsync(postgres);
        var client = api.Browser();

        var wrong = await ApiFactory.LoginAsync(client, A.Email, "yanlış-parola");
        var unknown = await ApiFactory.LoginAsync(client, "yok@boreas.com.tr", "yanlış-parola");

        wrong.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        unknown.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        var wrongBody = await Comparable(wrong);
        wrongBody.ShouldBe(await Comparable(unknown));
        wrongBody.ShouldContain("E-posta veya parola hatalı.");
        wrong.Headers.Contains("Set-Cookie").ShouldBeFalse();
    }

    [Fact]
    public async Task Login_EmailCaseAndSpaces_Succeeds()
    {
        await using var api = await ApiFactory.StartAsync(postgres);

        var login = await ApiFactory.LoginAsync(api.Browser(), "  Selim@Boreas.COM.tr ");

        login.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Scorecard_WithoutSession_Returns401()
    {
        await using var api = await ApiFactory.StartAsync(postgres);

        var res = await api.Browser().SendAsync(ApiFactory.Get("/api/scorecard", null), TestContext.Current.CancellationToken);

        res.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_WithValidToken_RotatesAndIssuesNewAccess()
    {
        await using var api = await ApiFactory.StartAsync(postgres);
        var client = api.Browser();
        var login = await ApiFactory.LoginAsync(client, A.Email);
        var firstCookie = login.Headers.GetValues("Set-Cookie").Single();

        var refresh = await client.SendAsync(ApiFactory.PostWithCsrf("/api/auth/refresh"), TestContext.Current.CancellationToken);

        refresh.StatusCode.ShouldBe(HttpStatusCode.OK);
        refresh.Headers.GetValues("Set-Cookie").Single().ShouldNotBe(firstCookie);
        var access = await ApiFactory.AccessTokenAsync(refresh);
        (await client.SendAsync(ApiFactory.Get("/api/scorecard", access), TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Refresh_WithoutCsrfHeader_IsRejected()
    {
        await using var api = await ApiFactory.StartAsync(postgres);
        var client = api.Browser();
        await ApiFactory.LoginAsync(client, A.Email);

        var res = await client.PostAsync("/api/auth/refresh", null, TestContext.Current.CancellationToken);

        res.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Refresh_ReusedToken_RevokesWholeFamily()
    {
        await using var api = await ApiFactory.StartAsync(postgres);
        var client = api.Browser();
        var login = await ApiFactory.LoginAsync(client, A.Email);
        var stolenCookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        var rotated = await client.SendAsync(ApiFactory.PostWithCsrf("/api/auth/refresh"), TestContext.Current.CancellationToken);
        var currentAccess = await ApiFactory.AccessTokenAsync(rotated);

        var attacker = api.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
        var replay = ApiFactory.PostWithCsrf("/api/auth/refresh");
        replay.Headers.Add("Cookie", stolenCookie);
        var reuse = await attacker.SendAsync(replay, TestContext.Current.CancellationToken);

        reuse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await client.SendAsync(ApiFactory.PostWithCsrf("/api/auth/refresh"), TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await client.SendAsync(ApiFactory.Get("/api/scorecard", currentAccess), TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_ConcurrentReuse_RevokesWholeFamily()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var api = await ApiFactory.StartAsync(postgres);
        var login = await ApiFactory.LoginAsync(api.Browser(), A.Email);
        var cookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

        // Saldırgan ve kullanıcı aynı hakla aynı anda yeniler (review 1, M-1). Sıra ne olursa olsun aile ölmeli.
        var attempts = await Task.WhenAll(Enumerable.Range(0, 4).Select(async _ =>
        {
            var client = api.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
            var req = ApiFactory.PostWithCsrf("/api/auth/refresh");
            req.Headers.Add("Cookie", cookie);
            var res = await client.SendAsync(req, ct);
            return (res, access: res.IsSuccessStatusCode ? await ApiFactory.AccessTokenAsync(res) : null,
                next: res.IsSuccessStatusCode ? res.Headers.GetValues("Set-Cookie").Single().Split(';')[0] : null);
        }));

        attempts.Count(a => a.res.IsSuccessStatusCode).ShouldBeLessThanOrEqualTo(1);
        var noCookies = api.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
        foreach (var winner in attempts.Where(a => a.access is not null))
        {
            (await noCookies.SendAsync(ApiFactory.Get("/api/scorecard", winner.access), ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            var again = ApiFactory.PostWithCsrf("/api/auth/refresh");
            again.Headers.Add("Cookie", winner.next);
            (await noCookies.SendAsync(again, ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }
    }

    [Fact]
    public async Task Logout_ThenOldRefreshAndAccess_AreRejected()
    {
        await using var api = await ApiFactory.StartAsync(postgres);
        var client = api.Browser();
        var login = await ApiFactory.LoginAsync(client, A.Email);
        var access = await ApiFactory.AccessTokenAsync(login);
        var oldCookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

        (await client.SendAsync(ApiFactory.PostWithCsrf("/api/auth/logout"), TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await client.SendAsync(ApiFactory.Get("/api/scorecard", access), TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        var replay = ApiFactory.PostWithCsrf("/api/auth/refresh");
        replay.Headers.Add("Cookie", oldCookie);
        var noCookies = api.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
        (await noCookies.SendAsync(replay, TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    /// <summary>traceId dışındaki problem gövdesi.</summary>
    private static async Task<string> Comparable(HttpResponseMessage res)
    {
        var json = await res.Content.ReadFromJsonAsync<JsonElement>();
        return string.Join("|", json.EnumerateObject().Where(p => p.Name != "traceId").Select(p => $"{p.Name}={p.Value}"));
    }
}
