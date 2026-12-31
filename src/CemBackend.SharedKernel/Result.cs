namespace CemBackend.SharedKernel;

public class Result
{
    private protected Result(DomainError error) => Error = error;

    public DomainError Error { get; }
    public bool IsSuccess => Error == DomainError.None;
    public bool IsFailure => !IsSuccess;

    public static Result Success() => new(DomainError.None);
    public static Result<T> Success<T>(T value) =>
        value is null ? Failure<T>(DomainError.NullValue) : new(value, DomainError.None);

    public static Result Failure(DomainError error) => new(RequireError(error));
    public static Result<T> Failure<T>(DomainError error) => new(default, RequireError(error));

    private static DomainError RequireError(DomainError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        ArgumentException.ThrowIfNullOrWhiteSpace(error.Code);
        return error;
    }
}

public sealed class Result<T> : Result
{
    private readonly T? value;

    internal Result(T? value, DomainError error) : base(error) => this.value = value;

    public T Value => IsSuccess ? value! : throw new InvalidOperationException("A failed result has no value.");
}
