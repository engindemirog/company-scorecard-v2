using Karne.Application.Abstractions;
using Karne.Application.Pipeline;
using Karne.Domain.Common;
using Karne.Domain.Identity;

namespace Karne.Application.Tenancy;

public sealed record OrganizationDto(Guid Id, string Name, int FiscalYearStartMonth);

[RequiresRole(Role.Owner, Role.Sales, Role.Finance, Role.Viewer)]
public sealed record GetOrganization(Guid Id) : IQuery<OrganizationDto>;

internal sealed class GetOrganizationHandler(ITenantReader reader) : IRequestHandler<GetOrganization, OrganizationDto>
{
    public async Task<Result<OrganizationDto>> Handle(GetOrganization request, CancellationToken cancellationToken)
    {
        // Kiracı filtresi başka kurumu görünmez kılar: başka kurum ile olmayan kurum aynı yanıtı alır.
        var org = await reader.FindOrganizationAsync(request.Id, cancellationToken).ConfigureAwait(false);
        return org is null ? Errors.NotFound : new OrganizationDto(org.Id, org.Name, org.FiscalYearStartMonth);
    }
}
