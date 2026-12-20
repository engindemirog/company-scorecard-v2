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
        if (redeemed.Error == RefreshToken.Reused)
        {
            return await RevokeAsReuse(token.FamilyId, now, cancellationToken).ConfigureAwait(false);
        }

        if (!redeemed.IsSuccess || !await store.IsSessionActiveAsync(token.FamilyId, cancellationToken).ConfigureAwait(false))
        {
            return RefreshToken.Invalid;
        }

        // Bellekteki kontrol yarışa açık; asıl tüketim veritabanında koşullu güncellemeyle (review 1, M-1).
        if (!await store.TryRedeemAsync(token.Id, now, cancellationToken).ConfigureAwait(false))
        {
            return await RevokeAsReuse(token.FamilyId, now, cancellationToken).ConfigureAwait(false);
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

    /// <summary>Yeniden kullanım: oturumun tüm hakları iptal (spec 0001, R-4).</summary>
    private async Task<Result<SessionResult>> RevokeAsReuse(Guid familyId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await store.RevokeSessionAsync(familyId, now, cancellationToken).ConfigureAwait(false);
        return RefreshToken.Reused;
    }
}
