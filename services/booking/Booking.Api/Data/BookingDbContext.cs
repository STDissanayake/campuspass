using Booking.Api.Models;
using Microsoft.EntityFrameworkCore;
using BookingEntity = Booking.Api.Models.Booking;

namespace Booking.Api.Data;

public class BookingDbContext : DbContext
{
    public BookingDbContext(DbContextOptions<BookingDbContext> options) : base(options) { }

    public DbSet<BookingEntity> Bookings => Set<BookingEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BookingEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.EventId).IsRequired();
            e.Property(x => x.UserId).IsRequired();
            e.Property(x => x.EventTitle).IsRequired().HasMaxLength(200);
            e.Property(x => x.EventStartsAt).IsRequired();
            e.Property(x => x.Status).HasConversion<string>().IsRequired().HasMaxLength(20);
            e.Property(x => x.CreatedAt).IsRequired();
            e.HasIndex(x => new { x.EventId, x.UserId })
                .IsUnique()
                .HasFilter("\"Status\" = 'Confirmed'");
        });
    }
}
