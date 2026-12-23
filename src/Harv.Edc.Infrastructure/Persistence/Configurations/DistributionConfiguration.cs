using Harv.Edc.Domain.Distributions;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class DistributionConfiguration : IEntityTypeConfiguration<Distribution>
{
    public void Configure(EntityTypeBuilder<Distribution> builder)
    {
        builder.ToTable("Distributions");
        builder.HasKey(distribution => distribution.Id);

        builder.HasOne<Revision>()
            .WithMany()
            .HasForeignKey(distribution => distribution.RevisionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(distribution => distribution.DistributedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(distribution => distribution.DistributedDate).IsRequired();
        builder.Property(distribution => distribution.Note);

        builder.HasMany(distribution => distribution.Recipients)
            .WithOne()
            .HasForeignKey(recipient => recipient.DistributionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(distribution => distribution.Recipients)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}
