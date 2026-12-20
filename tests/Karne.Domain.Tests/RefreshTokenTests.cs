using Karne.Domain.Identity;

namespace Karne.Domain.Tests;

public class RefreshTokenTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 9, 0, 0, TimeSpan.Zero);

    private static RefreshToken NewToken() =>
        new(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "hash", Now, Now.AddDays(14));

    [Fact]
    public void Redeem_FirstTime_Succeeds()
    {
        var token = NewToken();

        token.Redeem(Now.AddMinutes(20)).IsSuccess.ShouldBeTrue();
        token.UsedAt.ShouldBe(Now.AddMinutes(20));
    }

    [Fact]
    public void Use_Twice_RevokesFamily()
    {
        var token = NewToken();
        token.Redeem(Now).IsSuccess.ShouldBeTrue();

        var second = token.Redeem(Now.AddMinutes(1));

        second.IsSuccess.ShouldBeFalse();
        second.Error.ShouldBe(RefreshToken.Reused);
    }

    [Fact]
    public void Redeem_AtOrAfterExpiry_IsInvalid()
    {
        var token = NewToken();

        token.Redeem(Now.AddDays(14)).Error.ShouldBe(RefreshToken.Invalid);
    }

    [Fact]
    public void Redeem_Revoked_IsInvalid()
    {
        var token = NewToken();
        token.Revoke(Now);

        token.Redeem(Now.AddMinutes(1)).Error.ShouldBe(RefreshToken.Invalid);
    }
}
