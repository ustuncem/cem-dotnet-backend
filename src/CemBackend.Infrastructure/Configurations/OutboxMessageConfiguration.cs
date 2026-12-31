using CemBackend.Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CemBackend.Infrastructure.Configurations;

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasKey(message => message.Id);
        builder.Property(message => message.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(message => message.OccurredOnUtc).HasColumnName("occurred_on_utc");
        builder.Property(message => message.EventType).HasColumnName("event_type");
        builder.Property(message => message.Content).HasColumnName("content").HasColumnType("jsonb");
        builder.Property(message => message.ProcessedOnUtc).HasColumnName("processed_on_utc");
        builder.Property(message => message.NextAttemptUtc).HasColumnName("next_attempt_utc");
        builder.Property(message => message.Attempts).HasColumnName("attempts");
        builder.Property(message => message.Error).HasColumnName("error");
        builder.HasIndex(message => new { message.NextAttemptUtc, message.Id })
            .HasFilter("next_attempt_utc IS NOT NULL");
    }
}
