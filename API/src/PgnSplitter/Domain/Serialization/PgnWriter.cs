using System.Text;
using PgnSplitter.Domain.Model;

namespace PgnSplitter.Domain.Serialization;

/// <summary>Opcje serializacji linii do PGN.</summary>
public sealed record PgnWriteOptions(bool StripComments, bool StripNags);

/// <summary>
/// Zapisuje linie jako plik PGN — każda linia to osobna „gra". Numeruje ruchy z uwzględnieniem
/// pozycji startowej (FEN), zachowuje (lub usuwa) komentarze i NAG-i, oznacza kolor redundantnie
/// w <c>[Event]</c> i tagu <c>[Color]</c>, zawija movetext do ~80 znaków wg konwencji PGN.
/// </summary>
public static class PgnWriter
{
    private const int MaxLineLength = 80;

    public static string Write(IReadOnlyList<ParsedLine> lines, PgnWriteOptions options)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < lines.Count; i++)
        {
            WriteGame(sb, lines[i], i + 1, lines.Count, options);
            if (i < lines.Count - 1)
            {
                sb.Append('\n');
            }
        }

        return sb.ToString();
    }

    private static void WriteGame(StringBuilder sb, ParsedLine line, int number, int total, PgnWriteOptions options)
    {
        var colorName = line.Color == PieceColor.White ? "White" : "Black";
        var eventName = $"{line.SourceName} — {colorName} — line {number}/{total}";

        AppendTag(sb, "Event", eventName);
        AppendTag(sb, "Site", "?");
        AppendTag(sb, "Date", "????.??.??");
        AppendTag(sb, "Round", "?");
        AppendTag(sb, "White", "?");
        AppendTag(sb, "Black", "?");
        AppendTag(sb, "Result", "*");
        AppendTag(sb, "Color", colorName);
        foreach (var tag in line.SetupTags)
        {
            AppendTag(sb, tag.Name, tag.Value);
        }

        sb.Append('\n');
        WriteMoveText(sb, line, options);
    }

    private static void WriteMoveText(StringBuilder sb, ParsedLine line, PgnWriteOptions options)
    {
        var tokens = new List<string>();
        var forceMoveNumber = true;

        for (var i = 0; i < line.Moves.Count; i++)
        {
            var move = line.Moves[i];
            var ply = i + 1;

            if (!options.StripComments && !string.IsNullOrEmpty(move.CommentBefore))
            {
                tokens.Add($"{{{move.CommentBefore}}}");
                forceMoveNumber = true;
            }

            var (isWhite, moveNumber) = Coordinates(line.StartsWithWhite, line.StartMoveNumber, ply);
            var prefix = isWhite ? $"{moveNumber}." : forceMoveNumber ? $"{moveNumber}..." : null;
            tokens.Add(prefix is null ? move.San : $"{prefix} {move.San}");

            if (!options.StripNags)
            {
                foreach (var nag in move.Nags)
                {
                    tokens.Add($"${nag}");
                }
            }

            if (!options.StripComments && !string.IsNullOrEmpty(move.CommentAfter))
            {
                tokens.Add($"{{{move.CommentAfter}}}");
                forceMoveNumber = true;
            }
            else
            {
                forceMoveNumber = false;
            }
        }

        tokens.Add("*"); // wynik — linia repertuaru jest otwarta

        WrapTokens(sb, tokens);
    }

    private static void WrapTokens(StringBuilder sb, IReadOnlyList<string> tokens)
    {
        var lineLength = 0;
        for (var i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            if (lineLength == 0)
            {
                sb.Append(token);
                lineLength = token.Length;
            }
            else if (lineLength + 1 + token.Length > MaxLineLength)
            {
                sb.Append('\n').Append(token);
                lineLength = token.Length;
            }
            else
            {
                sb.Append(' ').Append(token);
                lineLength += 1 + token.Length;
            }
        }

        sb.Append('\n');
    }

    private static (bool IsWhite, int Number) Coordinates(bool startsWithWhite, int startNumber, int ply)
    {
        if (startsWithWhite)
        {
            return (ply % 2 == 1, startNumber + ((ply - 1) / 2));
        }

        return (ply % 2 == 0, startNumber + (ply / 2));
    }

    private static void AppendTag(StringBuilder sb, string name, string value) =>
        sb.Append('[').Append(name).Append(" \"").Append(EscapeTagValue(value)).Append("\"]\n");

    private static string EscapeTagValue(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
}
