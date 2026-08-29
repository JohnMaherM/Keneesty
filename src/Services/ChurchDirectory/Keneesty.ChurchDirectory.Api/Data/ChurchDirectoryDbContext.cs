using Keneesty.ChurchDirectory.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Keneesty.ChurchDirectory.Api.Data;

public sealed class ChurchDirectoryDbContext(DbContextOptions<ChurchDirectoryDbContext> options) : DbContext(options)
{
    public DbSet<Diocese> Dioceses => Set<Diocese>();
    public DbSet<Church> Churches => Set<Church>();
    public DbSet<DirectoryAuditEvent> AuditEvents => Set<DirectoryAuditEvent>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Diocese>(e => { e.Property(x => x.DirectoryCode).HasMaxLength(30); e.Property(x => x.Name).HasMaxLength(200); e.Property(x => x.NormalizedName).HasMaxLength(200); e.Property(x => x.BishopName).HasMaxLength(200); e.Property(x => x.CountryCode).HasMaxLength(2); e.HasIndex(x => x.DirectoryCode).IsUnique(); e.HasIndex(x => new { x.NormalizedName, x.CountryCode }).IsUnique(); });
        modelBuilder.Entity<Church>(e => { e.Property(x => x.DirectoryCode).HasMaxLength(30); e.Property(x => x.Name).HasMaxLength(240); e.Property(x => x.NormalizedName).HasMaxLength(240); e.Property(x => x.City).HasMaxLength(160); e.Property(x => x.NormalizedCity).HasMaxLength(160); e.Property(x => x.CountryCode).HasMaxLength(2); e.Property(x => x.ChurchType).HasMaxLength(50); e.Property(x => x.VerificationStatus).HasMaxLength(80); e.Property(x => x.RegistrationNumber).HasMaxLength(100); e.Property(x => x.ContactEmail).HasMaxLength(256); e.Property(x => x.ContactPhone).HasMaxLength(40); e.Property(x => x.Address).HasMaxLength(500); e.HasIndex(x => x.DirectoryCode).IsUnique(); e.HasIndex(x => x.RegistrationNumber).IsUnique().HasFilter("[RegistrationNumber] IS NOT NULL"); e.HasOne(x => x.Diocese).WithMany(x => x.Churches).HasForeignKey(x => x.DioceseId).OnDelete(DeleteBehavior.Restrict); });
        modelBuilder.Entity<DirectoryAuditEvent>(e => { e.Property(x => x.Action).HasMaxLength(100); e.Property(x => x.EntityType).HasMaxLength(100); e.Property(x => x.Description).HasMaxLength(500); e.HasIndex(x => x.OccurredAtUtc); });
    }
}
