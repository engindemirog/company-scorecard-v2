using Karne.Domain.Identity;

namespace Karne.Application.Abstractions;

/// <summary>İstek yalnızca listelenen rollerdeki, oturum açmış kullanıcılar içindir.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RequiresRoleAttribute(params Role[] roles) : Attribute
{
    public IReadOnlyList<Role> Roles { get; } = roles;
}

/// <summary>İstek oturum gerektirmez (giriş, yenileme, çıkış). Bilinçli istisna; mimari testi sayar.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class AllowAnonymousRequestAttribute : Attribute;

/// <summary>Tüm v1 rolleri.</summary>
public static class Roles
{
    public static readonly Role[] All = [Role.Owner, Role.Sales, Role.Finance, Role.Viewer];
}
