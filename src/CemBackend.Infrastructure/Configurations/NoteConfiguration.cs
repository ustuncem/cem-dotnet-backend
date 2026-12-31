using CemBackend.Domain.Notes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CemBackend.Infrastructure.Configurations;

internal sealed class NoteConfiguration : IEntityTypeConfiguration<Note>
{
    public void Configure(EntityTypeBuilder<Note> builder)
    {
        builder.ToTable("notes");
        builder.HasKey(note => note.Id);
        builder.Property(note => note.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(note => note.Title).HasColumnName("title").HasMaxLength(NoteTitle.MaxLength)
            .HasConversion(title => title.Value, value => NoteTitle.Create(value).Value);
        builder.Property(note => note.DueOn).HasColumnName("due_on");
        builder.Property(note => note.CreatedAtUtc).HasColumnName("created_at_utc");
        builder.Property(note => note.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(note => note.DeletedAtUtc).HasColumnName("deleted_at_utc");
        builder.Property<uint>("xmin").IsRowVersion();
        builder.HasQueryFilter(note => note.DeletedAtUtc == null);
    }
}
