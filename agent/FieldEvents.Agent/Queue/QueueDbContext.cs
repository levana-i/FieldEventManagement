using Microsoft.EntityFrameworkCore;

namespace FieldEvents.Agent.Queue;

public class QueueDbContext(DbContextOptions<QueueDbContext> options) : DbContext(options)
{
    public DbSet<PendingEvent> Events => Set<PendingEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PendingEvent>(e =>
        {
            e.Property(x => x.Source).HasMaxLength(100);
            e.Property(x => x.ExternalId).HasMaxLength(200);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => new { x.Source, x.ExternalId }).IsUnique();
            e.HasIndex(x => new { x.Status, x.NextAttemptAt });
        });
    }
}
