using System.Globalization;
using PgnSplitter.Domain.Model;
using PgnSplitter.Exceptions;

namespace PgnSplitter.Domain.Parsing;

/// <summary>
/// Buduje drzewo ruchów z tokenów PGN. Obsługuje wiele gier w jednym pliku, zagnieżdżone
/// warianty, komentarze (przed/po ruchu), NAG-i i pozycje startowe z FEN.
/// <para>
/// <b>Iteracyjny</b> — nawiasy wariantów zdejmuje jawny <see cref="Stack{T}"/>, nigdy stos
/// wywołań. Dzięki temu bardzo głęboko zagnieżdżony (lub złośliwy) plik nie wywali procesu
/// <c>StackOverflowException</c>-em, którego w .NET nie da się złapać.
/// </para>
/// </summary>
public sealed class PgnParser(string input, string? sourceName = null)
{
    private IEnumerator<PgnToken> _tokens = System.Linq.Enumerable.Empty<PgnToken>().GetEnumerator();
    private PgnToken? _peeked;

    public IReadOnlyList<PgnGame> Parse()
    {
        var games = new List<PgnGame>();
        _tokens = new PgnTokenizer(input, sourceName).Tokenize().GetEnumerator();

        while (Peek() is not null)
        {
            var game = ParseGame();
            if (game is not null)
            {
                games.Add(game);
            }
        }

        return games;
    }

    private PgnGame? ParseGame()
    {
        var tags = new List<PgnTag>();
        while (Peek() is { Type: PgnTokenType.Tag } tag)
        {
            Take();
            tags.Add(new PgnTag(tag.TagName!, tag.Text));
        }

        var root = new MoveNode(san: string.Empty, ply: 0, parent: null);
        var current = root;
        var variationStack = new Stack<MoveNode>();
        var atSegmentStart = true;
        string? pendingPreComment = null;
        var gameEnded = false;

        while (!gameEnded && Peek() is { } token)
        {
            switch (token.Type)
            {
                case PgnTokenType.Tag:
                    // Nowa gra bez jawnego wyniku poprzedniej — kończymy bieżącą, tagu nie konsumujemy.
                    gameEnded = true;
                    break;

                case PgnTokenType.Result:
                    Take();
                    gameEnded = true;
                    break;

                case PgnTokenType.MoveNumber:
                    Take(); // ignorujemy — numer wyliczamy z głębokości w drzewie
                    break;

                case PgnTokenType.Move:
                    Take();
                    var node = new MoveNode(token.Text, current.Ply + 1, current);
                    if (pendingPreComment is not null)
                    {
                        node.CommentBefore = pendingPreComment;
                        pendingPreComment = null;
                    }

                    current.Variations.Add(node);
                    current = node;
                    atSegmentStart = false;
                    break;

                case PgnTokenType.Comment:
                    Take();
                    if (atSegmentStart)
                    {
                        pendingPreComment = AppendComment(pendingPreComment, token.Text);
                    }
                    else
                    {
                        current.CommentAfter = AppendComment(current.CommentAfter, token.Text);
                    }

                    break;

                case PgnTokenType.Nag:
                    Take();
                    if (!current.IsRoot && int.TryParse(token.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var nag))
                    {
                        current.Nags.Add(nag);
                    }

                    break;

                case PgnTokenType.VariationStart:
                    Take();
                    if (current.IsRoot)
                    {
                        throw new PgnParseException("wariant ( przed pierwszym ruchem.", token.Line, token.Column, sourceName);
                    }

                    variationStack.Push(current);
                    current = current.Parent!; // wariant to alternatywa dla `current` — gałęzimy od rodzica
                    atSegmentStart = true;
                    pendingPreComment = null;
                    break;

                case PgnTokenType.VariationEnd:
                    Take();
                    if (variationStack.Count == 0)
                    {
                        throw new PgnParseException("nadmiarowe ) — brak otwartego wariantu.", token.Line, token.Column, sourceName);
                    }

                    current = variationStack.Pop();
                    atSegmentStart = false;
                    pendingPreComment = null;
                    break;

                default:
                    Take();
                    break;
            }
        }

        if (variationStack.Count > 0)
        {
            throw new PgnParseException("niedomknięty wariant — brak ).", 0, 0, sourceName);
        }

        // Gra bez ruchów i bez tagów (np. końcowy biały znak) nie tworzy nic sensownego.
        if (root.Variations.Count == 0 && tags.Count == 0)
        {
            return null;
        }

        return new PgnGame(tags, root);
    }

    private static string AppendComment(string? existing, string addition) =>
        string.IsNullOrEmpty(existing) ? addition : $"{existing} {addition}";

    private PgnToken? Peek()
    {
        if (_peeked is null && _tokens.MoveNext())
        {
            _peeked = _tokens.Current;
        }

        return _peeked;
    }

    private void Take() => _peeked = null;
}
