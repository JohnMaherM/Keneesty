using Keneesty.PlatformAdministration.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Keneesty.PlatformAdministration.Api.Data;

public sealed class PlatformAdministrationDbContext(DbContextOptions<PlatformAdministrationDbContext> options) : DbContext(options)
{
    public DbSet<PlatformUser> PlatformUsers => Set<PlatformUser>();
    public DbSet<UserType> UserTypes => Set<UserType>();
    public DbSet<PlatformRole> PlatformRoles => Set<PlatformRole>();
    public DbSet<PageDefinition> Pages => Set<PageDefinition>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRoleAssignment> UserRoleAssignments => Set<UserRoleAssignment>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<AdministrationAuditEvent> AuditEvents => Set<AdministrationAuditEvent>();
    public DbSet<SystemConfiguration> SystemConfigurations=>Set<SystemConfiguration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PlatformUser>(e =>
        {
            e.Property(x => x.Email).HasMaxLength(256).IsRequired();
            e.Property(x => x.DisplayName).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
            e.HasIndex(x => x.IdentityUserId).IsUnique();
            e.HasOne(x => x.UserType).WithMany().HasForeignKey(x => x.UserTypeId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<UserType>(e => { e.Property(x => x.Code).HasMaxLength(80); e.Property(x => x.Name).HasMaxLength(160); e.HasIndex(x => x.Code).IsUnique(); });
        modelBuilder.Entity<PlatformRole>(e => { e.Property(x => x.Code).HasMaxLength(80); e.Property(x => x.Name).HasMaxLength(160); e.HasIndex(x => x.Code).IsUnique(); });
        modelBuilder.Entity<PageDefinition>(e => { e.Property(x => x.Code).HasMaxLength(20); e.Property(x => x.Name).HasMaxLength(200); e.Property(x => x.Route).HasMaxLength(200); e.HasIndex(x => x.Code).IsUnique(); e.HasIndex(x => x.Route).IsUnique(); });
        modelBuilder.Entity<Permission>(e => { e.Property(x => x.Code).HasMaxLength(160); e.Property(x => x.Action).HasMaxLength(80); e.HasIndex(x => x.Code).IsUnique(); e.HasOne(x => x.PageDefinition).WithMany().HasForeignKey(x => x.PageDefinitionId).OnDelete(DeleteBehavior.Restrict); });
        modelBuilder.Entity<UserRoleAssignment>(e => { e.HasKey(x => new { x.PlatformUserId, x.PlatformRoleId }); e.HasOne(x => x.PlatformUser).WithMany(x => x.RoleAssignments).HasForeignKey(x => x.PlatformUserId); e.HasOne(x => x.PlatformRole).WithMany().HasForeignKey(x => x.PlatformRoleId); });
        modelBuilder.Entity<RolePermission>(e => { e.HasKey(x => new { x.PlatformRoleId, x.PermissionId }); e.HasOne(x => x.PlatformRole).WithMany(x => x.Permissions).HasForeignKey(x => x.PlatformRoleId); e.HasOne(x => x.Permission).WithMany().HasForeignKey(x => x.PermissionId); });
        modelBuilder.Entity<AdministrationAuditEvent>(e => { e.Property(x => x.Action).HasMaxLength(100); e.Property(x => x.EntityType).HasMaxLength(100); e.Property(x => x.Description).HasMaxLength(500); e.HasIndex(x => x.OccurredAtUtc); });
        modelBuilder.Entity<SystemConfiguration>(e=>{e.Property(x=>x.Key).HasMaxLength(120);e.Property(x=>x.DisplayName).HasMaxLength(180);e.Property(x=>x.Category).HasMaxLength(80);e.Property(x=>x.Value).HasMaxLength(2000);e.Property(x=>x.Description).HasMaxLength(500);e.HasIndex(x=>x.Key).IsUnique();e.HasIndex(x=>new{x.Category,x.IsActive});});
    }
}
