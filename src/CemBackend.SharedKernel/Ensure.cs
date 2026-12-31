using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace CemBackend.SharedKernel;

public static class Ensure
{
    public static void NotNull([NotNull] object? value, [CallerArgumentExpression(nameof(value))] string? name = null) =>
        ArgumentNullException.ThrowIfNull(value, name);

    public static void NotNullOrEmpty([NotNull] string? value, [CallerArgumentExpression(nameof(value))] string? name = null) =>
        ArgumentException.ThrowIfNullOrEmpty(value, name);

    public static void GreaterThanZero(decimal value, [CallerArgumentExpression(nameof(value))] string? name = null) =>
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value, name);

    public static void StartDatePrecedesEndDate(DateTime start, DateTime end,
        [CallerArgumentExpression(nameof(end))] string? name = null) =>
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(end, start, name);
}
