using Harv.Edc.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(user => user.Id);
        builder.Property(user => user.Username).IsRequired().HasMaxLength(100);
        builder.HasIndex(user => user.Username).IsUnique().HasDatabaseName("UX_Users_Username");
        builder.Property(user => user.Email).IsRequired().HasMaxLength(320);
        builder.HasIndex(user => user.Email).IsUnique().HasDatabaseName("UX_Users_Email");
        builder.Property(user => user.DisplayName).IsRequired().HasMaxLength(200);
        builder.Property(user => user.CreatedAtUtc).IsRequired();
        builder.Property(user => user.PasswordHash).HasMaxLength(256);
        builder.Property(user => user.PasswordChangedAtUtc);
        builder.Property(user => user.TwoFactorSecret).HasMaxLength(256);
        builder.Property(user => user.TwoFactorEnabled).IsRequired();
        builder.Property(user => user.FailedAccessCount).IsRequired();
        builder.Property(user => user.LockoutEndUtc);
    }
}
