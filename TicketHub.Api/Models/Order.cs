namespace TicketHub.Api.Models;

/// <summary>Zamówienie. Jego numer jest jednocześnie biletem.</summary>
public class Order
{
    /// <summary>Losowy kod biletu, np. TH-7K4MP-92QXA.</summary>
    public string Number { get; set; } = TicketCode.New();

    public int EventId { get; set; }
    public required string BuyerEmail { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
