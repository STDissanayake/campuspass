using Event.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Event.Api.Data;

public class EventDbContext : DbContext
{
    public EventDbContext(DbContextOptions<EventDbContext> options) : base(options) { }

    public DbSet<CampusEvent> Events => Set<CampusEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CampusEvent>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).IsRequired().HasMaxLength(150);
            e.Property(x => x.Description).IsRequired().HasMaxLength(2000);
            e.Property(x => x.Venue).IsRequired().HasMaxLength(150);
            e.Property(x => x.StartsAt).IsRequired();
            e.Property(x => x.Capacity).IsRequired();
            e.Property(x => x.BookedSeats).HasDefaultValue(0);
            e.Property(x => x.Status).HasConversion<string>().IsRequired().HasMaxLength(20);
            e.Property(x => x.OrganizerId).IsRequired();
            e.Property(x => x.CreatedAt).IsRequired();
            e.HasIndex(x => new { x.Status, x.StartsAt });
        });
    }
}
