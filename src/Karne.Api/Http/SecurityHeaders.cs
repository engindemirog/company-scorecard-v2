namespace Karne.Api.Http;

/// <summary>docs/security.md, Input &amp; output: güvenlik başlıkları her yanıtta; HSTS Development dışında HTTPS'te.</summary>
internal static class SecurityHeaders
{
    public const string Hsts = "max-age=31536000; includeSubDomains";

    public static IApplicationBuilder UseKarneSecurityHeaders(this IApplicationBuilder app, bool hsts) =>
        app.Use(async (context, next) =>
        {
            var h = context.Response.Headers;
            h["X-Content-Type-Options"] = "nosniff";
            h["Referrer-Policy"] = "no-referrer";
            h["Content-Security-Policy"] = "default-src 'self'; frame-ancestors 'none'; object-src 'none'; base-uri 'none'";
            h["X-Frame-Options"] = "DENY";
            if (hsts && context.Request.IsHttps)
            {
                h["Strict-Transport-Security"] = Hsts;
            }

            await next(context).ConfigureAwait(false);
        });
}
