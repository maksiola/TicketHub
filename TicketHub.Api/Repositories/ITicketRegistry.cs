using TicketHub.Api.Models;

namespace TicketHub.Api.Repositories;

/// <summary>
/// Miejsce, do którego trafia sprzedany bilet. Są dwie wersje:
/// TicketRegistry (DynamoDB) i LocalTicketRegistry (praca na własnym komputerze).
/// </summary>
public interface ITicketRegistry
{
    /// <summary>Zapisuje sprzedany bilet.</summary>
    Task RegisterAsync(Order order, Event ev);

    /// <summary>Czy ktoś już wszedł na ten bilet? Tylko odczyt, niczego nie zmienia.</summary>
    Task<bool> IsUsedAsync(string orderNumber);
}
