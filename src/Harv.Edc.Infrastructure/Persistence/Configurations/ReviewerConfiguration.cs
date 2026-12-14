using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Reviews;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class ReviewerConfiguration : IEntityTypeConfiguration<Reviewer>
{
    public void Configure(EntityTypeBuilder<Reviewer> builder)
    {
        builder.ToTable("Reviewers");
        builder.HasKey(reviewer => reviewer.Id);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(reviewer => reviewer.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(reviewer => new { reviewer.ReviewId, reviewer.EmployeeId })
            .IsUnique()
            .HasDatabaseName("UX_Reviewers_ReviewId_EmployeeId");

        builder.Property(reviewer => reviewer.Decision)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(reviewer => reviewer.DecidedDate);
    }
}
