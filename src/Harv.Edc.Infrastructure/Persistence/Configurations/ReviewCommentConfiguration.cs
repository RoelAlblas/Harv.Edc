using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Reviews;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class ReviewCommentConfiguration : IEntityTypeConfiguration<ReviewComment>
{
    public void Configure(EntityTypeBuilder<ReviewComment> builder)
    {
        builder.ToTable("ReviewComments");
        builder.HasKey(comment => comment.Id);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(comment => comment.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(comment => comment.ClosedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(comment => comment.Text)
            .IsRequired()
            .HasMaxLength(4000);

        builder.Property(comment => comment.Anchor)
            .HasMaxLength(200);

        builder.HasOne<ReviewComment>()
            .WithMany()
            .HasForeignKey(comment => comment.ParentCommentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(comment => comment.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(comment => comment.CreatedDate).IsRequired();
        builder.Property(comment => comment.ClosedDate);
    }
}
