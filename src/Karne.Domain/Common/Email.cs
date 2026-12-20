namespace Karne.Domain.Common;

/// <summary>
/// Normalleştirilmiş e-posta: baştaki/sondaki boşluklar atılır, küçük harfe çevrilir
/// (spec 0001, R-3). Karşılaştırma bu değer üzerinden yapılır.
/// </summary>
public sealed record Email
{
    private Email(string value) => Value = value;

    public string Value { get; }

    public static Result<Email> Create(string? raw)
    {
        var value = (raw ?? string.Empty).Trim().ToLowerInvariant();
        var at = value.IndexOf('@', StringComparison.Ordinal);
        var valid = value.Length is > 2 and <= 254
            && at > 0
            && at == value.LastIndexOf('@')
            && at < value.Length - 1
            && !value.Any(char.IsWhiteSpace);

        return valid
            ? Result<Email>.Success(new Email(value))
            : new DomainError(ErrorKind.Validation, "email.invalid", "Geçerli bir e-posta adresi girin.");
    }

    public override string ToString() => Value;
}
