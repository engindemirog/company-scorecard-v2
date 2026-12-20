using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Karne.Api.Http;

/// <summary>
/// İstemcinin ürettiği `X-Request-Id` iz ve log kaydına bağlanır: sunucuya hiç ulaşmayan ya da JSON dönmeyen hatada
/// ekrandaki destek kodu bu kimliktir (spec 0001, AC-9; review 1 M-3). Biçim dışı değer yok sayılır.
/// </summary>
internal static partial class RequestId
{
    public const string Header = "X-Request-Id";
    public const string Tag = "karne.request_id";

    [GeneratedRegex("^[A-Za-z0-9-]{8,64}$")]
    private static partial Regex Valid();

    public static IApplicationBuilder UseKarneRequestId(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var id = context.Request.Headers[Header].ToString();
            if (!Valid().IsMatch(id))
            {
                await next(context).ConfigureAwait(false);
                return;
            }

            Activity.Current?.SetTag(Tag, id);
            var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Karne.Request");
            using (logger.BeginScope(new Dictionary<string, object> { [Tag] = id }))
            {
                await next(context).ConfigureAwait(false);
            }
        });
}
