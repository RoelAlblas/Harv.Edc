using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Distributions;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;
using Harv.Edc.Domain.Authorization;
using Harv.Edc.Domain.Compliance;
using Harv.Edc.Domain.Reviews;
using Harv.Edc.Domain.Users;
using Harv.Edc.Domain.Documents;
using Microsoft.EntityFrameworkCore;

namespace Harv.Edc.Infrastructure.Persistence;

public sealed class EdcDbContext(DbContextOptions<EdcDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<User> Users => Set<User>();
    public DbSet<LoginLinkToken> LoginLinkTokens => Set<LoginLinkToken>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<TwoFactorChallenge> TwoFactorChallenges => Set<TwoFactorChallenge>();
    public DbSet<UserRecoveryCode> UserRecoveryCodes => Set<UserRecoveryCode>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<ControlledDocument> ControlledDocuments => Set<ControlledDocument>();
    public DbSet<Revision> Revisions => Set<Revision>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ApprovalRoute> ApprovalRoutes => Set<ApprovalRoute>();
    public DbSet<ApprovalWorkflow> ApprovalWorkflows => Set<ApprovalWorkflow>();
    public DbSet<Distribution> Distributions => Set<Distribution>();
    public DbSet<AuditRecord> AuditRecords => Set<AuditRecord>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<RevokedToken> RevokedTokens => Set<RevokedToken>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EdcDbContext).Assembly);
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
            .Where(entityType => typeof(AggregateRoot).IsAssignableFrom(entityType.ClrType)))
        {
            modelBuilder.Entity(entityType.ClrType)
                .Property(nameof(AggregateRoot.RowVersion))
                .IsRowVersion();
        }
    }
}
