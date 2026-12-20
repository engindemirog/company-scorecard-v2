using System.Diagnostics;
using System.Reflection;
using FluentValidation;
using Karne.Application.Abstractions;
using Karne.Domain.Common;

namespace Karne.Application.Pipeline;

public static class Errors
{
    public static readonly DomainError Unauthenticated = new(ErrorKind.Unauthorized, "auth.required", "Oturum açmanız gerekiyor.");

    /// <summary>Yetkisiz erişim, kayıt yokmuş gibi yanıtlanır (docs/conventions.md: 404, varlık sızdırılmaz).</summary>
    public static readonly DomainError NotFound = new(ErrorKind.NotFound, "not_found", "Kayıt bulunamadı.");
}

/// <summary>1. adım: FluentValidation doğrulayıcıları.</summary>
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<Result<TResponse>> Handle(TRequest request, Func<Task<Result<TResponse>>> continuation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(continuation);
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            if (!result.IsValid)
            {
                return new DomainError(ErrorKind.Validation, "validation", result.Errors[0].ErrorMessage);
            }
        }

        return await continuation().ConfigureAwait(false);
    }
}

/// <summary>2. adım: varsayılan reddetme — nitelik yoksa istek çalışmaz.</summary>
public sealed class AuthorizationBehavior<TRequest, TResponse>(ICurrentUser user) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public Task<Result<TResponse>> Handle(TRequest request, Func<Task<Result<TResponse>>> continuation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(continuation);
        var type = typeof(TRequest);
        if (type.GetCustomAttribute<AllowAnonymousRequestAttribute>() is not null)
        {
            return continuation();
        }

        var requires = type.GetCustomAttribute<RequiresRoleAttribute>()
            ?? throw new InvalidOperationException($"{type.Name} yetki niteliği taşımıyor (varsayılan reddetme).");

        if (!user.IsAuthenticated)
        {
            return Task.FromResult<Result<TResponse>>(Errors.Unauthenticated);
        }

        return requires.Roles.Contains(user.Role)
            ? continuation()
            : Task.FromResult<Result<TResponse>>(Errors.NotFound);
    }
}

/// <summary>3. adım: kiracı bağlamı yalnızca kimlik bilgisinden kurulur.</summary>
public sealed class TenantBehavior<TRequest, TResponse>(ICurrentUser user, ITenantContext tenant) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public Task<Result<TResponse>> Handle(TRequest request, Func<Task<Result<TResponse>>> continuation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(continuation);
        if (user.IsAuthenticated)
        {
            tenant.Bind(user.TenantId);
        }

        return continuation();
    }
}

/// <summary>4. adım: her komut/sorgu için bir OpenTelemetry izi.</summary>
public sealed class TelemetryBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<Result<TResponse>> Handle(TRequest request, Func<Task<Result<TResponse>>> continuation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(continuation);
        using var activity = Telemetry.Source.StartActivity(typeof(TRequest).Name);
        var result = await continuation().ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            activity?.SetStatus(ActivityStatusCode.Error, result.Error!.Code);
        }

        return result;
    }
}

public static class Telemetry
{
    public const string SourceName = "Karne.Application";

    public static readonly ActivitySource Source = new(SourceName);
}
