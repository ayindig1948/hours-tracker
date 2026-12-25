using Microsoft.EntityFrameworkCore;

namespace HoursTracker.Api.Data;

public class HoursDbContext(DbContextOptions<HoursDbContext> options) : DbContext(options)
{
    public DbSet<Person> People => Set<Person>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Person>(e =>
        {
            e.Property(p => p.Name).HasMaxLength(200);
            e.Property(p => p.Email).HasMaxLength(320);
            e.HasIndex(p => p.Name);
        });

        b.Entity<Client>(e =>
        {
            e.Property(c => c.Name).HasMaxLength(200);
            e.HasIndex(c => c.Name).IsUnique();
        });

        b.Entity<Project>(e =>
        {
            e.Property(p => p.Name).HasMaxLength(200);
            e.HasIndex(p => new { p.ClientId, p.Name }).IsUnique();
            e.HasOne(p => p.Client).WithMany(c => c.Projects)
                .HasForeignKey(p => p.ClientId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<TimeEntry>(e =>
        {
            e.Property(t => t.Description).HasMaxLength(2000);
            e.Ignore(t => t.AmountCents);
            e.HasIndex(t => new { t.PersonId, t.Date });
            e.HasIndex(t => new { t.ProjectId, t.Date });
            e.HasOne(t => t.Person).WithMany(p => p.TimeEntries)
                .HasForeignKey(t => t.PersonId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(t => t.Project).WithMany(p => p.TimeEntries)
                .HasForeignKey(t => t.ProjectId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
