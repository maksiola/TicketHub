namespace TicketHub.Api.Models;

/// <summary>Koncert lub konferencja. Jeden obiekt = jeden wiersz tabeli Events w RDS.</summary>
public class Event
{
    /// <summary>Jak długo od rozpoczęcia wydarzenia ważne są bilety.</summary>
    public static readonly TimeSpan TicketValidity = TimeSpan.FromHours(12);

    public int Id { get; set; }
    public required string Name { get; set; }
    public DateTime StartsAt { get; set; } // czas UTC
    public required string Place { get; set; }
    public decimal Price { get; set; }

    /// <summary>Liczba wolnych miejsc.</summary>
    public int Available { get; set; }

    /// <summary>Nazwa pliku z plakatem (sam plik leży na EFS).</summary>
    public required string Poster { get; set; }

    /// <summary>
    /// Liczony z daty przy każdym odczycie, a nie zapisany w bazie. Dzięki temu
    /// zmienia się sam i nic nie musi go aktualizować.
    /// </summary>
    public EventStatus Status =>
        DateTime.UtcNow > StartsAt + TicketValidity ? EventStatus.Terminated : EventStatus.Active;
}
