using Harv.Edc.Domain.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class RevisionConfiguration : IEntityTypeConfiguration<Revision>
{
    public void Configure(EntityTypeBuilder<Revision> builder)
    {
        builder.ToTable("Revisions");
        builder.HasKey(revision => revision.Id);

        builder.Property(revision => revision.RevisionNumber)
            .IsRequired()
            .HasMaxLength(450)
            .UseCollation("Latin1_General_100_CS_AS");

        builder.HasIndex(revision => new { revision.ControlledDocumentId, revision.RevisionNumber })
            .IsUnique()
            .HasDatabaseName("UX_Revisions_DocumentId_RevisionNumber");

        builder.Property(revision => revision.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(revision => revision.FileReference).IsRequired();
        builder.Property(revision => revision.CreatedDate).IsRequired();
        builder.Property(revision => revision.ReleasedDate);
        builder.Property(revision => revision.EffectiveDate);
        builder.Property(revision => revision.ArchivedDate);
        builder.Property(revision => revision.ObsoletedDate);
        builder.Property(revision => revision.ChangeReason).HasMaxLength(500);
        builder.Property(revision => revision.CancelledReason).HasMaxLength(500);
        builder.Property(revision => revision.Metadata);

        builder.HasOne(revision => revision.Owner)
            .WithMany()
            .HasForeignKey(revision => revision.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Revision>()
            .WithMany()
            .HasForeignKey(revision => revision.ReplacesRevisionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
