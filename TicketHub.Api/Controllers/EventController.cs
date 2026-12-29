using Microsoft.AspNetCore.Mvc;
using TicketHub.Api.Data;
using TicketHub.Api.Models;
using TicketHub.Api.Repositories;
using TicketHub.Api.Services;

namespace TicketHub.Api.Controllers;

/// <summary>Dane wydarzenia, które dostaje frontend.</summary>
public record EventResponse(int Id, string Name, DateTime StartsAt, string Place, decimal Price,
    int Available, EventStatus Status)
{
    public static EventResponse From(Event e) =>
        new(e.Id, e.Name, e.StartsAt, e.Place, e.Price, e.Available, e.Status);
}

/// <summary>Adresy do przeglądania wydarzeń. Czyta tylko z Read Replica.</summary>
[ApiController]
[Route("events")]
public class EventController(DatabaseConfig database, EventRepository events, PosterStorage posters)
    : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<EventResponse>> GetAll()
    {
        await using var db = database.Replica();
        return (await events.GetAllAsync(db)).Select(EventResponse.From);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EventResponse>> Get(int id)
    {
        await using var db = database.Replica();
        var ev = await events.FindAsync(db, id);
        return ev is null ? NotFound() : EventResponse.From(ev);
    }

    [HttpGet("{id:int}/poster")]
    public async Task<IActionResult> GetPoster(int id)
    {
        await using var db = database.Replica();
        var ev = await events.FindAsync(db, id);
        var path = ev is null ? null : posters.Find(ev.Poster);
        if (path is null) return NotFound();

        var contentType = Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".svg" => "image/svg+xml",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            _ => "application/octet-stream"
        };
        return PhysicalFile(path, contentType);
    }
}
