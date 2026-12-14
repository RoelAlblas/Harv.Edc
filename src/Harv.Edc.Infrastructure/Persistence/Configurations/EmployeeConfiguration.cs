using Harv.Edc.Domain.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employees");
        builder.HasKey(employee => employee.Id);

        builder.Property(employee => employee.EmployeeNumber)
            .IsRequired()
            .HasMaxLength(450)
            .UseCollation("Latin1_General_100_CS_AS");

        builder.HasIndex(employee => employee.EmployeeNumber)
            .IsUnique()
            .HasDatabaseName("UX_Employees_EmployeeNumber");

        builder.Property(employee => employee.Name).IsRequired();

        builder.HasOne(employee => employee.User)
            .WithMany()
            .HasForeignKey(employee => employee.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(employee => employee.User).AutoInclude();
    }
}
