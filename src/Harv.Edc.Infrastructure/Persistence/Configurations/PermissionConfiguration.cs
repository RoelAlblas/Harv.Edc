using Harv.Edc.Domain.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("Permissions");
        builder.HasKey(permission => permission.Id);
        builder.Property(permission => permission.Key).IsRequired().HasMaxLength(200);
        builder.HasIndex(permission => permission.Key).IsUnique().HasDatabaseName("UX_Permissions_Key");
        builder.Property(permission => permission.Description).IsRequired().HasMaxLength(500);
        builder.Property(permission => permission.CreatedAtUtc).IsRequired();
    }
}
