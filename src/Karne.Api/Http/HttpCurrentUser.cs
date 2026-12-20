using System.Security.Claims;
using Karne.Application.Abstractions;
using Karne.Domain.Identity;
using Karne.Infrastructure.Identity;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Karne.Api.Http;

/// <summary>Kullanıcı ve kiracı yalnızca doğrulanmış token'ın claim'lerinden okunur — istek gövdesinden asla.</summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true
        && Guid.TryParse(Claim(JwtRegisteredClaimNames.Sub), out _)
        && Guid.TryParse(Claim(KarneClaims.Tenant), out _)
        && Enum.TryParse<Role>(Claim(KarneClaims.Role), out _);

    public Guid UserId => Guid.Parse(Claim(JwtRegisteredClaimNames.Sub)!);

    public Guid TenantId => Guid.Parse(Claim(KarneClaims.Tenant)!);

    public Role Role => Enum.Parse<Role>(Claim(KarneClaims.Role)!);

    private string? Claim(string type) => Principal?.FindFirst(type)?.Value;
}
