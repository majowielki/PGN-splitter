using AwesomeAssertions;
using PgnSplitter.Domain.Model;
using PgnSplitter.Domain.Parsing;
using PgnSplitter.Domain.Serialization;
using PgnSplitter.Tests.Domain;

namespace PgnSplitter.Tests.Domain;

public sealed class PgnWriterTests
{
    private static readonly PgnWriteOptions KeepAll = new(StripComments: false, StripNags: false);

    [Fact]
    public void Writes_seven_tag_roster_and_color_tag()
    {
        var lines = PgnTestHelpers.ToParsedLines(PgnTestHelpers.ParseSingleGame("1. e4 e5 *"), PieceColor.Black, "caro.pgn");

        var pgn = PgnWriter.Write(lines, KeepAll);

        pgn.Should().Contain("[Event \"caro.pgn — Black — line 1/1\"]");
        pgn.Should().Contain("[Color \"Black\"]");
        pgn.Should().Contain("[Result \"*\"]");
    }

    [Fact]
    public void Numbers_white_and_black_moves_correctly()
    {
        var lines = PgnTestHelpers.ToParsedLines(PgnTestHelpers.ParseSingleGame("1. e4 e5 2. Nf3 Nc6 *"), PieceColor.White);

        var pgn = PgnWriter.Write(lines, KeepAll);

        pgn.Should().Contain("1. e4 e5 2. Nf3 Nc6 *");
    }

    [Fact]
    public void Numbers_from_black_to_move_start_position()
    {
        const string source = """
            [FEN "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1"]

            1... c5 2. Nf3 e6 *
            """;
        var lines = PgnTestHelpers.ToParsedLines(PgnTestHelpers.ParseSingleGame(source), PieceColor.Black);

        var pgn = PgnWriter.Write(lines, KeepAll);

        pgn.Should().Contain("1... c5 2. Nf3 e6");
        pgn.Should().Contain("[FEN ");
    }

    [Fact]
    public void Preserves_comments_and_nags_by_default()
    {
        var lines = PgnTestHelpers.ToParsedLines(PgnTestHelpers.ParseSingleGame("1. e4 $1 {dobry} e5 *"), PieceColor.White);

        var pgn = PgnWriter.Write(lines, KeepAll);

        pgn.Should().Contain("$1");
        pgn.Should().Contain("{dobry}");
    }

    [Fact]
    public void Strips_comments_and_nags_when_requested()
    {
        var lines = PgnTestHelpers.ToParsedLines(PgnTestHelpers.ParseSingleGame("1. e4 $1 {dobry} e5 *"), PieceColor.White);

        var pgn = PgnWriter.Write(lines, new PgnWriteOptions(StripComments: true, StripNags: true));

        pgn.Should().NotContain("$1");
        pgn.Should().NotContain("{dobry}");
    }

    [Fact]
    public void Wraps_long_move_text_within_line_limit()
    {
        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < 60; i++)
        {
            sb.Append("Nf3 Ng8 Nf6 Ng1 ");
        }

        sb.Append('*');
        var lines = PgnTestHelpers.ToParsedLines(PgnTestHelpers.ParseSingleGame(sb.ToString()), PieceColor.White);

        var pgn = PgnWriter.Write(lines, KeepAll);

        var movetextLines = pgn.Split('\n').Where(l => !l.StartsWith('[') && l.Length > 0);
        movetextLines.Should().OnlyContain(l => l.Length <= 80);
    }

    [Fact]
    public void Round_trip_preserves_move_sequences()
    {
        var game = PgnTestHelpers.ParseSingleGame("1. e4 e5 (1... c5 2. Nf3) 2. Nf3 {dobry} Nc6 *");
        var original = PgnTestHelpers.LineStrings(game);
        var lines = PgnTestHelpers.ToParsedLines(game, PieceColor.White);

        var pgn = PgnWriter.Write(lines, KeepAll);
        var reparsed = new PgnParser(pgn).Parse();
        var roundTripped = reparsed.SelectMany(PgnTestHelpers.LineStrings).ToList();

        roundTripped.Should().BeEquivalentTo(original);
    }
}
