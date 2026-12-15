using Harv.Edc.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class UserRecoveryCodeConfiguration : IEntityTypeConfiguration<UserRecoveryCode>
{
    public void Configure(EntityTypeBuilder<UserRecoveryCode> builder)
    {
        builder.ToTable("UserRecoveryCodes");
        builder.HasKey(code => code.Id);
        builder.Property(code => code.CodeHash).IsRequired().HasMaxLength(64);
        builder.Property(code => code.ConsumedAtUtc);
        builder.Property(code => code.CreatedAtUtc).IsRequired();
        builder.HasIndex(code => code.UserId);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(code => code.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
