namespace Karne.Domain.Common;

/// <summary>Beklenen hata türleri (docs/conventions.md, Error handling).</summary>
public enum ErrorKind
{
    Validation,
    NotFound,
    Unauthorized,
    Conflict,
}

/// <summary>Beklenen bir hata: makine kodu + kullanıcıya gösterilebilir Türkçe mesaj.</summary>
public sealed record DomainError(ErrorKind Kind, string Code, string Message);

/// <summary>Değer döndürmeyen işlemin sonucu.</summary>
public class Result
{
    protected Result(DomainError? error) => Error = error;

    public DomainError? Error { get; }

    public bool IsSuccess => Error is null;

    public static Result Success() => new(null);

    public static Result Failure(DomainError error) => new(error);
}

/// <summary>Değer döndüren işlemin sonucu; exception yerine kullanılır.</summary>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T value)
        : base(null) => _value = value;

    private Result(DomainError error)
        : base(error) => _value = default;

    public T Value => IsSuccess ? _value! : throw new InvalidOperationException("Başarısız sonucun değeri okunamaz.");

    public static Result<T> Success(T value) => new(value);

    public static new Result<T> Failure(DomainError error) => new(error);

    public static implicit operator Result<T>(DomainError error) => new(error);

    public static implicit operator Result<T>(T value) => new(value);
}
