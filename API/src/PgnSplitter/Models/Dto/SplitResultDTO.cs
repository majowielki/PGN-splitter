namespace PgnSplitter.Models.Dto;

/// <summary>Statystyki przetwarzania — pokazywane użytkownikowi na froncie.</summary>
public sealed record SplitStatsDTO
{
    public int InputFiles { get; init; }
    public int InputGames { get; init; }
    public int ExtractedLines { get; init; }
    public int DuplicatesRemoved { get; init; }
    public int PrefixesRemoved { get; init; }
    public int OutputLines { get; init; }
    public int WhiteLines { get; init; }
    public int BlackLines { get; init; }

    /// <summary>Liczba plików wyjściowych (1, gdy nie dzielimy na paczki).</summary>
    public int OutputFiles { get; init; }

    /// <summary>Faktycznie użyty seed — podanie go ponownie odtworzy identyczny wynik.</summary>
    public int SeedUsed { get; init; }
}

/// <summary>Pojedynczy plik wyjściowy: nazwa, treść PGN i liczba zawartych linii (partii).</summary>
public sealed record SplitFileDTO
{
    public required string Name { get; init; }
    public required string Pgn { get; init; }
    public required int LineCount { get; init; }
}

/// <summary>
/// Wynik: lista plików PGN (jeden, gdy bez paczkowania; wiele, gdy dzielimy pod limit
/// importu platformy) plus statystyki. Przy wielu plikach dołączony jest ZIP (base64),
/// żeby pobrać wszystko jednym kliknięciem.
/// </summary>
public sealed record SplitResultDTO
{
    public required IReadOnlyList<SplitFileDTO> Files { get; init; }

    /// <summary>Archiwum ZIP wszystkich plików (base64). Null, gdy plik jest tylko jeden.</summary>
    public string? ZipBase64 { get; init; }

    public required SplitStatsDTO Stats { get; init; }
}
