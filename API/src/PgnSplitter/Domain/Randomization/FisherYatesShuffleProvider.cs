using PgnSplitter.Interfaces;

namespace PgnSplitter.Domain.Randomization;

/// <summary>
/// Tasowanie Fisher–Yates. Bezstanowe (brak pola <c>Random</c>), więc bezpieczne jako Singleton.
/// Przy braku seedu losuje go z <see cref="Random.Shared"/> (thread-safe), a samo tasowanie
/// robi lokalnym <see cref="Random"/> — dzięki temu dla danego seedu wynik jest powtarzalny.
/// </summary>
public sealed class FisherYatesShuffleProvider : IShuffleProvider
{
    public int Shuffle<T>(IList<T> items, int? seed)
    {
        var actualSeed = seed ?? Random.Shared.Next();
        var rng = new Random(actualSeed);

        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }

        return actualSeed;
    }
}
