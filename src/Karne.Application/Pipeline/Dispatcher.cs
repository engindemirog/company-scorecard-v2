using System.Reflection;
using Karne.Application.Abstractions;
using Karne.Domain.Common;
using Microsoft.Extensions.DependencyInjection;

namespace Karne.Application.Pipeline;

/// <summary>Kendi CQRS dispatcher'ımız (MediatR yok — ticari lisans, ADR 0001).</summary>
public sealed class Dispatcher(IServiceProvider services) : IDispatcher
{
    private static readonly MethodInfo SendCoreMethod =
        typeof(Dispatcher).GetMethod(nameof(SendCore), BindingFlags.NonPublic | BindingFlags.Instance)!;

    public Task<Result<TResponse>> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var method = SendCoreMethod.MakeGenericMethod(request.GetType(), typeof(TResponse));
        return (Task<Result<TResponse>>)method.Invoke(this, [request, cancellationToken])!;
    }

    private Task<Result<TResponse>> SendCore<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken)
        where TRequest : IRequest<TResponse>
    {
        var handler = services.GetRequiredService<IRequestHandler<TRequest, TResponse>>();
        var behaviors = services.GetServices<IPipelineBehavior<TRequest, TResponse>>().ToArray();

        Func<Task<Result<TResponse>>> next = () => handler.Handle(request, cancellationToken);
        for (var i = behaviors.Length - 1; i >= 0; i--)
        {
            var behavior = behaviors[i];
            var inner = next;
            next = () => behavior.Handle(request, inner, cancellationToken);
        }

        return next();
    }
}
