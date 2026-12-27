using TicketHub.Api.Data;
using TicketHub.Api.Models;
using TicketHub.Api.Repositories;

namespace TicketHub.Api.Services;

/// <summary>Próba ustawienia mniejszej liczby miejsc, niż już sprzedano.</summary>
public class SeatsBelowSoldException(int sold) : Exception
{
    public int Sold { get; } = sold;
}

/// <summary>Próba usunięcia wydarzenia, na które sprzedano bilety.</summary>
public class EventHasOrdersException : Exception;

/// <summary>Dane wydarzenia, które ustawia administrator.</summary>
public record EventData(string Name, DateTime StartsAt, string Place, decimal Price, int Seats);

/// <summary>Zarządzanie wydarzeniami: dodawanie, zmiana i usuwanie.</summary>
public class EventAdminService(
    DatabaseConfig database,
    EventRepository events,
    OrderRepository orders,
    PosterStorage posters)
{
    public async Task<Event> CreateAsync(EventData data)
    {
        await using var db = database.Primary();
        var ev = new Event
        {
            Name = data.Name, StartsAt = data.StartsAt, Place = data.Place,
            Price = data.Price, Available = data.Seats, Poster = ""
        };
        await events.AddAsync(db, ev);
        return ev;
    }

    public async Task UpdateAsync(int eventId, EventData data)
    {
        await using var db = database.Primary();
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Blokada wstrzymuje zakupy na to wydarzenie do końca transakcji,
        // więc liczba sprzedanych biletów nie zmieni się w trakcie.
        if (!await events.LockAsync(db, eventId)) throw new EventNotFoundException();

        // Administrator podaje wszystkie miejsca, a wolne liczymy sami. Gdyby wpisywał
        // wolne, nadpisałby zakupy zrobione w czasie, gdy miał otwarty formularz.
        var sold = await orders.CountForEventAsync(db, eventId);
        if (data.Seats < sold) throw new SeatsBelowSoldException(sold);

        await events.UpdateAsync(db, eventId, data, available: data.Seats - sold);
        await transaction.CommitAsync();
    }

    public async Task DeleteAsync(int eventId)
    {
        await using var db = database.Primary();
        await using var transaction = await db.Database.BeginTransactionAsync();

        if (!await events.LockAsync(db, eventId)) throw new EventNotFoundException();

        // Ktoś ma już bilet, więc zamówienia nie mogą zniknąć razem z wydarzeniem.
        if (await orders.CountForEventAsync(db, eventId) > 0) throw new EventHasOrdersException();

        var ev = await events.FindAsync(db, eventId);
        await events.DeleteAsync(db, eventId);
        await transaction.CommitAsync();

        posters.Delete(ev!.Poster);
    }
}
