using TicketHub.Api.Data;
using TicketHub.Api.Models;
using TicketHub.Api.Repositories;

namespace TicketHub.Api.Services;

public class EventNotFoundException : Exception;

public class SoldOutException : Exception;

public class EventTerminatedException : Exception;

/// <summary>To, co kupujący widzi w zakładce „Sprawdź bilet”. Celowo bez adresu e-mail.</summary>
public record TicketInfo(string OrderNumber, string EventName, DateTime StartsAt, string Place, TicketStatus Status);

/// <summary>Najważniejsza klasa: zakup biletu od początku do końca.</summary>
public class OrderService(
    DatabaseConfig database,
    EventRepository events,
    OrderRepository orders,
    ITicketRegistry registry)
{
    public async Task<Order> BuyAsync(int eventId, string buyerEmail)
    {
        await using var db = database.Primary();

        // Wszystko od tego miejsca udaje się w całości albo wcale. Jeśli wyjątek
        // przerwie metodę przed CommitAsync, baza cofa zmiany i miejsce wraca do puli.
        await using var transaction = await db.Database.BeginTransactionAsync();

        // 1. Zajmij miejsce.
        var seatTaken = await events.TakeSeatAsync(db, eventId);
        var ev = await events.FindAsync(db, eventId) ?? throw new EventNotFoundException();
        if (ev.Status == EventStatus.Terminated) throw new EventTerminatedException();
        if (!seatTaken) throw new SoldOutException();

        // 2. Zapisz zamówienie w RDS.
        var order = new Order { EventId = eventId, BuyerEmail = buyerEmail };
        await orders.AddAsync(db, order);

        // 3. Zapisz bilet w DynamoDB. Jest na końcu, żeby jego błąd cofnął kroki 1 i 2.
        await registry.RegisterAsync(order, ev);

        await transaction.CommitAsync();
        return order;
    }

    /// <summary>Szuka biletu po kodzie. Null = nie ma takiego biletu.</summary>
    /// <remarks>
    /// Tylko odczyt: kupujący może sprawdzać bilet dowolnie wiele razy. Jako użyty
    /// oznacza go dopiero Lambda (TicketCheckHandler) przy wejściu.
    /// </remarks>
    public async Task<TicketInfo?> FindTicketAsync(string code)
    {
        // Główna baza, nie replika: bilet ma być widoczny od razu po zakupie.
        await using var db = database.Primary();

        var order = await orders.FindAsync(db, TicketCode.Normalize(code));
        if (order is null) return null;

        var ev = await events.FindAsync(db, order.EventId);

        // Użyty ma pierwszeństwo: po koncercie dalej widać, że ktoś na ten bilet wszedł.
        var status = await registry.IsUsedAsync(order.Number) ? TicketStatus.Used
            : ev!.Status == EventStatus.Terminated ? TicketStatus.Terminated
            : TicketStatus.Active;
        return new TicketInfo(order.Number, ev!.Name, ev.StartsAt, ev.Place, status);
    }
}
