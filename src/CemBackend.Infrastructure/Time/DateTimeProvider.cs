using CemBackend.SharedKernel;

namespace CemBackend.Infrastructure.Time;

internal sealed class DateTimeProvider(TimeProvider clock) : IDateTimeProvider
{
    public DateTime UtcNow => clock.GetUtcNow().UtcDateTime;
}
