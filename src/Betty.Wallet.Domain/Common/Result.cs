namespace Betty.Wallet.Domain.Common;

/// <summary>Outcome of an operation that can fail for an expected reason. Exceptions are reserved for the unexpected.</summary>
public sealed class Result<T>
{
    private readonly T? _value;
    private readonly Error? _error;

    private Result(T? value, Error? error)
    {
        _value = value;
        _error = error;
    }

    public bool IsSuccess => _error is null;

    public T Value => IsSuccess ? _value! : throw new InvalidOperationException($"Failed result has no value: {_error}");

    public Error Error => _error ?? throw new InvalidOperationException("Successful result has no error.");

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Error error) => new(default, error);
}
