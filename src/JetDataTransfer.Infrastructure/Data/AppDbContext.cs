using JetDataTransfer.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JetDataTransfer.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<ConnectionProfile> ConnectionProfiles => Set<ConnectionProfile>();
    public DbSet<TransferJob> TransferJobs => Set<TransferJob>();
    public DbSet<TableMapping> TableMappings => Set<TableMapping>();
    public DbSet<ColumnMapping> ColumnMappings => Set<ColumnMapping>();
    public DbSet<TransferHistory> TransferHistories => Set<TransferHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ConnectionProfile>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.Property(x => x.EncryptedConnectionString).IsRequired();
            e.HasMany(x => x.SourceJobs)
             .WithOne(x => x.SourceConnection)
             .HasForeignKey(x => x.SourceConnectionId)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.TargetJobs)
             .WithOne(x => x.TargetConnection)
             .HasForeignKey(x => x.TargetConnectionId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TransferJob>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.HasMany(x => x.TableMappings)
             .WithOne(x => x.TransferJob)
             .HasForeignKey(x => x.TransferJobId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.History)
             .WithOne(x => x.TransferJob)
             .HasForeignKey(x => x.TransferJobId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TableMapping>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasMany(x => x.ColumnMappings)
             .WithOne(x => x.TableMapping)
             .HasForeignKey(x => x.TableMappingId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ColumnMapping>(e =>
        {
            e.HasKey(x => x.Id);
        });

        modelBuilder.Entity<TransferHistory>(e =>
        {
            e.HasKey(x => x.Id);
        });
    }
}
