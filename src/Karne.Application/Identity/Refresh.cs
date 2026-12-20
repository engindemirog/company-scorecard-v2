using Karne.Application.Abstractions;
using Karne.Domain.Common;
using Karne.Domain.Identity;

namespace Karne.Application.Identity;

[AllowAnonymousRequest]
public sealed record Refresh(string? RefreshToken) : ICommand<SessionResult>
{
    public override string ToString() => "Refresh";
}

internal sealed class RefreshHandler(ICredentialStore store, ITokenService tokens, TimeProvider clock)
    : IRequestHandler<Refresh, SessionResult>
{
    public async Task<Result<SessionResult>> Handle(Refresh request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return RefreshToken.Invalid;
        }

        var token = await store.FindRefreshTokenAsync(tokens.HashRefreshToken(request.RefreshToken), cancellationToken).ConfigureAwait(false);
        if (token is null)
        {
            return RefreshToken.Invalid;
        }

        var now = clock.GetUtcNow();
        var redeemed = token.Redeem(now);
        if (!redeemed.IsSuccess)
        {
            if (redeemed.Error == RefreshToken.Reused)
            {
                // Yeniden kullanım: oturumun tüm hakları iptal (spec 0001, R-4).
                foreach (var member in await store.GetSessionAsync(token.FamilyId, cancellationToken).ConfigureAwait(false))
                {
                    member.Revoke(now);
                }

                await store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }

            return redeemed.Error!;
        }

        var user = await store.FindUserByIdAsync(token.UserId, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            return RefreshToken.Invalid;
        }

        var session = SessionIssuer.Issue(user, token.FamilyId, store, tokens, now);
        await store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return session;
    }
}
