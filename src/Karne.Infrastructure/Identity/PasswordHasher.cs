using System.Security.Cryptography;
using Karne.Domain.Identity;
using Microsoft.AspNetCore.Identity;

namespace Karne.Infrastructure.Identity;

/// <summary>ASP.NET Core Identity hash'i (PBKDF2, yüksek iterasyon) — docs/security.md.</summary>
internal sealed class PasswordHasher : Application.Abstractions.IPasswordHasher
{
    private static readonly PasswordHasher<User> Inner = new();

    public PasswordHasher() =>
        DummyHash = Inner.HashPassword(null!, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));

    public string DummyHash { get; }

    public string Hash(string password) => Inner.HashPassword(null!, password);

    public bool Verify(string hash, string password) =>
        Inner.VerifyHashedPassword(null!, hash, password) != PasswordVerificationResult.Failed;
}
