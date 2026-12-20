using Karne.Application.Identity;
using Karne.Domain.Common;
using Karne.Domain.Identity;
using Microsoft.Extensions.Time.Testing;

namespace Karne.Application.Tests;

public class RefreshHandlerTests
{
    private readonly FakeCredentialStore _store = new();
    private readonly FakeTokens _tokens = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero));

    private async Task<SessionResult> LoginAsync()
    {
        _store.Users.Add(new User(Guid.CreateVersion7(), Guid.CreateVersion7(), Email.Create("selim@boreas.com.tr").Value, "Selim", Role.Owner, "h:p"));
        var login = await new LoginHandler(_store, new FakeHasher(), _tokens, _clock).Handle(new Login("selim@boreas.com.tr", "p"), TestContext.Current.CancellationToken);
        return login.Value;
    }

    [Fact]
    public async Task Refresh_Valid_RotatesWithinSameSession()
    {
        var session = await LoginAsync();
        _clock.Advance(TimeSpan.FromMinutes(16));

        var refreshed = await new RefreshHandler(_store, _tokens, _clock).Handle(new Refresh(session.Refresh.Raw), TestContext.Current.CancellationToken);

        refreshed.IsSuccess.ShouldBeTrue();
        refreshed.Value.Refresh.Raw.ShouldNotBe(session.Refresh.Raw);
        _store.Tokens.Select(t => t.FamilyId).Distinct().Count().ShouldBe(1);
    }

    [Fact]
    public async Task Refresh_ReusedToken_RevokesWholeSession()
    {
        var session = await LoginAsync();
        var handler = new RefreshHandler(_store, _tokens, _clock);
        var rotated = await handler.Handle(new Refresh(session.Refresh.Raw), TestContext.Current.CancellationToken);

        var reuse = await handler.Handle(new Refresh(session.Refresh.Raw), TestContext.Current.CancellationToken);
        var current = await handler.Handle(new Refresh(rotated.Value.Refresh.Raw), TestContext.Current.CancellationToken);

        reuse.Error.ShouldBe(RefreshToken.Reused);
        current.IsSuccess.ShouldBeFalse();
        _store.Tokens.ShouldAllBe(t => t.RevokedAt != null);
    }

    [Fact]
    public async Task Refresh_LosesConcurrentRedeemRace_RevokesWholeSession()
    {
        var session = await LoginAsync();
        _store.LoseNextRedeemRace = true;

        var result = await new RefreshHandler(_store, _tokens, _clock).Handle(new Refresh(session.Refresh.Raw), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(RefreshToken.Reused);
        (await _store.IsSessionActiveAsync(_store.Tokens[0].FamilyId, TestContext.Current.CancellationToken)).ShouldBeFalse();
        _store.Tokens.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Refresh_TokenFromRevokedSession_IsInvalid()
    {
        var session = await LoginAsync();
        var handler = new RefreshHandler(_store, _tokens, _clock);
        var rotated = await handler.Handle(new Refresh(session.Refresh.Raw), TestContext.Current.CancellationToken);
        _store.Tokens[0].Revoke(_clock.GetUtcNow());

        var result = await handler.Handle(new Refresh(rotated.Value.Refresh.Raw), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(RefreshToken.Invalid);
    }

    [Fact]
    public async Task Logout_RevokesSession()
    {
        var session = await LoginAsync();

        await new LogoutHandler(_store, _tokens, _clock).Handle(new Logout(session.Refresh.Raw), TestContext.Current.CancellationToken);

        (await _store.IsSessionActiveAsync(_store.Tokens[0].FamilyId, TestContext.Current.CancellationToken)).ShouldBeFalse();
    }
}
