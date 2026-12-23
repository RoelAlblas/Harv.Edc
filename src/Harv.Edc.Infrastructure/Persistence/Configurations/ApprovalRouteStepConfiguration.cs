using Harv.Edc.Domain.Approvals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class ApprovalRouteStepConfiguration : IEntityTypeConfiguration<ApprovalRouteStep>
{
    public void Configure(EntityTypeBuilder<ApprovalRouteStep> builder)
    {
        builder.ToTable("ApprovalRouteSteps");
        builder.HasKey(step => step.Id);

        builder.HasIndex(step => new { step.RouteId, step.Order })
            .IsUnique()
            .HasDatabaseName("UX_ApprovalRouteSteps_RouteId_Order");

        builder.Property(step => step.Name).IsRequired().HasMaxLength(200);
        builder.Property(step => step.Kind)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);
        builder.Property(step => step.CompletionRule)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);
        builder.Property(step => step.OnRejection)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);
        builder.Property(step => step.ReturnToStepOrder);

        builder.HasMany(step => step.Assignees)
            .WithOne()
            .HasForeignKey(assignee => assignee.StepId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(step => step.Assignees)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}
