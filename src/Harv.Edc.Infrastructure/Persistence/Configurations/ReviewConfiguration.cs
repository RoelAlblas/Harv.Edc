using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Reviews;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.ToTable("Reviews");
        builder.HasKey(review => review.Id);

        builder.HasOne<Revision>()
            .WithMany()
            .HasForeignKey(review => review.RevisionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(review => review.StartedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(review => review.RevisionId)
            .IsUnique()
            .HasFilter("[Status] = 'InProgress'")
            .HasDatabaseName("UX_Reviews_ActiveRevision");

        builder.Property(review => review.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(review => review.StartedDate).IsRequired();
        builder.Property(review => review.CompletedDate);
        builder.Property(review => review.DueDate);

        builder.HasMany(review => review.Reviewers)
            .WithOne()
            .HasForeignKey(reviewer => reviewer.ReviewId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(review => review.Comments)
            .WithOne()
            .HasForeignKey(comment => comment.ReviewId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(review => review.Reviewers).AutoInclude();
        builder.Navigation(review => review.Comments).AutoInclude();
    }
}
