using FluentValidation;
using Karne.Application.Abstractions;
using Karne.Domain.Common;

namespace Karne.Application.Identity;

[AllowAnonymousRequest]
public sealed record Login(string Email, string Password) : ICommand<SessionResult>
{
    public override string ToString() => $"Login {{ Email = {Email} }}";
}

internal sealed class LoginValidator : AbstractValidator<Login>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("E-posta adresinizi girin.");
        RuleFor(x => x.Password).NotEmpty().WithMessage("Parolanızı girin.");
    }
}

internal sealed class LoginHandler(ICredentialStore store, IPasswordHasher hasher, ITokenService tokens, TimeProvider clock)
    : IRequestHandler<Login, SessionResult>
{
    public async Task<Result<SessionResult>> Handle(Login request, CancellationToken cancellationToken)
    {
        var email = Email.Create(request.Email);
        var user = email.IsSuccess
            ? await store.FindUserByEmailAsync(email.Value.Value, cancellationToken).ConfigureAwait(false)
            : null;

        // Kayıtlı olmayan e-postada da doğrulama yapılır: yanıt süresi hesabın varlığını sızdırmaz.
        var verified = hasher.Verify(user?.PasswordHash ?? hasher.DummyHash, request.Password);
        if (user is null || !verified)
        {
            return IdentityErrors.InvalidCredentials;
        }

        var session = SessionIssuer.Issue(user, Guid.CreateVersion7(), store, tokens, clock.GetUtcNow());
        await store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return session;
    }
}
