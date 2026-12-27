using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TicketHub.Api.Data;
using TicketHub.Api.Repositories;
using TicketHub.Api.Services;

namespace TicketHub.Api.Controllers;

/// <summary>Formularz wydarzenia z panelu administratora.</summary>
public class EventRequest
{
    [Required, MaxLength(200)]
    public required string Name { get; init; }

    /// <summary>Data ze strefą, np. 2027-03-12T20:00:00+01:00.</summary>
    public required DateTimeOffset StartsAt { get; init; }

    [Required, MaxLength(200)]
    public required string Place { get; init; }

    [Range(0, 99999)]
    public required decimal Price { get; init; }

    /// <summary>Wszystkie miejsca, razem ze sprzedanymi.</summary>
    [Range(0, 1000000)]
    public required int Seats { get; init; }

    public EventData ToData() => new(Name, StartsAt.UtcDateTime, Place, Price, Seats);
}

/// <summary>Zarządzanie wydarzeniami w panelu administratora (CRUD).</summary>
[ApiController]
[AdminKey]
[Route("admin/events")]
public class AdminEventController(DatabaseConfig database, EventRepository events, EventAdminService service)
    : ControllerBase
{
    /// <summary>Lista z liczbą sprzedanych biletów.</summary>
    [HttpGet]
    public async Task<List<AdminEventRow>> GetAll()
    {
        // Główna baza, nie replika: po zapisie administrator od razu widzi swoją zmianę.
        await using var db = database.Primary();
        return await events.GetAllForAdminAsync(db);
    }

    [HttpPost]
    public async Task<IActionResult> Create(EventRequest request)
    {
        var ev = await service.CreateAsync(request.ToData());
        return Created($"/events/{ev.Id}", new { id = ev.Id });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, EventRequest request)
    {
        try
        {
            await service.UpdateAsync(id, request.ToData());
            return NoContent();
        }
        catch (EventNotFoundException)
        {
            return NotFound(new { message = "Nie ma takiego wydarzenia" });
        }
        catch (SeatsBelowSoldException e)
        {
            return Conflict(new { message = $"Miejsc nie może być mniej niż sprzedanych biletów ({e.Sold})" });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await service.DeleteAsync(id);
            return NoContent();
        }
        catch (EventNotFoundException)
        {
            return NotFound(new { message = "Nie ma takiego wydarzenia" });
        }
        catch (EventHasOrdersException)
        {
            return Conflict(new { message = "Nie można usunąć: sprzedano już bilety" });
        }
    }
}
