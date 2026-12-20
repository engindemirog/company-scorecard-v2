using Karne.Application.Abstractions;
using Karne.Domain.Common;
using Karne.Domain.Identity;
using Karne.Domain.Tenancy;
using Karne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Karne.Infrastructure.Seed;

/// <summary>
/// Geliştirme seed'i: iki kurum, her birinde bir Sahip (spec 0001, R-10). Tekrar çalıştırılınca çoğaltmaz.
/// Parola ortam değişkeninden gelir (SEED_OWNER_PASSWORD); yoksa hata verir. Kiracı filtresini kapatmaz:
/// her kurum kendi kiracı bağlamıyla ayrı bir kapsamda yazılır.
/// </summary>
public static class DevSeeder
{
    public const string PasswordVariable = "SEED_OWNER_PASSWORD";

    public static readonly (Guid OrgId, string OrgName, int FiscalStart, Guid UserId, string Email, string UserName)[] Tenants =
    [
        (Guid.Parse("0193f000-0000-7000-8000-00000000000a"), "Boreas Mühendislik A.Ş.", 1, Guid.Parse("0193f000-0000-7000-8000-0000000000a1"), "selim@boreas.com.tr", "Selim Boreas"),
        (Guid.Parse("0193f000-0000-7000-8000-00000000000b"), "Vega Lojistik A.Ş.", 4, Guid.Parse("0193f000-0000-7000-8000-0000000000b1"), "asli@vegalojistik.com.tr", "Aslı Demir"),
    ];

    public static async Task SeedAsync(IServiceProvider services, string? password, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException($"{PasswordVariable} ortam değişkeni tanımlı değil; seed çalıştırılmadı.");
        }

        foreach (var t in Tenants)
        {
            using var scope = services.CreateScope();
            scope.ServiceProvider.GetRequiredService<ITenantContext>().Bind(t.OrgId);
            var db = scope.ServiceProvider.GetRequiredService<KarneDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

            if (!await db.Organizations.AnyAsync(o => o.Id == t.OrgId, cancellationToken).ConfigureAwait(false))
            {
                db.Organizations.Add(new Organization(t.OrgId, t.OrgName, t.FiscalStart));
            }

            if (!await db.Users.AnyAsync(u => u.Id == t.UserId, cancellationToken).ConfigureAwait(false))
            {
                db.Users.Add(new User(t.UserId, t.OrgId, Email.Create(t.Email).Value, t.UserName, Role.Owner, hasher.Hash(password)));
            }

            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
