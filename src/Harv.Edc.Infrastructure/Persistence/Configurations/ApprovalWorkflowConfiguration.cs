using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class ApprovalWorkflowConfiguration : IEntityTypeConfiguration<ApprovalWorkflow>
{
    public void Configure(EntityTypeBuilder<ApprovalWorkflow> builder)
    {
        builder.ToTable("ApprovalWorkflows");
        builder.HasKey(workflow => workflow.Id);

        builder.HasOne<ApprovalRoute>()
            .WithMany()
            .HasForeignKey(workflow => workflow.RouteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(workflow => workflow.StartedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(workflow => new { workflow.SubjectType, workflow.SubjectId })
            .IsUnique()
            .HasFilter("[Status] = 'InProgress'")
            .HasDatabaseName("UX_ApprovalWorkflows_ActiveSubject");

        builder.Property(workflow => workflow.SubjectType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);
        builder.Property(workflow => workflow.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);
        builder.Property(workflow => workflow.StartedDate).IsRequired();
        builder.Property(workflow => workflow.CompletedDate);

        builder.HasMany(workflow => workflow.Steps)
            .WithOne()
            .HasForeignKey(step => step.WorkflowId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(workflow => workflow.Steps)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}
