using Karne.Application.Abstractions;
using Karne.Domain.Common;

namespace Karne.Application.Identity;

[AllowAnonymousRequest]
public sealed record Logout(string? RefreshToken) : ICommand<bool>
{
    public override string ToString() => "Logout";
}

internal sealed class LogoutHandler(ICredentialStore store, ITokenService tokens, TimeProvider clock) : IRequestHandler<Logout, bool>
{
    public async Task<Result<bool>> Handle(Logout request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return true;
        }

        var token = await store.FindRefreshTokenAsync(tokens.HashRefreshToken(request.RefreshToken), cancellationToken).ConfigureAwait(false);
        if (token is not null)
        {
            var now = clock.GetUtcNow();
            foreach (var member in await store.GetSessionAsync(token.FamilyId, cancellationToken).ConfigureAwait(false))
            {
                member.Revoke(now);
            }

            await store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return true;
    }
}
