namespace PgnSplitter.Interfaces;

/// <summary>
/// Abstrakcja losowości do tasowania linii. Wydzielona (a nie pole <c>Random</c> w serwisie),
/// żeby testy były deterministyczne i żeby uniknąć problemów z <c>Random</c> nie-thread-safe
/// (patrz best practices, pkt 7).
/// </summary>
public interface IShuffleProvider
{
    /// <summary>
    /// Tasuje listę w miejscu. Gdy <paramref name="seed"/> jest null, losuje konkretny seed,
    /// żeby wynik był zawsze odtwarzalny (zwrócony seed można podać ponownie).
    /// </summary>
    /// <returns>Faktycznie użyty seed.</returns>
    int Shuffle<T>(IList<T> items, int? seed);
}
