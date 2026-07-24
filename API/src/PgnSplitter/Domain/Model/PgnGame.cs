using System.Globalization;

namespace PgnSplitter.Domain.Model;

/// <summary>
/// Pojedyncza gra z pliku PGN: nagłówki + drzewo ruchów (korzeń-sentinel). Z tagu
/// <c>FEN</c> (jeśli jest) wyliczamy stronę na ruchu i numer pierwszego ruchu, żeby
/// serializacja numerowała ruchy poprawnie także dla repertuarów „od pozycji".
/// </summary>
public sealed class PgnGame
{
    public PgnGame(IReadOnlyList<PgnTag> tags, MoveNode root)
    {
        Tags = tags;
        Root = root;
        (StartsWithWhite, StartMoveNumber) = ReadStartFromFen(tags);
    }

    public IReadOnlyList<PgnTag> Tags { get; }

    /// <summary>Korzeń-sentinel; jego <see cref="MoveNode.Variations"/> to pierwsze ruchy gry.</summary>
    public MoveNode Root { get; }

    /// <summary>Czy pierwszy ruch gry należy do białych (domyślnie tak; false gdy FEN ma „b").</summary>
    public bool StartsWithWhite { get; }

    /// <summary>Numer pełnego ruchu pierwszego ruchu gry (domyślnie 1; z FEN gdy podano).</summary>
    public int StartMoveNumber { get; }

    /// <summary>Tagi przenoszone do każdej linii wyjściowej tej gry (pozycja startowa).</summary>
    public IReadOnlyList<PgnTag> SetupTags =>
        Tags.Where(t => t.Name is "FEN" or "SetUp").ToList();

    public string? GetTag(string name) =>
        Tags.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.Ordinal))?.Value;

    private static (bool StartsWithWhite, int StartMoveNumber) ReadStartFromFen(IReadOnlyList<PgnTag> tags)
    {
        var fen = tags.FirstOrDefault(t => string.Equals(t.Name, "FEN", StringComparison.Ordinal))?.Value;
        if (string.IsNullOrWhiteSpace(fen))
        {
            return (true, 1);
        }

        // FEN: "<board> <side w|b> <castling> <enpassant> <halfmove> <fullmove>"
        var fields = fen.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var startsWithWhite = fields.Length < 2 || !string.Equals(fields[1], "b", StringComparison.OrdinalIgnoreCase);
        var startMoveNumber = 1;
        if (fields.Length >= 6 && int.TryParse(fields[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) && parsed >= 1)
        {
            startMoveNumber = parsed;
        }

        return (startsWithWhite, startMoveNumber);
    }
}
