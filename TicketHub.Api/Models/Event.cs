namespace TicketHub.Api.Models;

/// <summary>Koncert lub konferencja. Jeden obiekt = jeden wiersz tabeli Events w RDS.</summary>
public class Event
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public DateTime StartsAt { get; set; } // czas UTC
    public required string Place { get; set; }
    public decimal Price { get; set; }

    /// <summary>Liczba wolnych miejsc.</summary>
    public int Available { get; set; }

    /// <summary>Nazwa pliku z plakatem (sam plik leży na EFS).</summary>
    public required string Poster { get; set; }
}
