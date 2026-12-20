using FsCheck;
using FsCheck.Fluent;
using Karne.Domain.Tenancy;

namespace Karne.Domain.Tests;

public class OrganizationTests
{
    private static readonly DateOnly Day = new(2026, 12, 20);

    [Theory]
    [InlineData(1, 4)]
    [InlineData(4, 3)]
    [InlineData(7, 2)]
    [InlineData(10, 1)]
    [InlineData(12, 1)]
    public void CurrentQuarter_FiscalStart(int fiscalStartMonth, int expectedQuarter)
    {
        var org = new Organization(Guid.CreateVersion7(), "Kurum A", fiscalStartMonth);

        org.QuarterOf(Day).ShouldBe(expectedQuarter);
    }

    [Fact]
    public void QuarterOf_AnyMonthAndStart_IsBetween1And4_AndStartMonthIsQ1()
    {
        var gen = from start in Gen.Choose(1, 12)
                  from month in Gen.Choose(1, 12)
                  select (start, month);

        Prop.ForAll(gen.ToArbitrary(), c =>
        {
            var org = new Organization(Guid.CreateVersion7(), "Kurum", c.start);
            var q = org.QuarterOf(new DateOnly(2026, c.month, 1));
            var qStart = org.QuarterOf(new DateOnly(2026, c.start, 1));
            return q is >= 1 and <= 4 && qStart == 1;
        }).QuickCheckThrowOnFailure();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void Create_FiscalStartOutOfRange_Throws(int month) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new Organization(Guid.CreateVersion7(), "Kurum", month));
}
