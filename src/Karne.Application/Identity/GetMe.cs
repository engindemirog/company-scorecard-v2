using Karne.Application.Abstractions;
using Karne.Application.Pipeline;
using Karne.Domain.Common;
using Karne.Domain.Identity;

namespace Karne.Application.Identity;

public sealed record MeDto(Guid UserId, string Name, string Email, Role Role, Guid OrganizationId, string OrganizationName);

[RequiresRole(Role.Owner, Role.Sales, Role.Finance, Role.Viewer)]
public sealed record GetMe : IQuery<MeDto>;

internal sealed class GetMeHandler(ICurrentUser user, ITenantReader reader) : IRequestHandler<GetMe, MeDto>
{
    public async Task<Result<MeDto>> Handle(GetMe request, CancellationToken cancellationToken)
    {
        var me = await reader.FindUserAsync(user.UserId, cancellationToken).ConfigureAwait(false);
        var org = await reader.FindOrganizationAsync(user.TenantId, cancellationToken).ConfigureAwait(false);
        if (me is null || org is null)
        {
            return Errors.NotFound;
        }

        return new MeDto(me.Id, me.Name, me.Email, me.Role, org.Id, org.Name);
    }
}
