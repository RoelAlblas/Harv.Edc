using Harv.Edc.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class LoginLinkTokenConfiguration : IEntityTypeConfiguration<LoginLinkToken>
{
    public void Configure(EntityTypeBuilder<LoginLinkToken> builder)
    {
        builder.ToTable("LoginLinkTokens");
        builder.HasKey(token => token.Id);
        builder.Property(token => token.TokenHash).IsRequired().HasMaxLength(64);
        builder.HasIndex(token => token.TokenHash).IsUnique().HasDatabaseName("UX_LoginLinkTokens_TokenHash");
        builder.Property(token => token.ExpiresAtUtc).IsRequired();
        builder.Property(token => token.ConsumedAtUtc);
        builder.Property(token => token.CreatedAtUtc).IsRequired();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(token => token.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
