using CemBackend.Application.Abstractions.Data;
using CemBackend.Infrastructure.Outbox;
using CemBackend.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace CemBackend.Infrastructure;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, IDateTimeProvider clock)
    : DbContext(options), IUnitOfWork
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }

    async Task<int> IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyException(exception);
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        StageEvents();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        StageEvents();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void StageEvents()
    {
        var sources = ChangeTracker.Entries<Entity>().Select(entry => entry.Entity)
            .Where(entity => entity.GetDomainEvents().Count > 0).ToArray();
        if (sources.Length == 0)
            return;

        var now = clock.UtcNow;
        var messages = sources.SelectMany(entity => entity.GetDomainEvents())
            .Select(domainEvent => OutboxMessage.Create(domainEvent, now)).ToArray();
        AddRange(messages);
        // After a failed save EF retains the added messages for a retry in this context.
        foreach (var source in sources)
            source.ClearDomainEvents();
    }
}
