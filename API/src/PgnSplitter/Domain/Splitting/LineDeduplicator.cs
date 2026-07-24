using PgnSplitter.Domain.Model;

namespace PgnSplitter.Domain.Splitting;

/// <summary>Wynik deduplikacji: zachowane linie (w oryginalnej kolejności) plus liczniki.</summary>
public sealed record DeduplicationResult(
    IReadOnlyList<ParsedLine> Lines,
    int DuplicatesRemoved,
    int PrefixesRemoved);

/// <summary>
/// Usuwa z puli linii duplikaty i (opcjonalnie) linie będące ścisłym prefiksem innej linii
/// tego samego koloru.
/// <list type="bullet">
/// <item>Klucz unikalności = (kolor, znormalizowana sekwencja SAN). Normalizacja obcina
/// sufiksy adnotacji <c>!?</c>, żeby „e4!" i „e4" liczyły się jako jedno; znaki szacha/mata
/// <c>+#</c> zostają (są częścią ruchu). Kolor w kluczu, bo ta sama sekwencja dla białych
/// i czarnych to dwie różne rzeczy do ćwiczenia. Wygrywa pierwsze wystąpienie.</item>
/// <item>Filtr prefiksów: sortujemy sekwencje leksykograficznie — wtedy prefiks trafia tuż
/// przed swoim rozszerzeniem, więc wystarczy porównać sąsiadów. Wyjątek: krótsza linia
/// kończąca się komentarzem zostaje (komentarz może nieść treść szkoleniową).</item>
/// </list>
/// </summary>
public static class LineDeduplicator
{
    public static DeduplicationResult Deduplicate(IReadOnlyList<ParsedLine> lines, bool removePrefixLines)
    {
        var normalized = lines.Select(NormalizeMoves).ToArray();

        // 1) Duplikaty dokładne — pierwsze wystąpienie wygrywa.
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var afterDedup = new List<int>(lines.Count);
        var duplicatesRemoved = 0;
        for (var i = 0; i < lines.Count; i++)
        {
            var key = BuildKey(lines[i].Color, normalized[i]);
            if (seen.Add(key))
            {
                afterDedup.Add(i);
            }
            else
            {
                duplicatesRemoved++;
            }
        }

        if (!removePrefixLines)
        {
            return new DeduplicationResult(
                afterDedup.Select(i => lines[i]).ToList(),
                duplicatesRemoved,
                PrefixesRemoved: 0);
        }

        // 2) Filtr prefiksów. Sortujemy indeksy po (kolor, sekwencja) i porównujemy sąsiadów.
        var sorted = afterDedup
            .OrderBy(i => lines[i].Color)
            .ThenBy(i => normalized[i], SequenceComparer.Instance)
            .ToArray();

        var removed = new HashSet<int>();
        for (var s = 0; s < sorted.Length - 1; s++)
        {
            var currentIdx = sorted[s];
            var nextIdx = sorted[s + 1];
            if (lines[currentIdx].Color != lines[nextIdx].Color)
            {
                continue;
            }

            if (IsStrictPrefix(normalized[currentIdx], normalized[nextIdx]) && !EndsWithComment(lines[currentIdx]))
            {
                removed.Add(currentIdx);
            }
        }

        var kept = afterDedup.Where(i => !removed.Contains(i)).Select(i => lines[i]).ToList();
        return new DeduplicationResult(kept, duplicatesRemoved, removed.Count);
    }

    private static string[] NormalizeMoves(ParsedLine line) =>
        line.Moves.Select(m => m.San.TrimEnd('!', '?')).ToArray();

    private static string BuildKey(PieceColor color, string[] moves) =>
        $"{(int)color}|{string.Join(' ', moves)}";

    private static bool EndsWithComment(ParsedLine line) =>
        line.Moves.Count > 0 && !string.IsNullOrEmpty(line.Moves[^1].CommentAfter);

    private static bool IsStrictPrefix(string[] shorter, string[] longer)
    {
        if (shorter.Length >= longer.Length)
        {
            return false;
        }

        for (var i = 0; i < shorter.Length; i++)
        {
            if (!string.Equals(shorter[i], longer[i], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private sealed class SequenceComparer : IComparer<string[]>
    {
        public static readonly SequenceComparer Instance = new();

        public int Compare(string[]? x, string[]? y)
        {
            ArgumentNullException.ThrowIfNull(x);
            ArgumentNullException.ThrowIfNull(y);

            var min = Math.Min(x.Length, y.Length);
            for (var i = 0; i < min; i++)
            {
                var cmp = string.CompareOrdinal(x[i], y[i]);
                if (cmp != 0)
                {
                    return cmp;
                }
            }

            return x.Length.CompareTo(y.Length);
        }
    }
}
