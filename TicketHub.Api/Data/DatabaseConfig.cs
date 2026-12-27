using Microsoft.EntityFrameworkCore;

namespace TicketHub.Api.Data;

/// <summary>Dwa połączenia: główna baza do zapisu i Read Replica do odczytu.</summary>
public class DatabaseConfig(string primary, string replica)
{
    /// <summary>Zapis: zakup biletu.</summary>
    public TicketHubDbContext Primary() => Create(primary);

    /// <summary>Odczyt: lista wydarzeń i raporty. Dane mogą być chwilę spóźnione.</summary>
    public TicketHubDbContext Replica() => Create(replica);

    private static TicketHubDbContext Create(string connectionString)
    {
        var options = new DbContextOptionsBuilder<TicketHubDbContext>();

        // Adres PostgreSQL (RDS) zaczyna się od "Host=". Wszystko inne to lokalny plik SQLite.
        if (connectionString.StartsWith("Host=", StringComparison.OrdinalIgnoreCase))
            options.UseNpgsql(connectionString);
        else
            options.UseSqlite(connectionString);

        return new TicketHubDbContext(options.Options);
    }
}
