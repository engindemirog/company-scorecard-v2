namespace Karne.Api.Http;

/// <summary>docs/security.md, Input &amp; output: güvenlik başlıkları her yanıtta.</summary>
internal static class SecurityHeaders
{
    public static IApplicationBuilder UseKarneSecurityHeaders(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var h = context.Response.Headers;
            h["X-Content-Type-Options"] = "nosniff";
            h["Referrer-Policy"] = "no-referrer";
            h["Content-Security-Policy"] = "default-src 'self'; frame-ancestors 'none'; object-src 'none'; base-uri 'none'";
            h["X-Frame-Options"] = "DENY";
            await next(context).ConfigureAwait(false);
        });
}
