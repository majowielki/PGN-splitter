namespace PgnSplitter.Domain.Model;

/// <summary>
/// Pojedyncza, płaska linia repertuaru: ścieżka od pierwszego ruchu do liścia drzewa,
/// wraz z kolorem źródła i informacjami potrzebnymi do serializacji. Niesie kolor przez
/// cały pipeline aż do nagłówka wyjściowego, żeby po wymieszaniu było jasne, którą stroną
/// się gra.
/// </summary>
public sealed class ParsedLine
{
    public required PieceColor Color { get; init; }

    /// <summary>Nazwa pliku/źródła — trafia do nagłówka <c>[Event]</c> linii.</summary>
    public required string SourceName { get; init; }

    /// <summary>Kolejne ruchy linii (bez korzenia-sentinela).</summary>
    public required IReadOnlyList<MoveNode> Moves { get; init; }

    /// <summary>Tagi pozycji startowej (FEN/SetUp) przeniesione z gry źródłowej.</summary>
    public required IReadOnlyList<PgnTag> SetupTags { get; init; }

    /// <summary>Czy pierwszy ruch linii należy do białych (dla numeracji w serializacji).</summary>
    public required bool StartsWithWhite { get; init; }

    /// <summary>Numer pełnego ruchu pierwszego ruchu linii.</summary>
    public required int StartMoveNumber { get; init; }
}
