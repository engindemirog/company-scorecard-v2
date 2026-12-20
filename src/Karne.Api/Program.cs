using System.Diagnostics;
using System.Text.Json.Serialization;
using Karne.Api.Endpoints;
using Karne.Api.Http;
using Karne.Application;
using Karne.Application.Abstractions;
using Karne.Application.Pipeline;
using Karne.Infrastructure;
using Karne.Infrastructure.Identity;
using Karne.Infrastructure.Persistence;
using Karne.Infrastructure.Seed;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication().AddInfrastructure(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((o, jwt) =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Value.Issuer,
            ValidAudience = jwt.Value.Audience,
            IssuerSigningKey = jwt.Value.Key(),
            ClockSkew = TimeSpan.FromSeconds(30),
        };
        o.Events = new JwtBearerEvents
        {
            // Çıkış yapılmış ya da iptal edilmiş oturumun erişim token'ı da geçersizdir (spec 0001, R-5).
            OnTokenValidated = async ctx =>
            {
                var sid = ctx.Principal?.FindFirst(KarneClaims.Session)?.Value;
                var store = ctx.HttpContext.RequestServices.GetRequiredService<ICredentialStore>();
                if (!Guid.TryParse(sid, out var session) || !await store.IsSessionActiveAsync(session, ctx.HttpContext.RequestAborted).ConfigureAwait(false))
                {
                    ctx.Fail("Oturum geçersiz.");
                }
            },
        };
    });

builder.Services.AddOpenTelemetry().WithTracing(t =>
{
    t.AddSource(Telemetry.SourceName).AddAspNetCoreInstrumentation();
    if (!string.IsNullOrEmpty(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
    {
        t.AddOtlpExporter();
    }
});

var app = builder.Build();

if (args.Contains("migrate") || args.Contains("seed"))
{
    await using (var scope = app.Services.CreateAsyncScope())
    {
        await scope.ServiceProvider.GetRequiredService<KarneDbContext>().Database.MigrateAsync().ConfigureAwait(false);
    }

    if (args.Contains("seed"))
    {
        // Seed yalnız geliştirme ortamında (spec 0001, R-10; review 1 L-3).
        if (!app.Environment.IsDevelopment())
        {
            throw new InvalidOperationException("seed yalnız Development ortamında çalışır.");
        }

        await DevSeeder.SeedAsync(app.Services, Environment.GetEnvironmentVariable(DevSeeder.PasswordVariable), CancellationToken.None).ConfigureAwait(false);
    }

    return;
}

// İstek kimliği önce: hata işleyicinin log kaydı da onun kapsamında (review 1, M-3).
app.UseKarneRequestId();

// Beklenmedik hata: genel mesaj + traceId; yığın izi ve iç ayrıntı yanıtta yok (spec 0001, AC-9).
app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Karne.Unhandled");
    var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    Log.Unhandled(logger, error);
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await Results.Problem(
        title: "Beklenmeyen bir hata oluştu.",
        statusCode: StatusCodes.Status500InternalServerError,
        extensions: new Dictionary<string, object?>
        {
            ["code"] = "unexpected",
            ["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier,
        }).ExecuteAsync(context).ConfigureAwait(false);
}));
app.UseKarneSecurityHeaders(hsts: !app.Environment.IsDevelopment());
app.UseAuthentication();

app.MapAuth();
app.MapIdentity();
app.MapScorecard();
app.MapOrganizations();

await app.RunAsync().ConfigureAwait(false);

/// <summary>WebApplicationFactory ve mimari testleri için giriş noktası.</summary>
public partial class Program;

internal static partial class Log
{
    [LoggerMessage(Level = LogLevel.Error, Message = "Beklenmeyen hata")]
    public static partial void Unhandled(ILogger logger, Exception? exception);
}
