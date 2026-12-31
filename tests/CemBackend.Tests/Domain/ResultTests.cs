using CemBackend.SharedKernel;
using Xunit;

namespace CemBackend.Tests.Domain;

public sealed class ResultTests
{
    [Fact]
    public void FailureNeedsAnErrorAndHasNoValue()
    {
        Assert.Throws<ArgumentException>(() => Result.Failure(DomainError.None));
        Assert.Throws<ArgumentNullException>(() => Result.Failure<int>(null!));
        var missing = Result.Success<string?>(null);
        Assert.Equal(DomainError.NullValue, missing.Error);
        Assert.Throws<InvalidOperationException>(() => missing.Value);
        Assert.Equal(0, Result.Success(0).Value);
    }

    [Fact]
    public void ValidationCollectsOnlyFailures()
    {
        var error = DomainError.Validation("title", "Required");
        var validation = ValidationError.FromResults([Result.Success(), Result.Failure(error)]);
        Assert.Equal(error, Assert.Single(validation.Errors));
        Assert.Throws<ArgumentException>(() => ValidationError.FromResults([Result.Success()]));
    }

    [Fact]
    public void GuardsRejectInvalidBoundaries()
    {
        Assert.Throws<ArgumentNullException>(() => Ensure.NotNull(null));
        Assert.Throws<ArgumentException>(() => Ensure.NotNullOrEmpty(""));
        Assert.Throws<ArgumentOutOfRangeException>(() => Ensure.GreaterThanZero(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Ensure.StartDatePrecedesEndDate(default, default));
    }
}
