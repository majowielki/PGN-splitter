using AwesomeAssertions;
using PgnSplitter.Domain.Model;
using PgnSplitter.Domain.Splitting;
using PgnSplitter.Tests.Domain;

namespace PgnSplitter.Tests.Domain;

public sealed class LineDeduplicatorTests
{
    private static List<ParsedLine> Lines(params (string Pgn, PieceColor Color)[] sources) =>
        sources
            .SelectMany(s => PgnTestHelpers.ToParsedLines(PgnTestHelpers.ParseSingleGame(s.Pgn), s.Color))
            .ToList();

    [Fact]
    public void Removes_exact_duplicate_lines()
    {
        var lines = Lines(("1. e4 e5 *", PieceColor.White), ("1. e4 e5 *", PieceColor.White));

        var result = LineDeduplicator.Deduplicate(lines, removePrefixLines: false);

        result.Lines.Should().ContainSingle();
        result.DuplicatesRemoved.Should().Be(1);
    }

    [Fact]
    public void Keeps_same_moves_of_different_colors_as_distinct()
    {
        var lines = Lines(("1. e4 e5 *", PieceColor.White), ("1. e4 e5 *", PieceColor.Black));

        var result = LineDeduplicator.Deduplicate(lines, removePrefixLines: true);

        result.Lines.Should().HaveCount(2);
        result.DuplicatesRemoved.Should().Be(0);
    }

    [Fact]
    public void Treats_annotation_suffixes_as_same_line()
    {
        var lines = Lines(("1. e4! e5 *", PieceColor.White), ("1. e4 e5 *", PieceColor.White));

        var result = LineDeduplicator.Deduplicate(lines, removePrefixLines: false);

        result.DuplicatesRemoved.Should().Be(1);
    }

    [Fact]
    public void Removes_strict_prefix_line()
    {
        var lines = Lines(("1. e4 e5 *", PieceColor.White), ("1. e4 e5 2. Nf3 *", PieceColor.White));

        var result = LineDeduplicator.Deduplicate(lines, removePrefixLines: true);

        result.Lines.Should().ContainSingle()
            .Which.Moves.Should().HaveCount(3);
        result.PrefixesRemoved.Should().Be(1);
    }

    [Fact]
    public void Keeps_prefix_line_when_option_disabled()
    {
        var lines = Lines(("1. e4 e5 *", PieceColor.White), ("1. e4 e5 2. Nf3 *", PieceColor.White));

        var result = LineDeduplicator.Deduplicate(lines, removePrefixLines: false);

        result.Lines.Should().HaveCount(2);
        result.PrefixesRemoved.Should().Be(0);
    }

    [Fact]
    public void Keeps_prefix_line_that_ends_with_comment()
    {
        var lines = Lines(("1. e4 e5 {kluczowa pozycja} *", PieceColor.White), ("1. e4 e5 2. Nf3 *", PieceColor.White));

        var result = LineDeduplicator.Deduplicate(lines, removePrefixLines: true);

        result.Lines.Should().HaveCount(2);
        result.PrefixesRemoved.Should().Be(0);
    }

    [Fact]
    public void Does_not_remove_prefix_across_different_colors()
    {
        var lines = Lines(("1. e4 e5 *", PieceColor.White), ("1. e4 e5 2. Nf3 *", PieceColor.Black));

        var result = LineDeduplicator.Deduplicate(lines, removePrefixLines: true);

        result.Lines.Should().HaveCount(2);
        result.PrefixesRemoved.Should().Be(0);
    }
}
