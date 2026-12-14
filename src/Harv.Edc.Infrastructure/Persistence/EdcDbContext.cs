using Harv.Edc.Domain.Projects;
using Harv.Edc.Domain.Authorization;
using Harv.Edc.Domain.Users;
using Harv.Edc.Domain.Documents;
using Microsoft.EntityFrameworkCore;

namespace Harv.Edc.Infrastructure.Persistence;

public sealed class EdcDbContext(DbContextOptions<EdcDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<User> Users => Set<User>();
    public DbSet<LoginLinkToken> LoginLinkTokens => Set<LoginLinkToken>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<ControlledDocument> ControlledDocuments => Set<ControlledDocument>();
    public DbSet<Revision> Revisions => Set<Revision>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EdcDbContext).Assembly);
    }
}
