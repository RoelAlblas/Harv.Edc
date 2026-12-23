using Harv.Edc.Domain.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class ControlledDocumentConfiguration : IEntityTypeConfiguration<ControlledDocument>
{
    public void Configure(EntityTypeBuilder<ControlledDocument> builder)
    {
        builder.ToTable("ControlledDocuments");
        builder.HasKey(document => document.Id);

        builder.Property(document => document.DocumentNumber)
            .IsRequired()
            .HasMaxLength(450)
            .UseCollation("Latin1_General_100_CS_AS");

        builder.HasIndex(document => document.DocumentNumber)
            .IsUnique()
            .HasDatabaseName("UX_ControlledDocuments_DocumentNumber");

        builder.Property(document => document.Title).IsRequired();
        builder.Property(document => document.Classification).IsRequired().HasMaxLength(100);
        builder.Property(document => document.Origin).IsRequired().HasMaxLength(100);
        builder.Property(document => document.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);
        builder.Property(document => document.NextReviewDate);
        builder.Property(document => document.RetentionDays);

        builder.HasOne<Harv.Edc.Domain.Approvals.ApprovalRoute>()
            .WithMany()
            .HasForeignKey(document => document.ApprovalRouteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(document => document.Project)
            .WithMany()
            .HasForeignKey(document => document.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(document => document.Owner)
            .WithMany()
            .HasForeignKey(document => document.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(document => document.Revisions)
            .WithOne()
            .HasForeignKey(revision => revision.ControlledDocumentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(document => document.Project).AutoInclude();
        builder.Navigation(document => document.Owner).AutoInclude();
        builder.Navigation(document => document.Revisions)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}
