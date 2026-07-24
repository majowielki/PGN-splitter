namespace PgnSplitter.Domain.Model;

/// <summary>Para tag-wartość z sekcji nagłówka PGN, np. <c>[Event "..."]</c>.</summary>
public sealed record PgnTag(string Name, string Value);
