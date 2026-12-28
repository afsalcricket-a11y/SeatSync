using Microsoft.EntityFrameworkCore;
using SeatSync.API.Models;

namespace SeatSync.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<WalletTransaction> WalletTransactions => Set<WalletTransaction>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Seat> Seats => Set<Seat>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<User>()
            .HasOne(u => u.Wallet)
            .WithOne(w => w.User)
            .HasForeignKey<Wallet>(w => w.UserId);

        modelBuilder.Entity<Booking>()
            .HasIndex(b => b.IdempotencyKey)
            .IsUnique();

        // Enforce only one Confirmed booking per seat at the database level
        modelBuilder.Entity<Booking>()
            .HasIndex(b => b.SeatId)
            .IsUnique()
            .HasFilter("\"Status\" = 'Confirmed'");

        // Ensure EF Core checks RowVersion on Seat and Wallet updates
        modelBuilder.Entity<Seat>()
            .Property(s => s.RowVersion)
            .IsConcurrencyToken();

        modelBuilder.Entity<Wallet>()
            .Property(w => w.RowVersion)
            .IsConcurrencyToken();
    }
}