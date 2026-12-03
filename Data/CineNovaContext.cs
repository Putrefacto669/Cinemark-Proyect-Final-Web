using CineNova.Models;
using Microsoft.EntityFrameworkCore;

namespace CineNova.Data;

/// <summary>
/// Conexión a la base de datos SQL Server "CineNova" con Entity Framework Core.
/// Las tablas se crean con el script Database/CineNova.sql; aquí solo se
/// indica cómo se corresponden con las clases de Models/Entities.cs.
/// </summary>
public class CineNovaContext(DbContextOptions<CineNovaContext> options) : DbContext(options)
{
    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Theater> Theaters => Set<Theater>();
    public DbSet<Showtime> Showtimes => Set<Showtime>();
    public DbSet<Snack> Snacks => Set<Snack>();
    public DbSet<UserRecord> Users => Set<UserRecord>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderSeat> OrderSeats => Set<OrderSeat>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    /// <summary>
    /// Antes de guardar, convierte en "" los textos vacíos que llegan como null desde los
    /// formularios (por ejemplo, "Director" sin completar), porque esas columnas son NOT NULL.
    /// </summary>
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        foreach (var entry in ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified))
        {
            foreach (var property in entry.Properties)
            {
                if (property.Metadata.ClrType == typeof(string) && !property.Metadata.IsNullable && property.CurrentValue == null)
                    property.CurrentValue = "";
            }
        }
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Movie>().ToTable("Movies");

        // Formats y Services son listas que SQL Server guarda como JSON (nvarchar(max)).
        model.Entity<Theater>().ToTable("Theaters");

        model.Entity<Showtime>(e =>
        {
            e.ToTable("Showtimes");
            e.Property(s => s.Price).HasPrecision(10, 2);
            e.HasOne<Movie>().WithMany().HasForeignKey(s => s.MovieId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Theater>().WithMany().HasForeignKey(s => s.TheaterId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<Snack>(e =>
        {
            e.ToTable("Snacks");
            e.Property(s => s.Price).HasPrecision(10, 2);
        });

        model.Entity<UserRecord>(e =>
        {
            e.ToTable("Users");
            e.HasIndex(u => u.Email).IsUnique();
        });

        model.Entity<Order>(e =>
        {
            e.ToTable("Orders");
            e.Property(o => o.Id).HasMaxLength(10).ValueGeneratedNever();
            e.Property(o => o.Total).HasPrecision(10, 2);
            e.HasOne<UserRecord>().WithMany().HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Showtime>().WithMany().HasForeignKey(o => o.ShowtimeId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(o => o.SeatRecords).WithOne().HasForeignKey(s => s.OrderId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(o => o.Items).WithOne().HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<OrderSeat>(e =>
        {
            e.ToTable("OrderSeats");
            e.HasIndex(s => new { s.ShowtimeId, s.Seat }).IsUnique();
            e.HasOne<Showtime>().WithMany().HasForeignKey(s => s.ShowtimeId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<OrderItem>(e =>
        {
            e.ToTable("OrderItems");
            e.Property(i => i.UnitPrice).HasPrecision(10, 2);
            e.HasOne<Snack>().WithMany().HasForeignKey(i => i.SnackId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
