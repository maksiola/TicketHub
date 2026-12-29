using TicketHub.Api.Models;

namespace TicketHub.Api.Repositories;

/// <summary>Zamiennik DynamoDB do pracy na własnym komputerze: tylko wypisuje komunikat.</summary>
public class LocalTicketRegistry(ILogger<LocalTicketRegistry> logger) : ITicketRegistry
{
    public Task RegisterAsync(Order order, Event ev)
    {
        logger.LogInformation("[lokalnie] bilet {Number} na: {Event}", order.Number, ev.Name);
        return Task.CompletedTask;
    }

    // Lokalnie nie ma Lambdy przy wejściu, więc żaden bilet nie jest użyty.
    public Task<bool> IsUsedAsync(string orderNumber) => Task.FromResult(false);
}
