using Microsoft.EntityFrameworkCore;
using TicketHub.Api.Data;
using TicketHub.Api.Models;

namespace TicketHub.Api.Repositories;

/// <summary>Jeden wiersz raportu sprzedaży.</summary>
public record SalesRow(string EventName, int Sold);

/// <summary>Wszystkie zapytania do tabeli Orders.</summary>
public class OrderRepository
{
    public async Task AddAsync(TicketHubDbContext db, Order order)
    {
        db.Orders.Add(order);
        await db.SaveChangesAsync(); // wysyła INSERT; zatwierdza dopiero transakcja w OrderService
    }

    public Task<Order?> FindAsync(TicketHubDbContext db, string number) =>
        db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Number == number);

    public Task<int> CountForEventAsync(TicketHubDbContext db, int eventId) =>
        db.Orders.CountAsync(o => o.EventId == eventId);

    /// <summary>Liczba sprzedanych biletów na każde wydarzenie (dla panelu organizatora).</summary>
    public Task<List<SalesRow>> GetSalesReportAsync(TicketHubDbContext db) =>
        db.Events.OrderBy(e => e.Id)
            .Select(e => new SalesRow(e.Name, db.Orders.Count(o => o.EventId == e.Id)))
            .ToListAsync();
}
