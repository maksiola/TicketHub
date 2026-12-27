namespace TicketHub.Api.Models;

/// <summary>Zamówienie. Jego numer jest jednocześnie biletem.</summary>
public class Order
{
    /// <summary>Losowy numer. Zwykłe 1, 2, 3... dałoby się zgadnąć i wejść bez biletu.</summary>
    public string Number { get; set; } = Guid.NewGuid().ToString();

    public int EventId { get; set; }
    public required string BuyerEmail { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
