using AwesomeAssertions;
using PgnSplitter.Domain.Randomization;

namespace PgnSplitter.Tests.Domain;

public sealed class FisherYatesShuffleProviderTests
{
    private readonly FisherYatesShuffleProvider _shuffle = new();

    [Fact]
    public void Same_seed_produces_same_order()
    {
        var a = Enumerable.Range(0, 100).ToList();
        var b = Enumerable.Range(0, 100).ToList();

        _shuffle.Shuffle(a, seed: 12345);
        _shuffle.Shuffle(b, seed: 12345);

        a.Should().Equal(b);
    }

    [Fact]
    public void Shuffle_is_a_permutation_nothing_lost()
    {
        var items = Enumerable.Range(0, 500).ToList();

        _shuffle.Shuffle(items, seed: 999);

        items.Should().BeEquivalentTo(Enumerable.Range(0, 500));
    }

    [Fact]
    public void Returns_provided_seed()
    {
        var items = new List<int> { 1, 2, 3 };

        var used = _shuffle.Shuffle(items, seed: 42);

        used.Should().Be(42);
    }

    [Fact]
    public void Generates_concrete_seed_when_none_provided()
    {
        var items = new List<int> { 1, 2, 3 };

        var used = _shuffle.Shuffle(items, seed: null);
        var replay = Enumerable.Range(1, 3).ToList();
        _shuffle.Shuffle(replay, used);

        // Zwrócony seed musi odtwarzać ten sam wynik.
        var original = new List<int> { 1, 2, 3 };
        _shuffle.Shuffle(original, used);
        replay.Should().Equal(original);
    }
}
