namespace PgnSplitter.Domain.Parsing;

public enum PgnTokenType
{
    Tag,
    MoveNumber,
    Move,
    Comment,
    Nag,
    VariationStart,
    VariationEnd,
    Result,
}

/// <summary>
/// Pojedynczy token PGN wraz z pozycją początku (1-indeksowana linia i kolumna) do
/// raportowania błędów. Dla <see cref="PgnTokenType.Tag"/> <see cref="Text"/> to wartość
/// tagu, a <see cref="TagName"/> jego nazwa. Dla <see cref="PgnTokenType.Nag"/>
/// <see cref="Text"/> to numer NAG jako tekst.
/// </summary>
public readonly record struct PgnToken(
    PgnTokenType Type,
    string Text,
    int Line,
    int Column,
    string? TagName = null);
