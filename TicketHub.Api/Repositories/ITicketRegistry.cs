using TicketHub.Api.Models;

namespace TicketHub.Api.Repositories;

/// <summary>
/// Miejsce, do którego trafia sprzedany bilet. Są dwie wersje:
/// TicketRegistry (DynamoDB) i LocalTicketRegistry (praca na własnym komputerze).
/// </summary>
public interface ITicketRegistry
{
    Task RegisterAsync(Order order, Event ev);
}
