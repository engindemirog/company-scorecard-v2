using System.Reflection;
using NetArchTest.Rules;

namespace Karne.Architecture.Tests;

/// <summary>docs/architecture.md — Forbidden dependencies 1, 2, 4.</summary>
public class LayerTests
{
    private static readonly Assembly Domain = typeof(Domain.AssemblyReference).Assembly;
    private static readonly Assembly Application = typeof(Application.AssemblyReference).Assembly;
    private static readonly Assembly PublicApi = typeof(PublicApi.AssemblyReference).Assembly;

    [Fact]
    public void Domain_DependsOnNoProjectOrFramework()
    {
        var result = Types.InAssembly(Domain).ShouldNot().HaveDependencyOnAny(
            "Karne.Application", "Karne.Infrastructure", "Karne.Api", "Karne.PublicApi",
            "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "StackExchange.Redis",
            "FluentValidation", "Npgsql").GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe(result));
    }

    [Fact]
    public void Application_DependsOnNoInfrastructureOrApi()
    {
        var result = Types.InAssembly(Application).ShouldNot().HaveDependencyOnAny(
            "Karne.Infrastructure", "Karne.Api", "Karne.PublicApi",
            "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Npgsql").GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe(result));
    }

    [Fact]
    public void PublicApi_DependsOnNoInternalApiOrItsAuth()
    {
        var result = Types.InAssembly(PublicApi).ShouldNot().HaveDependencyOnAny(
            "Karne.Api", "Microsoft.AspNetCore.Authentication.JwtBearer").GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe(result));
    }

    private static string Describe(NetArchTest.Rules.TestResult result) =>
        "İhlal eden tipler: " + string.Join(", ", result.FailingTypeNames ?? []);
}
