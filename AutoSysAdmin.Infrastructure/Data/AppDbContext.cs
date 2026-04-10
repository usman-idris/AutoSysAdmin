using AutoSysAdmin.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoSysAdmin.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options) { }

    public DbSet<OperationLog> OperationLogs { get; set; }
    public DbSet<ScheduledTask> ScheduledTasks { get; set; }
    public DbSet<EncryptionRecord> EncryptionRecords { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<OperationLog>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.TargetPath).HasMaxLength(1000);
            e.Property(x => x.ErrorMessage).HasMaxLength(1000);
        });

        modelBuilder.Entity<ScheduledTask>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.CronExpression).HasMaxLength(100);
            e.Property(x => x.ActionType).HasMaxLength(100);
        });

        modelBuilder.Entity<EncryptionRecord>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.OriginalFileName).HasMaxLength(300);
            e.Property(x => x.OutputFileName).HasMaxLength(300);
            e.Property(x => x.OperationKind).HasMaxLength(50);
        });
    }
}
