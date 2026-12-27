namespace Protocolai.Domain.Common;

/// <summary>Resultado de uma operação que pode falhar de forma esperada, sem usar exceções como fluxo.</summary>
/// <example><c>if (complaint.Resolve(now) is { IsFailure: true } failure) return failure.Error;</c></example>
public class Result
{
    private static readonly Result SuccessInstance = new(null);
    private readonly Error? _error;

    protected Result(Error? error) => _error = error;

    public bool IsSuccess => _error is null;

    public bool IsFailure => !IsSuccess;

    public Error Error => _error ?? throw new InvalidOperationException("Um resultado de sucesso não tem erro.");

    public static Result Success() => SuccessInstance;

    public static implicit operator Result(Error error) => new(error);
}

/// <inheritdoc />
public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T? value, Error? error)
        : base(error) => _value = value;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Resultado com falha não tem valor: {Error.Code}.");

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Error error) => new(default, error);
}