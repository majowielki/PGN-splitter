using AwesomeAssertions;
using PgnSplitter.Domain.Model;
using PgnSplitter.Domain.Parsing;
using PgnSplitter.Exceptions;
using PgnSplitter.Tests.Domain;

namespace PgnSplitter.Tests.Domain;

public sealed class PgnParserTests
{
    [Fact]
    public void Parses_simple_linear_game_into_one_line()
    {
        var game = PgnTestHelpers.ParseSingleGame("1. e4 e5 2. Nf3 Nc6 *");

        PgnTestHelpers.LineStrings(game).Should().ContainSingle()
            .Which.Should().Be("e4 e5 Nf3 Nc6");
    }

    [Fact]
    public void Handles_move_numbers_glued_to_moves()
    {
        var game = PgnTestHelpers.ParseSingleGame("1.e4 e5 2.Nf3");

        PgnTestHelpers.LineStrings(game).Should().ContainSingle()
            .Which.Should().Be("e4 e5 Nf3");
    }

    [Fact]
    public void Splits_first_move_variation_into_two_lines()
    {
        var game = PgnTestHelpers.ParseSingleGame("1. e4 (1. d4 d5) e5 *");

        PgnTestHelpers.LineStrings(game).Should().BeEquivalentTo(["e4 e5", "d4 d5"]);
    }

    [Fact]
    public void Handles_nested_variations()
    {
        var game = PgnTestHelpers.ParseSingleGame("1. e4 e5 (1... c5 2. Nf3 (2. Nc3)) 2. Nf3 *");

        PgnTestHelpers.LineStrings(game).Should()
            .BeEquivalentTo(["e4 e5 Nf3", "e4 c5 Nf3", "e4 c5 Nc3"]);
    }

    [Fact]
    public void Attaches_comment_after_move()
    {
        var game = PgnTestHelpers.ParseSingleGame("1. e4 {najlepszy ruch} e5 *");

        var firstMove = game.Root.Variations[0];
        firstMove.San.Should().Be("e4");
        firstMove.CommentAfter.Should().Be("najlepszy ruch");
    }

    [Fact]
    public void Attaches_leading_comment_as_before_comment_of_first_move()
    {
        var game = PgnTestHelpers.ParseSingleGame("{repertuar białych} 1. e4 e5 *");

        game.Root.Variations[0].CommentBefore.Should().Be("repertuar białych");
    }

    [Fact]
    public void Parses_nags()
    {
        var game = PgnTestHelpers.ParseSingleGame("1. e4 $1 e5 $2 *");

        game.Root.Variations[0].Nags.Should().Equal(1);
    }

    [Fact]
    public void Parses_line_comment_to_end_of_line()
    {
        var game = PgnTestHelpers.ParseSingleGame("1. e4 ; komentarz do końca linii\n e5 *");

        game.Root.Variations[0].CommentAfter.Should().Be("komentarz do końca linii");
    }

    [Fact]
    public void Parses_multiple_games()
    {
        const string pgn = """
            [Event "Gra 1"]

            1. e4 e5 *

            [Event "Gra 2"]

            1. d4 d5 *
            """;

        var games = new PgnParser(pgn).Parse();

        games.Should().HaveCount(2);
        games[0].GetTag("Event").Should().Be("Gra 1");
        games[1].GetTag("Event").Should().Be("Gra 2");
    }

    [Fact]
    public void Reads_starting_side_and_move_number_from_fen()
    {
        const string pgn = """
            [FEN "rnbqkbnr/pp1ppppp/8/2p5/4P3/8/PPPP1PPP/RNBQKBNR w KQkq - 0 2"]
            [SetUp "1"]

            2. Nf3 *
            """;

        var game = PgnTestHelpers.ParseSingleGame(pgn);

        game.StartsWithWhite.Should().BeTrue();
        game.StartMoveNumber.Should().Be(2);
        game.SetupTags.Should().HaveCount(2);
    }

    [Fact]
    public void Detects_black_to_move_from_fen()
    {
        const string pgn = """
            [FEN "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1"]

            1... c5 *
            """;

        var game = PgnTestHelpers.ParseSingleGame(pgn);

        game.StartsWithWhite.Should().BeFalse();
        game.StartMoveNumber.Should().Be(1);
    }

    [Theory]
    [InlineData("1. e4 (e5 *", "niedomknięty")]
    [InlineData("1. e4 e5) *", "nadmiarowe")]
    [InlineData("1. e4 {niedomknięty komentarz *", "niedomknięty komentarz")]
    [InlineData("(1. e4) *", "przed pierwszym ruchem")]
    public void Throws_with_message_on_malformed_input(string pgn, string expectedFragment)
    {
        var act = () => new PgnParser(pgn).Parse();

        act.Should().Throw<PgnParseException>()
            .Which.Message.Should().Contain(expectedFragment);
    }

    [Fact]
    public void Throws_on_unterminated_tag()
    {
        var act = () => new PgnParser("[Event \"brak zamknięcia\n1. e4 *").Parse();

        act.Should().Throw<PgnParseException>();
    }

    [Fact]
    public void Deeply_nested_variations_do_not_overflow_stack()
    {
        const int depth = 5000;
        var sb = new System.Text.StringBuilder("1. e4 ");
        for (var i = 0; i < depth; i++)
        {
            sb.Append("(1. d4 ");
        }

        for (var i = 0; i < depth; i++)
        {
            sb.Append(')');
        }

        sb.Append(" *");

        var act = () => new PgnParser(sb.ToString()).Parse();

        act.Should().NotThrow();
    }

    [Fact]
    public void Very_long_line_does_not_overflow_stack()
    {
        const int plies = 20000;
        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < plies; i++)
        {
            sb.Append("Nf3 Ng1 "); // powtarzalne, nielegalne szachowo, ale strukturalnie poprawne
        }

        sb.Append('*');

        var game = PgnTestHelpers.ParseSingleGame(sb.ToString());
        var lines = PgnTestHelpers.LineStrings(game);

        lines.Should().ContainSingle();
        lines[0].Split(' ').Should().HaveCount(plies * 2);
    }
}
