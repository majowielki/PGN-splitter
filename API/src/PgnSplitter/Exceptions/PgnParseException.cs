namespace PgnSplitter.Exceptions;

/// <summary>
/// Rzucany, gdy treść PGN jest składniowo niepoprawna (np. niedomknięty nawias wariantu
/// albo komentarz). Niesie pozycję błędu (1-indeksowana linia i kolumna) oraz nazwę źródła,
/// żeby komunikat na froncie wskazywał, gdzie szukać. Mapowany przez middleware na HTTP 400.
/// </summary>
public sealed class PgnParseException(string message, int line, int column, string? sourceName = null)
    : Exception(BuildMessage(message, line, column, sourceName))
{
    public int Line { get; } = line;

    public int Column { get; } = column;

    /// <summary>Nazwa pliku/źródła, w którym wystąpił błąd (jeśli znana).</summary>
    public string? SourceName { get; } = sourceName;

    private static string BuildMessage(string message, int line, int column, string? sourceName)
    {
        var where = sourceName is null ? string.Empty : $"„{sourceName}\", ";
        return $"Błąd parsowania PGN ({where}linia {line}, kolumna {column}): {message}";
    }
}
