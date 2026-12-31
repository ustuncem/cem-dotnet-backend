namespace CemBackend.SharedKernel;

public sealed record ValidationError : DomainError
{
    public ValidationError(IEnumerable<DomainError> errors)
        : base("validation_failed", "One or more validation errors occurred.", ErrorType.Validation)
    {
        Errors = errors.ToArray();
        if (Errors.Count == 0 || Errors.Contains(None))
            throw new ArgumentException("Expected at least one error and no successes.", nameof(errors));
    }

    public IReadOnlyList<DomainError> Errors { get; }

    public static ValidationError FromResults(IEnumerable<Result> results) =>
        new(results.Where(result => result.IsFailure).Select(result => result.Error));
}
