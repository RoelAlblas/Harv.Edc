using Harv.Edc.Domain.Compliance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class AuditRecordConfiguration : IEntityTypeConfiguration<AuditRecord>
{
    public void Configure(EntityTypeBuilder<AuditRecord> builder)
    {
        builder.ToTable("AuditRecords");
        builder.HasKey(record => record.Id);

        builder.Property(record => record.EventType).IsRequired().HasMaxLength(200);
        builder.Property(record => record.SubjectId);
        builder.Property(record => record.Payload).IsRequired();
        builder.Property(record => record.OccurredAt).IsRequired();

        builder.HasIndex(record => record.SubjectId)
            .HasDatabaseName("IX_AuditRecords_SubjectId");
        builder.HasIndex(record => record.OccurredAt)
            .HasDatabaseName("IX_AuditRecords_OccurredAt");
    }
}
