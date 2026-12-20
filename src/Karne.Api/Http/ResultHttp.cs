using System.Diagnostics;
using Karne.Domain.Common;

namespace Karne.Api.Http;

/// <summary>Result → HTTP. Hatalar RFC 9457 ProblemDetails; yalnız Türkçe mesaj, kod ve traceId (docs/conventions.md).</summary>
internal static class ResultHttp
{
    public static IResult ToHttp<T>(this Result<T> result, HttpContext http) =>
        result.IsSuccess ? TypedResults.Ok(result.Value) : Problem(result.Error!, http);

    public static IResult Problem(DomainError error, HttpContext http)
    {
        var status = error.Kind switch
        {
            ErrorKind.Validation => StatusCodes.Status400BadRequest,
            ErrorKind.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorKind.NotFound => StatusCodes.Status404NotFound,
            ErrorKind.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError,
        };

        return TypedResults.Problem(
            title: error.Message,
            statusCode: status,
            extensions: new Dictionary<string, object?>
            {
                ["code"] = error.Code,
                ["traceId"] = Activity.Current?.Id ?? http.TraceIdentifier,
            });
    }
}
