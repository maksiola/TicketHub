using System.Text;
using Microsoft.EntityFrameworkCore;
using TicketHub.Api.Models;
using TicketHub.Api.Services;

namespace TicketHub.Api.Data;

/// <summary>Tworzy tabele i przykładowe wydarzenia, jeśli baza jest pusta.</summary>
public class DatabaseSeeder(DatabaseConfig database, PosterStorage posters)
{
    public async Task SeedAsync()
    {
        await using var db = database.Primary();
        await db.Database.EnsureCreatedAsync();
        if (await db.Events.AnyAsync()) return;

        await AddAsync(db, "Noc Syntezatorów", new DateTime(2027, 3, 12, 19, 0, 0, DateTimeKind.Utc), "Warszawa", 120m, 200, "#6d28d9");
        await AddAsync(db, "Chmura od Podstaw", new DateTime(2027, 4, 8, 7, 0, 0, DateTimeKind.Utc), "Kraków", 250m, 80, "#0369a1");
        // Jedno miejsce: na tym wydarzeniu łatwo pokazać "Bilety wyprzedane".
        await AddAsync(db, "Ostatnie Miejsce Tour", new DateTime(2027, 5, 21, 17, 0, 0, DateTimeKind.Utc), "Gdańsk", 90m, 1, "#be123c");
        await db.SaveChangesAsync();
    }

    private async Task AddAsync(TicketHubDbContext db, string name, DateTime startsAt,
        string place, decimal price, int seats, string color)
    {
        var fileName = $"{Guid.NewGuid()}.svg";
        var svg = $"""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 400 560">
              <rect width="400" height="560" fill="{color}"/>
              <text x="200" y="290" fill="white" font-size="30" font-family="sans-serif" text-anchor="middle">{name}</text>
            </svg>
            """;
        await posters.SaveAsync(fileName, Encoding.UTF8.GetBytes(svg));

        db.Events.Add(new Event
        {
            Name = name, StartsAt = startsAt, Place = place,
            Price = price, Available = seats, Poster = fileName
        });
    }
}
