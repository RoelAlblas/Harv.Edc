using Harv.Edc.Domain.Approvals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harv.Edc.Infrastructure.Persistence.Configurations;

public sealed class ApprovalRouteConfiguration : IEntityTypeConfiguration<ApprovalRoute>
{
    public void Configure(EntityTypeBuilder<ApprovalRoute> builder)
    {
        builder.ToTable("ApprovalRoutes");
        builder.HasKey(route => route.Id);

        builder.Property(route => route.ScopeType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);
        builder.Property(route => route.ScopeId).IsRequired();
        builder.Property(route => route.Name).IsRequired().HasMaxLength(200);

        builder.HasIndex(route => new { route.ScopeType, route.ScopeId })
            .HasDatabaseName("IX_ApprovalRoutes_Scope");

        builder.HasOne(route => route.Owner)
            .WithMany()
            .HasForeignKey(route => route.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(route => route.Steps)
            .WithOne()
            .HasForeignKey(step => step.RouteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(route => route.Owner).AutoInclude();
        builder.Navigation(route => route.Steps)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}
