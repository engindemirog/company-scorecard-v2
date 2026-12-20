using FsCheck;
using FsCheck.Fluent;
using Karne.Domain.Common;

namespace Karne.Domain.Tests;

public class EmailTests
{
    [Fact]
    public void Normalize_TrimsAndLowercases()
    {
        var email = Email.Create("  Selim@Boreas.COM.tr ");

        email.IsSuccess.ShouldBeTrue();
        email.Value.Value.ShouldBe("selim@boreas.com.tr");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("selim")]
    [InlineData("@boreas.com")]
    [InlineData("selim@")]
    [InlineData("se lim@boreas.com")]
    [InlineData("a@b@c.com")]
    public void Create_InvalidInput_ReturnsValidationError(string? raw)
    {
        var email = Email.Create(raw);

        email.IsSuccess.ShouldBeFalse();
        email.Error!.Kind.ShouldBe(ErrorKind.Validation);
    }

    [Fact]
    public void Normalize_AnyCasingAndSurroundingSpaces_GivesSameValue()
    {
        var local = Gen.Elements("selim", "aslı.demir", "murat_kaya", "x1");
        var spaces = Gen.Elements("", " ", "  ", "\t");
        var cases = from l in local
                    from flip in Gen.ArrayOf(ArbMap.Default.GeneratorFor<bool>(), l.Length)
                    from pre in spaces
                    from post in spaces
                    select (l, flip, pre, post);

        Prop.ForAll(cases.ToArbitrary(), c =>
        {
            var mixed = new string(c.l.Select((ch, i) => c.flip[i] ? char.ToUpperInvariant(ch) : ch).ToArray());
            var a = Email.Create(c.pre + mixed + "@Boreas.com.tr" + c.post);
            var b = Email.Create(c.l + "@boreas.com.tr");
            return a.IsSuccess && b.IsSuccess && a.Value == b.Value;
        }).QuickCheckThrowOnFailure();
    }
}
