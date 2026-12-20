using Karne.Application.Abstractions;
using Karne.Application.Pipeline;
using Karne.Application.Scorecard;
using Karne.Domain.Common;
using Karne.Domain.Identity;
using Karne.Domain.Tenancy;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Karne.Application.Tests;

public class PipelineTests
{
    private static readonly Guid TenantA = Guid.CreateVersion7();

    private static ServiceProvider Build(ICurrentUser user, FakeTenantReader reader)
    {
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddSingleton(user);
        services.AddSingleton<ITenantReader>(reader);
        services.AddSingleton<ICredentialStore>(new FakeCredentialStore());
        services.AddSingleton<IPasswordHasher>(new FakeHasher());
        services.AddSingleton<ITokenService>(new FakeTokens());
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero)));
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Anonymous_RequestNeedingRole_IsUnauthenticated()
    {
        await using var sp = Build(new FakeCurrentUser(), new FakeTenantReader());

        var result = await sp.CreateScope().ServiceProvider.GetRequiredService<IDispatcher>().Send(new GetScorecard(), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(Errors.Unauthenticated);
    }

    [Fact]
    public async Task Authenticated_BindsTenantFromIdentity_AndReturnsEmptyScorecard()
    {
        var reader = new FakeTenantReader();
        reader.Organizations.Add(new Organization(TenantA, "Kurum A", 1));
        await using var sp = Build(new FakeCurrentUser { IsAuthenticated = true, TenantId = TenantA, Role = Role.Viewer }, reader);
        using var scope = sp.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<IDispatcher>().Send(new GetScorecard(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.OrganizationName.ShouldBe("Kurum A");
        result.Value.QuarterLabel.ShouldBe("Q4");
        result.Value.Heroes.Count.ShouldBe(4);
        result.Value.Heroes.ShouldAllBe(h => h.ValueKurus == null);
        scope.ServiceProvider.GetRequiredService<ITenantContext>().TenantId.ShouldBe(TenantA);
    }

    [Fact]
    public void TenantContext_CannotBeRebound()
    {
        var ctx = new TenantContext();
        ctx.Bind(TenantA);

        Should.Throw<InvalidOperationException>(() => ctx.Bind(Guid.CreateVersion7()));
    }

    [Fact]
    public async Task InvalidLogin_FailsValidationBeforeHandler()
    {
        await using var sp = Build(new FakeCurrentUser(), new FakeTenantReader());

        var result = await sp.CreateScope().ServiceProvider.GetRequiredService<IDispatcher>().Send(new Identity.Login("", ""), TestContext.Current.CancellationToken);

        result.Error!.Kind.ShouldBe(ErrorKind.Validation);
    }
}
