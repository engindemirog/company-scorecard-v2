using Karne.Application.Identity;
using Karne.Domain.Common;
using Karne.Domain.Identity;
using Microsoft.Extensions.Time.Testing;

namespace Karne.Application.Tests;

public class LoginHandlerTests
{
    private readonly FakeCredentialStore _store = new();
    private readonly FakeHasher _hasher = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero));

    public LoginHandlerTests() =>
        _store.Users.Add(new User(Guid.CreateVersion7(), Guid.CreateVersion7(), Email.Create("selim@boreas.com.tr").Value, "Selim Boreas", Role.Owner, "h:Parola-123"));

    private LoginHandler Handler() => new(_store, _hasher, new FakeTokens(), _clock);

    [Fact]
    public async Task UnknownEmail_StillVerifiesAgainstDummyHash()
    {
        var result = await Handler().Handle(new Login("yok@boreas.com.tr", "Parola-123"), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(IdentityErrors.InvalidCredentials);
        _hasher.VerifiedHashes.ShouldBe(["dummy-hash"]);
    }

    [Fact]
    public async Task WrongPassword_ReturnsSameErrorAsUnknownEmail()
    {
        var wrong = await Handler().Handle(new Login("selim@boreas.com.tr", "yanlış"), TestContext.Current.CancellationToken);
        var unknown = await Handler().Handle(new Login("yok@boreas.com.tr", "yanlış"), TestContext.Current.CancellationToken);

        wrong.Error.ShouldBe(unknown.Error);
        _store.Tokens.ShouldBeEmpty();
    }

    [Fact]
    public async Task ValidCredentials_WithCaseAndSpaces_IssueSession()
    {
        var result = await Handler().Handle(new Login("  Selim@Boreas.com.tr ", "Parola-123"), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        _store.Tokens.Count.ShouldBe(1);
        _store.Tokens[0].ExpiresAt.ShouldBe(_clock.GetUtcNow().AddDays(14));
        result.Value.Access.ExpiresAt.ShouldBe(_clock.GetUtcNow().AddMinutes(15));
    }

    [Fact]
    public void Login_ToString_DoesNotContainPassword() =>
        new Login("a@b.c", "gizli-parola").ToString().ShouldNotContain("gizli-parola");
}
