using Microsoft.EntityFrameworkCore;
using TicketHub.Api.Data;
using TicketHub.Api.Models;
using TicketHub.Api.Services;

namespace TicketHub.Api.Repositories;

/// <summary>Wiersz listy w panelu administratora. Seats = wolne + sprzedane.</summary>
public record AdminEventRow(int Id, string Name, DateTime StartsAt, string Place, decimal Price,
    int Seats, int Sold, int Available, EventStatus Status);

/// <summary>Wszystkie zapytania do tabeli Events.</summary>
public class EventRepository
{
    public Task<List<Event>> GetAllAsync(TicketHubDbContext db) =>
        db.Events.AsNoTracking().OrderBy(e => e.StartsAt).ToListAsync();

    public Task<Event?> FindAsync(TicketHubDbContext db, int eventId) =>
        db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eventId);

    /// <summary>Zajmuje jedno miejsce. False = brak miejsc albo brak wydarzenia.</summary>
    /// <remarks>
    /// Sprawdzenie i odjęcie to JEDNO zapytanie SQL (UPDATE ... WHERE Available > 0).
    /// Gdyby najpierw odczytać liczbę, a potem ją zapisać, dwa serwery mogłyby
    /// sprzedać to samo ostatnie miejsce.
    /// </remarks>
    public async Task<bool> TakeSeatAsync(TicketHubDbContext db, int eventId)
    {
        var changedRows = await db.Events
            .Where(e => e.Id == eventId && e.Available > 0)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.Available, e => e.Available - 1));
        return changedRows == 1;
    }

    public async Task<List<AdminEventRow>> GetAllForAdminAsync(TicketHubDbContext db)
    {
        var rows = await db.Events.AsNoTracking().OrderBy(e => e.StartsAt)
            .Select(e => new { Event = e, Sold = db.Orders.Count(o => o.EventId == e.Id) })
            .ToListAsync();
        return rows.Select(r => new AdminEventRow(r.Event.Id, r.Event.Name, r.Event.StartsAt, r.Event.Place,
            r.Event.Price, r.Event.Available + r.Sold, r.Sold, r.Event.Available,
            r.Event.Status)).ToList();
    }

    public async Task AddAsync(TicketHubDbContext db, Event ev)
    {
        db.Events.Add(ev);
        await db.SaveChangesAsync();
    }

    /// <summary>Blokuje wiersz do końca transakcji. False = brak wydarzenia.</summary>
    /// <remarks>UPDATE, który nic nie zmienia, ale baza i tak zakłada blokadę na wiersz.</remarks>
    public async Task<bool> LockAsync(TicketHubDbContext db, int eventId) =>
        await db.Events.Where(e => e.Id == eventId)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.Available, e => e.Available)) == 1;

    public Task UpdateAsync(TicketHubDbContext db, int eventId, EventData data, int available) =>
        db.Events.Where(e => e.Id == eventId).ExecuteUpdateAsync(s => s
            .SetProperty(e => e.Name, data.Name)
            .SetProperty(e => e.StartsAt, data.StartsAt)
            .SetProperty(e => e.Place, data.Place)
            .SetProperty(e => e.Price, data.Price)
            .SetProperty(e => e.Available, available));

    public Task DeleteAsync(TicketHubDbContext db, int eventId) =>
        db.Events.Where(e => e.Id == eventId).ExecuteDeleteAsync();
}
