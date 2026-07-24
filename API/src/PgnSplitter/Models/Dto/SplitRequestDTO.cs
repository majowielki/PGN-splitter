using System.ComponentModel.DataAnnotations;
using PgnSplitter.Domain.Model;

namespace PgnSplitter.Models.Dto;

/// <summary>Jedno źródło wejściowe: plik PGN wraz z zadeklarowanym kolorem repertuaru.</summary>
public sealed record PgnSourceDTO
{
    [Required(AllowEmptyStrings = false, ErrorMessage = "Nazwa źródła jest wymagana.")]
    [StringLength(260, ErrorMessage = "Nazwa źródła jest za długa.")]
    public string Name { get; init; } = string.Empty;

    [Required(AllowEmptyStrings = false, ErrorMessage = "Treść PGN jest wymagana.")]
    public string Pgn { get; init; } = string.Empty;

    /// <summary>Kolor figur repertuaru. W JSON jako "White"/"Black" (inne wartości → 400).</summary>
    public PieceColor Color { get; init; }
}

/// <summary>Opcje przetwarzania. Wartości domyślne = zachowanie zalecane pod import do Chessable.</summary>
public sealed record SplitOptionsDTO
{
    /// <summary>Usuwaj linie będące ścisłym prefiksem dłuższej linii tego samego koloru.</summary>
    public bool RemovePrefixLines { get; init; } = true;

    /// <summary>Usuń komentarze z wyniku (domyślnie zachowane — Chessable importuje je jako notatki).</summary>
    public bool StripComments { get; init; }

    /// <summary>Usuń NAG-i (glify adnotacji) z wyniku.</summary>
    public bool StripNags { get; init; }

    /// <summary>
    /// Maksymalna liczba partii (linii) w jednym pliku wyjściowym. Null = jeden plik.
    /// Ustaw np. 100, żeby zmieścić się w limicie importu Chessable/Chessbook — wynik
    /// zostanie podzielony na paczki (losowanie i tak jest globalne, przed podziałem).
    /// </summary>
    [Range(1, 100_000, ErrorMessage = "Liczba partii na plik musi być z zakresu 1–100000.")]
    public int? MaxGamesPerFile { get; init; }

    /// <summary>Seed losowania — null oznacza losowy (zwrócony w statystykach do odtworzenia).</summary>
    public int? Seed { get; init; }
}

/// <summary>Żądanie rozbicia: lista źródeł (plik + kolor) plus opcje.</summary>
public sealed record SplitRequestDTO
{
    [Required]
    [MinLength(1, ErrorMessage = "Podaj co najmniej jeden plik PGN.")]
    public IReadOnlyList<PgnSourceDTO> Sources { get; init; } = [];

    public SplitOptionsDTO Options { get; init; } = new();
}
