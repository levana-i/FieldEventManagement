using FieldEvents.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FieldEvents.Infrastructure;

public class FieldEventsDbContext(DbContextOptions<FieldEventsDbContext> options) : DbContext(options)
{
    public DbSet<Event> Events => Set<Event>();
    public DbSet<User> Users => Set<User>();

    // SQL Server returns datetime2 values with Kind=Unspecified; everything stored here is UTC.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Event>(e =>
        {
            e.ToTable("Events");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Title).IsRequired().HasMaxLength(200);
            e.Property(x => x.Description).IsRequired().HasMaxLength(4000);
            e.Property(x => x.Source).IsRequired().HasMaxLength(100);
            e.Property(x => x.ExternalId).IsRequired().HasMaxLength(200);
            e.Property(x => x.Location).IsRequired().HasMaxLength(500);
            e.Property(x => x.Priority).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.CreatedAt).IsRequired();

            // The Domain model has no RowVersion property, so it is mapped as a shadow property.
            e.Property<byte[]>("RowVersion").IsRowVersion();

            e.HasMany(x => x.StatusHistory)
                .WithOne()
                .HasForeignKey("EventId")
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            e.Navigation(x => x.StatusHistory).UsePropertyAccessMode(PropertyAccessMode.Field);

            e.HasMany(x => x.ReassignmentHistory)
                .WithOne()
                .HasForeignKey("EventId")
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            e.Navigation(x => x.ReassignmentHistory).UsePropertyAccessMode(PropertyAccessMode.Field);

            e.HasIndex(x => new { x.Source, x.ExternalId }).IsUnique();
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.AssignedTechnicianId);
        });

        modelBuilder.Entity<User>(u =>
        {
            u.ToTable("Users");
            u.HasKey(x => x.Id);
            u.Property(x => x.Id).ValueGeneratedNever();
            u.Property(x => x.Username).IsRequired().HasMaxLength(100);
            u.Property(x => x.DisplayName).IsRequired().HasMaxLength(200);
            u.Property(x => x.PasswordHash).IsRequired().HasMaxLength(500);
            u.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
            u.HasIndex(x => x.Username).IsUnique();
        });

        modelBuilder.Entity<StatusChange>(s =>
        {
            s.ToTable("StatusChanges");
            s.Property<int>("Id").ValueGeneratedOnAdd();
            s.HasKey("Id");
            s.Property(x => x.PreviousStatus).HasConversion<string>().HasMaxLength(30);
            s.Property(x => x.NewStatus).HasConversion<string>().HasMaxLength(30);
            s.Property(x => x.Timestamp).IsRequired();
            s.Property(x => x.ChangedByUserId).IsRequired();
        });

        modelBuilder.Entity<Reassignment>(r =>
        {
            r.ToTable("Reassignments");
            r.Property<int>("Id").ValueGeneratedOnAdd();
            r.HasKey("Id");
            r.Property(x => x.PreviousTechnicianId).IsRequired();
            r.Property(x => x.NewTechnicianId).IsRequired();
            r.Property(x => x.Timestamp).IsRequired();
            r.Property(x => x.ChangedByUserId).IsRequired();
        });
    }
}

public class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
