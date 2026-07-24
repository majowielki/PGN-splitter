using PgnSplitter.Domain.Model;
using PgnSplitter.Domain.Parsing;
using PgnSplitter.Domain.Splitting;

namespace PgnSplitter.Tests.Domain;

internal static class PgnTestHelpers
{
    public static PgnGame ParseSingleGame(string pgn)
    {
        var games = new PgnParser(pgn).Parse();
        Assert.Single(games);
        return games[0];
    }

    /// <summary>Linie gry jako listy SAN-ów (bez komentarzy/numerów) — wygodne do asercji.</summary>
    public static List<string> LineStrings(PgnGame game) =>
        LineEnumerator.Enumerate(game)
            .Select(line => string.Join(' ', line.Select(m => m.San)))
            .ToList();

    public static ParsedLine ToParsedLine(IReadOnlyList<MoveNode> moves, PgnGame game, PieceColor color, string source = "test.pgn") =>
        new()
        {
            Color = color,
            SourceName = source,
            Moves = moves,
            SetupTags = game.SetupTags,
            StartsWithWhite = game.StartsWithWhite,
            StartMoveNumber = game.StartMoveNumber,
        };

    public static List<ParsedLine> ToParsedLines(PgnGame game, PieceColor color, string source = "test.pgn") =>
        LineEnumerator.Enumerate(game)
            .Select(moves => ToParsedLine(moves, game, color, source))
            .ToList();
}
