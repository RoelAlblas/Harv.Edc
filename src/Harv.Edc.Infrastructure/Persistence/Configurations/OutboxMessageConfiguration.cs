using Harv.Edc.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("OutboxMessages");
        builder.HasKey(message => message.Id);

        builder.Property(message => message.Type).IsRequired().HasMaxLength(500);
        builder.Property(message => message.Content).IsRequired();
        builder.Property(message => message.OccurredOnUtc).IsRequired();
        builder.Property(message => message.ProcessedOnUtc);
        builder.Property(message => message.Error).HasMaxLength(2000);

        builder.HasIndex(message => new { message.ProcessedOnUtc, message.OccurredOnUtc })
            .HasDatabaseName("IX_OutboxMessages_Unprocessed");
    }
}
