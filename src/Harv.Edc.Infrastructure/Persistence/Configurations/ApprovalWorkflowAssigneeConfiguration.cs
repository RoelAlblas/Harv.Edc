using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class ApprovalWorkflowAssigneeConfiguration : IEntityTypeConfiguration<ApprovalWorkflowAssignee>
{
    public void Configure(EntityTypeBuilder<ApprovalWorkflowAssignee> builder)
    {
        builder.ToTable("ApprovalWorkflowAssignees");
        builder.HasKey(assignee => assignee.Id);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(assignee => assignee.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(assignee => new { assignee.StepId, assignee.EmployeeId })
            .IsUnique()
            .HasDatabaseName("UX_ApprovalWorkflowAssignees_StepId_EmployeeId");
    }
}
