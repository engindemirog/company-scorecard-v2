using Karne.Api.Http;
using Karne.Application.Abstractions;
using Karne.Application.Identity;
using Karne.Domain.Common;

namespace Karne.Api.Endpoints;

internal static class AuthEndpoints
{
    public const string RefreshCookie = "karne_refresh";
    public const string CsrfHeader = "X-Requested-With";

    private static readonly DomainError MissingCsrfHeader =
        new(ErrorKind.Validation, "csrf.header_required", "İstek reddedildi.");

    public sealed record LoginBody(string? Email, string? Password);

    public sealed record AccessResponse(string AccessToken, DateTimeOffset ExpiresAt);

    public static void MapAuth(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth");

        auth.MapPost("/login", async (LoginBody body, IDispatcher dispatcher, HttpContext http, CancellationToken ct) =>
            Issue(await dispatcher.Send(new Login(body.Email ?? string.Empty, body.Password ?? string.Empty), ct).ConfigureAwait(false), http));

        // Çerezli uçlar ek başlık ister: SameSite=Strict ile birlikte CSRF'e kapalı (plan 0001, Risk 3).
        auth.MapPost("/refresh", async (IDispatcher dispatcher, HttpContext http, CancellationToken ct) =>
        {
            if (!http.Request.Headers.ContainsKey(CsrfHeader))
            {
                return ResultHttp.Problem(MissingCsrfHeader, http);
            }

            var result = await dispatcher.Send(new Refresh(http.Request.Cookies[RefreshCookie]), ct).ConfigureAwait(false);
            if (!result.IsSuccess)
            {
                http.Response.Cookies.Delete(RefreshCookie, CookieOptions(http, DateTimeOffset.UnixEpoch));
            }

            return Issue(result, http);
        });

        auth.MapPost("/logout", async (IDispatcher dispatcher, HttpContext http, CancellationToken ct) =>
        {
            if (!http.Request.Headers.ContainsKey(CsrfHeader))
            {
                return ResultHttp.Problem(MissingCsrfHeader, http);
            }

            await dispatcher.Send(new Logout(http.Request.Cookies[RefreshCookie]), ct).ConfigureAwait(false);
            http.Response.Cookies.Delete(RefreshCookie, CookieOptions(http, DateTimeOffset.UnixEpoch));
            return Results.NoContent();
        });
    }

    private static IResult Issue(Result<SessionResult> result, HttpContext http)
    {
        if (!result.IsSuccess)
        {
            return ResultHttp.Problem(result.Error!, http);
        }

        var session = result.Value;
        http.Response.Cookies.Append(RefreshCookie, session.Refresh.Raw, CookieOptions(http, session.Refresh.ExpiresAt));
        return TypedResults.Ok(new AccessResponse(session.Access.Value, session.Access.ExpiresAt));
    }

    private static CookieOptions CookieOptions(HttpContext http, DateTimeOffset expires) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/api/auth",
        Expires = expires,
        IsEssential = true,
    };
}
