using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class ApprovalRouteAssigneeConfiguration : IEntityTypeConfiguration<ApprovalRouteAssignee>
{
    public void Configure(EntityTypeBuilder<ApprovalRouteAssignee> builder)
    {
        builder.ToTable("ApprovalRouteAssignees");
        builder.HasKey(assignee => assignee.Id);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(assignee => assignee.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(assignee => assignee.Kind)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);
    }
}
