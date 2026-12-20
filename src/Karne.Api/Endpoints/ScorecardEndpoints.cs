using Karne.Api.Http;
using Karne.Application.Abstractions;
using Karne.Application.Scorecard;

namespace Karne.Api.Endpoints;

internal static class ScorecardEndpoints
{
    public static void MapScorecard(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/scorecard", async (IDispatcher d, HttpContext http, CancellationToken ct) =>
            (await d.Send(new GetScorecard(), ct).ConfigureAwait(false)).ToHttp(http));
}
