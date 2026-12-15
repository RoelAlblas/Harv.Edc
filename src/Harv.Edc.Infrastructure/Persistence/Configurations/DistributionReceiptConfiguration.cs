using Harv.Edc.Domain.Distributions;
using Harv.Edc.Domain.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class DistributionReceiptConfiguration : IEntityTypeConfiguration<DistributionReceipt>
{
    public void Configure(EntityTypeBuilder<DistributionReceipt> builder)
    {
        builder.ToTable("DistributionReceipts");
        builder.HasKey(receipt => receipt.Id);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(receipt => receipt.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(receipt => new { receipt.DistributionId, receipt.EmployeeId })
            .IsUnique()
            .HasDatabaseName("UX_DistributionReceipts_DistributionId_EmployeeId");

        builder.Property(receipt => receipt.ConfirmedDate);
    }
}
