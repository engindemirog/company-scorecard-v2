using System.Reflection;
using Karne.Application.Abstractions;

namespace Karne.Architecture.Tests;

/// <summary>docs/architecture.md — Forbidden dependencies 5 ve 6.</summary>
public class RequestTests
{
    /// <summary>Filtresiz sorguya izinli dosyalar — tam yol (plan 0001, Risk 1).</summary>
    private static readonly string[] IgnoreQueryFiltersAllowed =
    [
        "src/Karne.Infrastructure/Identity/CredentialStore.cs",
    ];

    [Fact]
    public void EveryRequest_CarriesAnAuthorizationAttribute()
    {
        var requestTypes = typeof(Application.AssemblyReference).Assembly.GetTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false }
                && t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IRequest<>)))
            .ToList();

        requestTypes.ShouldNotBeEmpty();
        var missing = requestTypes.Where(t =>
            t.GetCustomAttribute<RequiresRoleAttribute>() is null
            && t.GetCustomAttribute<AllowAnonymousRequestAttribute>() is null).Select(t => t.Name);
        missing.ShouldBeEmpty();
    }

    [Fact]
    public void AnonymousRequests_AreOnlyTheKnownIdentityOnes()
    {
        var anonymous = typeof(Application.AssemblyReference).Assembly.GetTypes()
            .Where(t => t.GetCustomAttribute<AllowAnonymousRequestAttribute>() is not null)
            .Select(t => t.Name).Order().ToArray();

        anonymous.ShouldBe(["Login", "Logout", "Refresh"]);
    }

    [Fact]
    public void IgnoreQueryFilters_IsUsedOnlyInAllowedFiles()
    {
        var root = RepoRoot();
        var offenders = Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(f => File.ReadAllText(f).Contains("IgnoreQueryFilters", StringComparison.Ordinal))
            .Select(f => Path.GetRelativePath(root, f).Replace('\\', '/'))
            .Except(IgnoreQueryFiltersAllowed);

        offenders.ShouldBeEmpty();
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Karne.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Karne.slnx bulunamadı.");
    }
}
