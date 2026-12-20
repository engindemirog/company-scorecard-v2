using Karne.Domain.Common;

namespace Karne.Domain.Identity;

/// <summary>Bir kuruma bağlı kullanıcı. E-posta tüm sistemde tekildir (plan 0001, Risk 2).</summary>
public sealed class User : ITenantOwned
{
    private User()
    {
        Email = string.Empty;
        Name = string.Empty;
        PasswordHash = string.Empty;
    }

    public User(Guid id, Guid tenantId, Email email, string name, Role role, string passwordHash)
    {
        ArgumentNullException.ThrowIfNull(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
        Id = id;
        TenantId = tenantId;
        Email = email.Value;
        Name = name;
        Role = role;
        PasswordHash = passwordHash;
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    /// <summary>Normalleştirilmiş e-posta (<see cref="Common.Email"/>).</summary>
    public string Email { get; private set; }

    public string Name { get; private set; }

    public Role Role { get; private set; }

    public string PasswordHash { get; private set; }
}
