using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using TicketHub.Api.Data;
using TicketHub.Api.Repositories;
using TicketHub.Api.Services;
using Xunit;

namespace TicketHub.Tests;

/// <summary>Testy zarządzania wydarzeniami na tymczasowej bazie SQLite.</summary>
public class EventAdminServiceTests : IAsyncLifetime
{
    private static readonly DateTime Date = new(2027, 6, 1, 18, 0, 0, DateTimeKind.Utc);

    private readonly string _file = Path.Combine(Path.GetTempPath(), $"tickethub-{Guid.NewGuid()}.db");
    private readonly EventRepository _events = new();
    private readonly DatabaseConfig _database;
    private readonly EventAdminService _admin;
    private readonly OrderService _shop;

    public EventAdminServiceTests()
    {
        _database = new DatabaseConfig($"Data Source={_file}", $"Data Source={_file}");
        var orders = new OrderRepository();
        _admin = new EventAdminService(_database, _events, orders, new PosterStorage(Path.GetTempPath()));
        _shop = new OrderService(_database, _events, orders,
            new LocalTicketRegistry(NullLogger<LocalTicketRegistry>.Instance));
    }

    public async Task InitializeAsync()
    {
        await using var db = _database.Primary();
        await db.Database.EnsureCreatedAsync();
    }

    public Task DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_file);
        return Task.CompletedTask;
    }

    private static EventData Data(string name, int seats) => new(name, Date, "Łódź", 50, seats);

    private async Task<List<AdminEventRow>> ListAsync()
    {
        await using var db = _database.Primary();
        return await _events.GetAllForAdminAsync(db);
    }

    [Fact]
    public async Task Dodanie_i_zmiana_zachowuja_sprzedane_bilety()
    {
        var ev = await _admin.CreateAsync(Data("Koncert", 10));
        await _shop.BuyAsync(ev.Id, "ola@example.com");

        await _admin.UpdateAsync(ev.Id, Data("Nowa nazwa", 20));

        var row = (await ListAsync()).Single();
        Assert.Equal("Nowa nazwa", row.Name);
        Assert.Equal(20, row.Seats);
        Assert.Equal(1, row.Sold);
        Assert.Equal(19, row.Available);
        Assert.Equal(DateTimeKind.Utc, row.StartsAt.Kind);
    }

    [Fact]
    public async Task Nie_mozna_dac_mniej_miejsc_niz_sprzedano()
    {
        var ev = await _admin.CreateAsync(Data("Koncert", 10));
        await _shop.BuyAsync(ev.Id, "ola@example.com");
        await Assert.ThrowsAsync<SeatsBelowSoldException>(() => _admin.UpdateAsync(ev.Id, Data("Koncert", 0)));
    }

    [Fact]
    public async Task Usuwa_tylko_wydarzenie_bez_biletow()
    {
        var empty = await _admin.CreateAsync(Data("Pusty", 10));
        var sold = await _admin.CreateAsync(Data("Sprzedany", 10));
        await _shop.BuyAsync(sold.Id, "ola@example.com");

        await _admin.DeleteAsync(empty.Id);
        await Assert.ThrowsAsync<EventHasOrdersException>(() => _admin.DeleteAsync(sold.Id));

        Assert.Equal("Sprzedany", (await ListAsync()).Single().Name);
    }

    [Fact]
    public async Task Nieistniejace_wydarzenie()
    {
        await Assert.ThrowsAsync<EventNotFoundException>(() => _admin.UpdateAsync(999, Data("X", 1)));
        await Assert.ThrowsAsync<EventNotFoundException>(() => _admin.DeleteAsync(999));
    }
}
