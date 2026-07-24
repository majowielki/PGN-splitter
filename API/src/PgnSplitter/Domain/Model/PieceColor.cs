namespace PgnSplitter.Domain.Model;

/// <summary>
/// Kolor figur, którymi gra się dany repertuar. Deklarowany przez użytkownika przy
/// każdym pliku wejściowym (nie wykrywany z treści PGN — patrz plan, sekcja 1.3).
/// </summary>
public enum PieceColor
{
    White,
    Black,
}
