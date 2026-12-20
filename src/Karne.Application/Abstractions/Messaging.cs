using Karne.Domain.Common;

namespace Karne.Application.Abstractions;

/// <summary>Bir komut ya da sorgu. Her istek bir yetki niteliği taşır (docs/architecture.md, kural 6).</summary>
public interface IRequest<TResponse>;

/// <summary>Durum değiştiren istek (CQRS komutu).</summary>
public interface ICommand<TResponse> : IRequest<TResponse>;

/// <summary>Salt okuyan istek (CQRS sorgusu).</summary>
public interface IQuery<TResponse> : IRequest<TResponse>;

public interface IRequestHandler<in TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<Result<TResponse>> Handle(TRequest request, CancellationToken cancellationToken);
}

/// <summary>Pipeline adımı: doğrulama → yetki → tenant → telemetri.</summary>
public interface IPipelineBehavior<in TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<Result<TResponse>> Handle(TRequest request, Func<Task<Result<TResponse>>> continuation, CancellationToken cancellationToken);
}

public interface IDispatcher
{
    Task<Result<TResponse>> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);
}
