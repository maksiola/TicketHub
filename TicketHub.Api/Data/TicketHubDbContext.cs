using Microsoft.EntityFrameworkCore;
using TicketHub.Api.Models;

namespace TicketHub.Api.Data;

/// <summary>Opis bazy dla Entity Framework: jakie są tabele i jakie mają zasady.</summary>
public class TicketHubDbContext(DbContextOptions<TicketHubDbContext> options) : DbContext(options)
{
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Event>(e =>
        {
            e.Property(x => x.Price).HasPrecision(10, 2);
            // SQLite nie pamięta strefy czasowej, więc przy odczycie dopisujemy, że to UTC.
            e.Property(x => x.StartsAt).HasConversion(
                v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            // Ostatnia linia obrony: baza sama odrzuci ujemną liczbę miejsc.
            e.ToTable(t => t.HasCheckConstraint("CK_Events_Available", "\"Available\" >= 0"));
        });

        modelBuilder.Entity<Order>(o =>
        {
            o.HasKey(x => x.Number);
            // Restrict: baza nie pozwoli usunąć wydarzenia, które ma zamówienia.
            o.HasOne<Event>().WithMany().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
