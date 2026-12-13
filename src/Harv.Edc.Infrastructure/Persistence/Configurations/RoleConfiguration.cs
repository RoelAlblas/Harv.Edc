using Harv.Edc.Domain.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles");
        builder.HasKey(role => role.Id);
        builder.Property(role => role.Name).IsRequired().HasMaxLength(100);
        builder.HasIndex(role => role.Name).IsUnique().HasDatabaseName("UX_Roles_Name");
        builder.Property(role => role.Description).IsRequired().HasMaxLength(500);
        builder.Property(role => role.IsSystemRole).IsRequired();
        builder.Property(role => role.CreatedAtUtc).IsRequired();
    }
}
