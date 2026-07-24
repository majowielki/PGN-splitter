namespace PgnSplitter.Domain.Model;

/// <summary>
/// Węzeł drzewa ruchów. Reprezentuje jeden ruch oraz jego kontynuacje.
/// <para>
/// Model: <see cref="Variations"/> to ruchy możliwe <b>po</b> tym ruchu; pierwszy element
/// to główna linia, kolejne to warianty (RAV). Wariant PGN <c>(...)</c> jest alternatywą
/// dla poprzedzającego ruchu, więc w parserze gałęzi się od <see cref="Parent"/> tego ruchu
/// (patrz <c>PgnParser</c>). Korzeń gry to sentinel z pustym <see cref="San"/> i <see cref="Ply"/> 0.
/// </para>
/// </summary>
public sealed class MoveNode
{
    public MoveNode(string san, int ply, MoveNode? parent)
    {
        San = san;
        Ply = ply;
        Parent = parent;
    }

    /// <summary>Ruch w notacji SAN, dokładnie jak w wejściu (z ewentualnymi sufiksami <c>!?</c>).
    /// Pusty dla korzenia.</summary>
    public string San { get; }

    /// <summary>Numer półruchu (głębokość w drzewie, 1-indeksowana). Korzeń = 0.
    /// Z <see cref="Ply"/> plus informacja o stronie startowej gry wyliczamy numer ruchu i kolor.</summary>
    public int Ply { get; }

    /// <summary>Rodzic w drzewie (pozycja przed tym ruchem). Null dla korzenia.
    /// Wykorzystywany przez parser do gałęziowania wariantów.</summary>
    public MoveNode? Parent { get; }

    /// <summary>Numeryczne glify adnotacji (NAG), np. 1 dla <c>$1</c>.</summary>
    public List<int> Nags { get; } = [];

    /// <summary>Komentarz emitowany przed numerem/SAN-em tego ruchu (np. wstęp wariantu).</summary>
    public string? CommentBefore { get; set; }

    /// <summary>Komentarz emitowany po SAN-ie i NAG-ach tego ruchu.</summary>
    public string? CommentAfter { get; set; }

    /// <summary>Kontynuacje: [0] główna linia, [1..] warianty. Puste = liść.</summary>
    public List<MoveNode> Variations { get; } = [];

    public bool IsRoot => Parent is null;

    public bool IsLeaf => Variations.Count == 0;
}
