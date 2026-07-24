using AwesomeAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using PgnSplitter.Domain.Model;
using PgnSplitter.Domain.Randomization;
using PgnSplitter.Exceptions;
using PgnSplitter.Models.Dto;
using PgnSplitter.Services;

namespace PgnSplitter.Tests.Api;

public sealed class PgnSplitServiceTests
{
    private static PgnSplitService CreateService() =>
        new(new FisherYatesShuffleProvider(), NullLogger<PgnSplitService>.Instance);

    private static SplitRequestDTO Request(SplitOptionsDTO? options = null, params PgnSourceDTO[] sources) =>
        new() { Sources = sources, Options = options ?? new SplitOptionsDTO() };

    private static PgnSourceDTO Source(string pgn, PieceColor color, string name = "test.pgn") =>
        new() { Name = name, Pgn = pgn, Color = color };

    [Fact]
    public void Combines_sources_into_one_pool_and_counts_colors()
    {
        var request = Request(
            new SplitOptionsDTO { Seed = 1, RemovePrefixLines = false },
            Source("1. e4 e5 (1... c5) *", PieceColor.White, "white.pgn"),
            Source("1. e4 c6 *", PieceColor.Black, "black.pgn"));

        var result = CreateService().Split(request);

        result.Stats.InputFiles.Should().Be(2);
        result.Stats.OutputLines.Should().Be(3);
        result.Stats.WhiteLines.Should().Be(2);
        result.Stats.BlackLines.Should().Be(1);
    }

    [Fact]
    public void Deduplicates_across_sources()
    {
        var request = Request(
            new SplitOptionsDTO { Seed = 1 },
            Source("1. e4 e5 *", PieceColor.White, "a.pgn"),
            Source("1. e4 e5 *", PieceColor.White, "b.pgn"));

        var result = CreateService().Split(request);

        result.Stats.OutputLines.Should().Be(1);
        result.Stats.DuplicatesRemoved.Should().Be(1);
    }

    [Fact]
    public void Returns_the_seed_used_for_reproducibility()
    {
        var request = Request(
            new SplitOptionsDTO { Seed = 777 },
            Source("1. e4 e5 2. Nf3 Nc6 *", PieceColor.White));

        var result = CreateService().Split(request);

        result.Stats.SeedUsed.Should().Be(777);
    }

    [Fact]
    public void Same_seed_produces_identical_output()
    {
        var request = Request(
            new SplitOptionsDTO { Seed = 555 },
            Source("1. e4 e5 (1... c5) (1... e6) 2. Nf3 *", PieceColor.White),
            Source("1. d4 d5 (1... Nf6) *", PieceColor.Black));

        var first = CreateService().Split(request);
        var second = CreateService().Split(request);

        second.Files.Should().Equal(first.Files);
    }

    [Fact]
    public void Output_contains_both_colors_mixed()
    {
        var request = Request(
            new SplitOptionsDTO { Seed = 3 },
            Source("1. e4 e5 *", PieceColor.White),
            Source("1. d4 d5 *", PieceColor.Black));

        var result = CreateService().Split(request);

        result.Files.Should().ContainSingle();
        result.Files[0].Pgn.Should().Contain("[Color \"White\"]");
        result.Files[0].Pgn.Should().Contain("[Color \"Black\"]");
    }

    [Fact]
    public void Splits_output_into_batches_and_builds_zip_when_over_limit()
    {
        var request = Request(
            new SplitOptionsDTO { Seed = 1, MaxGamesPerFile = 2, RemovePrefixLines = false },
            Source("1. e4 (1. d4) (1. c4) (1. Nf3) (1. g3) *", PieceColor.White));

        var result = CreateService().Split(request);

        result.Stats.OutputLines.Should().Be(5);
        result.Files.Should().HaveCount(3); // 2 + 2 + 1
        result.Stats.OutputFiles.Should().Be(3);
        result.Files.Sum(f => f.LineCount).Should().Be(5);
        result.ZipBase64.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Keeps_single_file_and_no_zip_when_under_limit()
    {
        var request = Request(
            new SplitOptionsDTO { Seed = 1, MaxGamesPerFile = 100 },
            Source("1. e4 e5 *", PieceColor.White));

        var result = CreateService().Split(request);

        result.Files.Should().ContainSingle();
        result.Stats.OutputFiles.Should().Be(1);
        result.ZipBase64.Should().BeNull();
    }

    [Fact]
    public void Throws_business_validation_when_no_lines_extracted()
    {
        var request = Request(sources: Source("[Event \"pusta\"]", PieceColor.White));

        var act = () => CreateService().Split(request);

        act.Should().Throw<BusinessValidationException>();
    }
}
