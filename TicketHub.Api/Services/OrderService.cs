using TicketHub.Api.Data;
using TicketHub.Api.Models;
using TicketHub.Api.Repositories;

namespace TicketHub.Api.Services;

public class EventNotFoundException : Exception;

public class SoldOutException : Exception;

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
        if (!seatTaken) throw new SoldOutException();

        // 2. Zapisz zamówienie w RDS.
        var order = new Order { EventId = eventId, BuyerEmail = buyerEmail };
        await orders.AddAsync(db, order);

        // 3. Zapisz bilet w DynamoDB. Jest na końcu, żeby jego błąd cofnął kroki 1 i 2.
        await registry.RegisterAsync(order, ev);

        await transaction.CommitAsync();
        return order;
    }
}
