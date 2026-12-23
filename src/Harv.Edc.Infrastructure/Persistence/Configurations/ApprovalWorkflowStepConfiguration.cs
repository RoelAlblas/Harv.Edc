using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Reviews;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class ApprovalWorkflowStepConfiguration : IEntityTypeConfiguration<ApprovalWorkflowStep>
{
    public void Configure(EntityTypeBuilder<ApprovalWorkflowStep> builder)
    {
        builder.ToTable("ApprovalWorkflowSteps");
        builder.HasKey(step => step.Id);

        builder.HasOne<Review>()
            .WithMany()
            .HasForeignKey(step => step.ReviewId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(step => new { step.WorkflowId, step.Order })
            .IsUnique()
            .HasDatabaseName("UX_ApprovalWorkflowSteps_WorkflowId_Order");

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
        builder.Property(step => step.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.HasMany(step => step.Assignees)
            .WithOne()
            .HasForeignKey(assignee => assignee.StepId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(step => step.Assignees)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}
