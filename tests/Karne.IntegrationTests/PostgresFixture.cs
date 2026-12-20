using Karne.Application;
using Karne.Infrastructure;
using Karne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(Karne.IntegrationTests.PostgresFixture))]

namespace Karne.IntegrationTests;

/// <summary>
/// Çalıştırma başına bir PostgreSQL 18 konteyneri; her test sınıfı kendi yeni veritabanını alır
/// (docs/testing.md, Resource hygiene 5). Ryuk, süreç bitince konteyneri kaldırır.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    public const string JwtKey = "test-signing-key-test-signing-key-0123456789";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18-alpine").Build();

    public async ValueTask InitializeAsync() => await _container.StartAsync().ConfigureAwait(false);

    public async ValueTask DisposeAsync() => await _container.DisposeAsync().ConfigureAwait(false);

    /// <summary>Boş, migrate edilmiş yeni bir veritabanının bağlantı dizesi.</summary>
    public async Task<string> CreateDatabaseAsync()
    {
        var name = "t_" + Guid.NewGuid().ToString("N");
        await using (var conn = new NpgsqlConnection(_container.GetConnectionString()))
        {
            await conn.OpenAsync().ConfigureAwait(false);
            await using var cmd = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", conn);
            await cmd.ExecuteNonQueryAsync().ConfigureAwait(false);
        }

        var cs = new NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Database = name }.ConnectionString;
        await using var sp = Services(cs);
        await using var scope = sp.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<KarneDbContext>().Database.MigrateAsync().ConfigureAwait(false);
        return cs;
    }

    public static Dictionary<string, string?> Settings(string connectionString) => new()
    {
        ["ConnectionStrings:Karne"] = connectionString,
        ["Jwt:SigningKey"] = JwtKey,
    };

    public static ServiceProvider Services(string connectionString)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(Settings(connectionString)).Build();
        return new ServiceCollection().AddApplication().AddInfrastructure(config).BuildServiceProvider();
    }
}
