using Harv.Edc.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class RevokedTokenConfiguration : IEntityTypeConfiguration<RevokedToken>
{
    public void Configure(EntityTypeBuilder<RevokedToken> builder)
    {
        builder.ToTable("RevokedTokens");
        builder.HasKey(token => token.Id);

        builder.Property(token => token.Jti).IsRequired().HasMaxLength(64);
        builder.Property(token => token.ExpiresAtUtc).IsRequired();
        builder.Property(token => token.CreatedAtUtc).IsRequired();

        builder.HasIndex(token => token.Jti).IsUnique().HasDatabaseName("UX_RevokedTokens_Jti");
        builder.HasIndex(token => token.ExpiresAtUtc).HasDatabaseName("IX_RevokedTokens_ExpiresAtUtc");
    }
}
