using Microsoft.Data.Sqlite;
using TicketHub.Api.Data;
using TicketHub.Api.Models;
using TicketHub.Api.Repositories;
using TicketHub.Api.Services;
using Xunit;

namespace TicketHub.Tests;

/// <summary>Testy zakupu na tymczasowej bazie SQLite, bez AWS.</summary>
public class OrderServiceTests : IAsyncLifetime
{
    private class FakeRegistry : ITicketRegistry
    {
        public bool Broken { get; set; }
        public HashSet<string> Used { get; } = [];

        public Task RegisterAsync(Order order, Event ev) =>
            Broken ? throw new InvalidOperationException("DynamoDB nie działa") : Task.CompletedTask;

        public Task<bool> IsUsedAsync(string orderNumber) => Task.FromResult(Used.Contains(orderNumber));
    }

    private const int Seats = 3;
    private readonly string _file = Path.Combine(Path.GetTempPath(), $"tickethub-{Guid.NewGuid()}.db");
    private readonly FakeRegistry _registry = new();
    private readonly EventRepository _events = new();
    private readonly OrderRepository _orders = new();
    private readonly DatabaseConfig _database;
    private readonly OrderService _service;
    private int _eventId;

    public OrderServiceTests()
    {
        _database = new DatabaseConfig($"Data Source={_file}", $"Data Source={_file}");
        _service = new OrderService(_database, _events, _orders, _registry);
    }

    public async Task InitializeAsync()
    {
        await using var db = _database.Primary();
        await db.Database.EnsureCreatedAsync();
        var ev = new Event
        {
            Name = "Koncert", StartsAt = DateTime.UtcNow.AddDays(30), Place = "Łódź",
            Price = 50, Available = Seats, Poster = "p.svg"
        };
        db.Events.Add(ev);
        await db.SaveChangesAsync();
        _eventId = ev.Id;
    }

    public Task DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_file);
        return Task.CompletedTask;
    }

    private async Task AssertStateAsync(int available, int sold)
    {
        await using var db = _database.Replica();
        Assert.Equal(available, (await _events.FindAsync(db, _eventId))!.Available);
        Assert.Equal(sold, (await _orders.GetSalesReportAsync(db)).Single().Sold);
    }

    [Fact]
    public async Task Zakup_zmniejsza_liczbe_miejsc()
    {
        var order = await _service.BuyAsync(_eventId, "ola@example.com");
        Assert.NotEmpty(order.Number);
        await AssertStateAsync(available: Seats - 1, sold: 1);
    }

    [Fact]
    public async Task Sprawdzenie_biletu_pokazuje_wydarzenie_i_nie_zuzywa_biletu()
    {
        var order = await _service.BuyAsync(_eventId, "ola@example.com");
        Assert.Matches("^TH-[2-9A-Z]{5}-[2-9A-Z]{5}$", order.Number);

        // Wpisany małymi literami i ze spacją też ma działać, i to wiele razy.
        for (var i = 0; i < 2; i++)
        {
            var ticket = await _service.FindTicketAsync($" {order.Number.ToLowerInvariant()} ");
            Assert.Equal("Koncert", ticket!.EventName);
            Assert.Equal(TicketStatus.Active, ticket.Status);
        }

        _registry.Used.Add(order.Number);
        Assert.Equal(TicketStatus.Used, (await _service.FindTicketAsync(order.Number))!.Status);
        Assert.Null(await _service.FindTicketAsync("TH-AAAAA-AAAAA"));
    }

    [Fact]
    public async Task Po_wydarzeniu_bilet_wygasa_i_nie_mozna_kupic_nowego()
    {
        var unused = await _service.BuyAsync(_eventId, "ola@example.com");
        var used = await _service.BuyAsync(_eventId, "ola@example.com");
        _registry.Used.Add(used.Number);

        await using (var db = _database.Primary())
        {
            var ev = db.Events.Single();
            ev.StartsAt = DateTime.UtcNow - Event.TicketValidity - TimeSpan.FromMinutes(1);
            await db.SaveChangesAsync();
        }

        Assert.Equal(TicketStatus.Terminated, (await _service.FindTicketAsync(unused.Number))!.Status);
        Assert.Equal(TicketStatus.Used, (await _service.FindTicketAsync(used.Number))!.Status);
        await Assert.ThrowsAsync<EventTerminatedException>(() => _service.BuyAsync(_eventId, "ola@example.com"));
        await AssertStateAsync(available: Seats - 2, sold: 2);
    }

    [Fact]
    public Task Nieistniejace_wydarzenie() =>
        Assert.ThrowsAsync<EventNotFoundException>(() => _service.BuyAsync(999, "ola@example.com"));

    [Fact]
    public async Task Nie_sprzeda_wiecej_niz_miejsc()
    {
        // 12 osób klika „Kup” jednocześnie, a miejsca są 3.
        var results = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => Task.Run(async () =>
        {
            try { await _service.BuyAsync(_eventId, "ola@example.com"); return true; }
            catch (SoldOutException) { return false; }
        })));

        Assert.Equal(Seats, results.Count(bought => bought));
        await AssertStateAsync(available: 0, sold: Seats);
    }

    [Fact]
    public async Task Awaria_DynamoDB_cofa_zakup()
    {
        _registry.Broken = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.BuyAsync(_eventId, "ola@example.com"));
        await AssertStateAsync(available: Seats, sold: 0);
    }
}
