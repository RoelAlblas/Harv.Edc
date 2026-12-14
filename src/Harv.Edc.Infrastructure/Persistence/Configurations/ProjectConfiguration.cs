using Harv.Edc.Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("Projects");
        builder.HasKey(project => project.Id);

        builder.Property(project => project.ProjectNumber)
            .IsRequired()
            .HasMaxLength(450)
            .UseCollation("Latin1_General_100_CS_AS");

        builder.HasIndex(project => project.ProjectNumber)
            .IsUnique()
            .HasDatabaseName("UX_Projects_ProjectNumber");

        builder.Property(project => project.Name).IsRequired();
        builder.Property(project => project.Description).IsRequired();

        builder.HasOne(project => project.Owner)
            .WithMany()
            .HasForeignKey(project => project.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(project => project.Owner).AutoInclude();
    }
}
