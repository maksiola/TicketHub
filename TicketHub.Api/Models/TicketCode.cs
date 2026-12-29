using System.Security.Cryptography;

namespace TicketHub.Api.Models;

/// <summary>Kod biletu, np. TH-7K4MP-92QXA.</summary>
public static class TicketCode
{
    // Bez znaków, które łatwo pomylić przy przepisywaniu: 0 i O oraz 1, I i L.
    private const string Alphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    /// <summary>Losuje nowy kod. Zwykłe 1, 2, 3... dałoby się zgadnąć i wejść bez biletu.</summary>
    public static string New() =>
        $"TH-{RandomNumberGenerator.GetString(Alphabet, 5)}-{RandomNumberGenerator.GetString(Alphabet, 5)}";

    /// <summary>Poprawia kod wpisany przez człowieka: usuwa spacje na brzegach i powiększa litery.</summary>
    public static string Normalize(string code) => code.Trim().ToUpperInvariant();
}
