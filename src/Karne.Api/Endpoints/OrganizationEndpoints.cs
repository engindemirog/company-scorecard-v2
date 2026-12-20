using Karne.Api.Http;
using Karne.Application.Abstractions;
using Karne.Application.Tenancy;

namespace Karne.Api.Endpoints;

internal static class OrganizationEndpoints
{
    public static void MapOrganizations(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/organizations/{id:guid}", async (Guid id, IDispatcher d, HttpContext http, CancellationToken ct) =>
            (await d.Send(new GetOrganization(id), ct).ConfigureAwait(false)).ToHttp(http));
}
