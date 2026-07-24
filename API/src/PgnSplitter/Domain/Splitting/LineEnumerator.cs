using PgnSplitter.Domain.Model;

namespace PgnSplitter.Domain.Splitting;

/// <summary>
/// Wypłaszcza drzewo ruchów gry na pojedyncze linie (ścieżki korzeń → liść).
/// <b>Iteracyjny</b> — DFS na jawnym stosie, a ścieżkę odtwarza idąc w górę po
/// <see cref="MoveNode.Parent"/>. Żadnej rekurencji, więc głębokie drzewa są bezpieczne.
/// Kolejność: pre-order z główną linią najpierw (deterministyczna — ważne dla „pierwsze
/// wystąpienie wygrywa" w deduplikacji i dla powtarzalnych testów).
/// </summary>
public static class LineEnumerator
{
    public static IEnumerable<IReadOnlyList<MoveNode>> Enumerate(PgnGame game)
    {
        foreach (var leaf in Leaves(game.Root))
        {
            var path = new List<MoveNode>();
            for (var node = leaf; node is not null && !node.IsRoot; node = node.Parent)
            {
                path.Add(node);
            }

            path.Reverse();
            yield return path;
        }
    }

    private static IEnumerable<MoveNode> Leaves(MoveNode root)
    {
        var stack = new Stack<MoveNode>();
        stack.Push(root);

        while (stack.Count > 0)
        {
            var node = stack.Pop();
            if (node.Variations.Count == 0)
            {
                if (!node.IsRoot)
                {
                    yield return node;
                }

                continue;
            }

            // Wrzucamy w odwrotnej kolejności, żeby główna linia (indeks 0) wyszła pierwsza.
            for (var i = node.Variations.Count - 1; i >= 0; i--)
            {
                stack.Push(node.Variations[i]);
            }
        }
    }
}
