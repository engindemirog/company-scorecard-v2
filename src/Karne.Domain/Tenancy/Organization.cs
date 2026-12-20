namespace Karne.Domain.Tenancy;

/// <summary>Kurum (kiracı). Kendi Id'si aynı zamanda tenant kimliğidir.</summary>
public sealed class Organization
{
    private Organization()
    {
        Name = string.Empty;
    }

    public Organization(Guid id, string name, int fiscalYearStartMonth)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfLessThan(fiscalYearStartMonth, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(fiscalYearStartMonth, 12);
        Id = id;
        Name = name;
        FiscalYearStartMonth = fiscalYearStartMonth;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }

    /// <summary>Mali yılın başladığı ay (1 = Ocak).</summary>
    public int FiscalYearStartMonth { get; private set; }

    /// <summary>Verilen günün düştüğü mali çeyrek (1–4), mali yıl başlangıcına göre (spec 0001, R-7).</summary>
    public int QuarterOf(DateOnly day) => (((day.Month - FiscalYearStartMonth) + 12) % 12 / 3) + 1;
}
