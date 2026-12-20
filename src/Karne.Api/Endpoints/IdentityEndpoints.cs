using Karne.Api.Http;
using Karne.Application.Abstractions;
using Karne.Application.Identity;

namespace Karne.Api.Endpoints;

internal static class IdentityEndpoints
{
    public static void MapIdentity(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/me", async (IDispatcher d, HttpContext http, CancellationToken ct) =>
            (await d.Send(new GetMe(), ct).ConfigureAwait(false)).ToHttp(http));
}
