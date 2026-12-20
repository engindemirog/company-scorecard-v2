using Karne.Api.Http;
using Karne.Application.Abstractions;
using Karne.Application.Identity;
using Karne.Application.Scorecard;
using Karne.Application.Tenancy;

namespace Karne.Api.Endpoints;

internal static class ScorecardEndpoints
{
    public static void MapScorecard(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/me", async (IDispatcher d, HttpContext http, CancellationToken ct) =>
            (await d.Send(new GetMe(), ct).ConfigureAwait(false)).ToHttp(http));

        app.MapGet("/api/scorecard", async (IDispatcher d, HttpContext http, CancellationToken ct) =>
            (await d.Send(new GetScorecard(), ct).ConfigureAwait(false)).ToHttp(http));

        app.MapGet("/api/organizations/{id:guid}", async (Guid id, IDispatcher d, HttpContext http, CancellationToken ct) =>
            (await d.Send(new GetOrganization(id), ct).ConfigureAwait(false)).ToHttp(http));
    }
}
