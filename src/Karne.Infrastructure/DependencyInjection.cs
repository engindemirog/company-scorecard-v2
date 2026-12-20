using Karne.Application.Abstractions;
using Karne.Infrastructure.Identity;
using Karne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Karne.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("Karne")
            ?? throw new InvalidOperationException("ConnectionStrings:Karne tanımlı değil.");

        services.AddDbContext<KarneDbContext>(o => o.UseNpgsql(connection));
        services.AddScoped<ITenantReader, TenantReader>();
        services.AddScoped<ICredentialStore, CredentialStore>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddOptions<JwtOptions>().Bind(configuration.GetSection(JwtOptions.Section))
            .Validate(o => o.SigningKey.Length >= 32, "Jwt:SigningKey en az 32 karakter olmalı.")
            .ValidateOnStart();
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}
