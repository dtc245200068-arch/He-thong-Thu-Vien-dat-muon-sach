using Microsoft.EntityFrameworkCore;
using Reservation.Worker.Models;
using ReservationEntity = global::Reservation.Worker.Models.Reservation;

namespace Reservation.Worker.Data;

public class WorkerDbContext : DbContext
{
    public WorkerDbContext(
        DbContextOptions<WorkerDbContext> options)
        : base(options)
    {
    }

    public DbSet<Book> Books => Set<Book>();

    public DbSet<ReservationEntity> Reservations
        => Set<ReservationEntity>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Book>()
            .ToTable("Books");

        modelBuilder.Entity<ReservationEntity>()
            .ToTable("Reservations");
    }
}