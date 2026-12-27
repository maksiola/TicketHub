namespace TicketHub.Api.Services;

/// <summary>Plakaty we wspólnym katalogu.</summary>
/// <remarks>
/// Na EC2 to zamontowany EFS (np. /mnt/efs/posters), więc każdy serwer widzi te same
/// pliki. Dla kodu EFS jest zwykłym folderem, dlatego nie ma tu żadnego SDK AWS.
/// </remarks>
public class PosterStorage(string directory)
{
    private readonly string _directory = Path.GetFullPath(directory);

    public Task SaveAsync(string fileName, byte[] content)
    {
        Directory.CreateDirectory(_directory);
        return File.WriteAllBytesAsync(PathOf(fileName), content);
    }

    /// <summary>Pełna ścieżka do pliku albo null, gdy go nie ma.</summary>
    public string? Find(string fileName)
    {
        var path = PathOf(fileName);
        return File.Exists(path) ? path : null;
    }

    public void Delete(string fileName)
    {
        if (Find(fileName) is { } path) File.Delete(path);
    }

    // GetFileName odcina ścieżkę, więc "../../haslo.txt" nie wyjdzie poza folder.
    private string PathOf(string fileName) => Path.Combine(_directory, Path.GetFileName(fileName));
}
