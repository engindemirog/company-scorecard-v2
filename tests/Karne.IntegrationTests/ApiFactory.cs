using System.Net.Http.Headers;
using System.Net.Http.Json;
using Karne.Infrastructure.Seed;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Karne.IntegrationTests;

/// <summary>Seed'lenmiş yeni bir veritabanı üzerinde çalışan API (test başına).</summary>
public sealed class ApiFactory(string connectionString, Action<IServiceCollection>? overrides = null) : WebApplicationFactory<Program>
{
    public const string Password = "Parola-123";

    public static async Task<ApiFactory> StartAsync(PostgresFixture postgres, Action<IServiceCollection>? overrides = null)
    {
        var cs = await postgres.CreateDatabaseAsync();
        await using (var sp = PostgresFixture.Services(cs))
        {
            await DevSeeder.SeedAsync(sp, Password, CancellationToken.None);
        }

        return new ApiFactory(cs, overrides);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        foreach (var (key, value) in PostgresFixture.Settings(connectionString))
        {
            builder.UseSetting(key, value);
        }

        if (overrides is not null)
        {
            builder.ConfigureTestServices(overrides);
        }
    }

    /// <summary>Çerezleri tutan, https taban adresli istemci (Secure çerez gönderilsin).</summary>
    public HttpClient Browser() => CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true });

    public static async Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password = Password) =>
        await client.PostAsJsonAsync("/api/auth/login", new { email, password });

    public static async Task<string> AccessTokenAsync(HttpResponseMessage login)
    {
        login.EnsureSuccessStatusCode();
        var body = await login.Content.ReadFromJsonAsync<AccessBody>();
        return body!.AccessToken;
    }

    public static HttpRequestMessage Get(string url, string? accessToken)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, url);
        if (accessToken is not null)
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return req;
    }

    public static HttpRequestMessage PostWithCsrf(string url) =>
        new(HttpMethod.Post, url) { Headers = { { "X-Requested-With", "karne-web" } } };

    public sealed record AccessBody(string AccessToken, DateTimeOffset ExpiresAt);
}
