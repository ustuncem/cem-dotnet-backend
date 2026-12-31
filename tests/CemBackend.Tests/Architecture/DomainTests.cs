using CemBackend.Domain.Notes;
using CemBackend.SharedKernel;
using Xunit;

namespace CemBackend.Tests.Architecture;

public sealed class DomainTests
{
    [Fact]
    public void EventsAreSealedAndFollowTheFeatureNamingConvention()
    {
        var events = new[] { typeof(Note).Assembly, typeof(Entity).Assembly }
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => !type.IsAbstract && typeof(IDomainEvent).IsAssignableFrom(type));
        Assert.NotEmpty(events);
        foreach (var type in events)
        {
            Assert.True(type.IsSealed, type.Name);
            Assert.EndsWith("DomainEvent", type.Name, StringComparison.Ordinal);
            Assert.EndsWith(".Events", type.Namespace, StringComparison.Ordinal);
        }
    }
}
