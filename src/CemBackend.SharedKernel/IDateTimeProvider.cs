namespace CemBackend.SharedKernel;

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
