using Karne.Application.Abstractions;
using Karne.Application.Pipeline;
using Karne.Domain.Common;
using Karne.Domain.Identity;

namespace Karne.Application.Scorecard;

/// <summary>Kahraman kart; değer null = veri yok ("—").</summary>
public sealed record HeroDto(string Key, long? ValueKurus);

public sealed record ScorecardDto(string OrganizationName, string QuarterLabel, IReadOnlyList<HeroDto> Heroes);

/// <summary>Karne (walking skeleton): kabuk + boş kahramanlar. Hesaplar sonraki spec'lerde.</summary>
[RequiresRole(Role.Owner, Role.Sales, Role.Finance, Role.Viewer)]
public sealed record GetScorecard : IQuery<ScorecardDto>;

internal sealed class GetScorecardHandler(ICurrentUser user, ITenantReader reader, TimeProvider clock)
    : IRequestHandler<GetScorecard, ScorecardDto>
{
    // Brief §4 Akış D: dört kahraman sayı.
    private static readonly string[] HeroKeys = ["target_vs_actual", "open_pipeline", "month_net", "overdue_collections"];

    public async Task<Result<ScorecardDto>> Handle(GetScorecard request, CancellationToken cancellationToken)
    {
        var org = await reader.FindOrganizationAsync(user.TenantId, cancellationToken).ConfigureAwait(false);
        if (org is null)
        {
            return Errors.NotFound;
        }

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), KarneTime.Zone).DateTime);
        var heroes = HeroKeys.Select(k => new HeroDto(k, null)).ToList();
        return new ScorecardDto(org.Name, $"Q{org.QuarterOf(today)}", heroes);
    }
}

/// <summary>Gün/dönem hesapları kurum saat diliminde; v1 varsayılanı Europe/Istanbul (docs/conventions.md).</summary>
public static class KarneTime
{
    public static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
}
