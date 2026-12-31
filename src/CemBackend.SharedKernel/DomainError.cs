namespace CemBackend.SharedKernel;

public record DomainError(string Code, string Description, ErrorType Type)
{
    public static readonly DomainError None = new(string.Empty, string.Empty, ErrorType.Failure);
    public static readonly DomainError NullValue = Failure("General.Null", "A value is required.");

    public static DomainError Failure(string code, string description) => new(code, description, ErrorType.Failure);
    public static DomainError Validation(string code, string description) => new(code, description, ErrorType.Validation);
    public static DomainError NotFound(string code, string description) => new(code, description, ErrorType.NotFound);
    public static DomainError Conflict(string code, string description) => new(code, description, ErrorType.Conflict);
    public static DomainError Problem(string code, string description) => new(code, description, ErrorType.Problem);
}
