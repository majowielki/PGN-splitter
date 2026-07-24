using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using PgnSplitter.Models.Dto;

namespace PgnSplitter.Tests.Api;

public sealed class PgnEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory = factory;

    [Fact]
    public async Task Split_combines_multiple_sources_and_mixes_colors()
    {
        var client = _factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        var request = new
        {
            sources = new[]
            {
                new { name = "white.pgn", pgn = "1. e4 e5 (1... c5) *", color = "White" },
                new { name = "black.pgn", pgn = "1. d4 d5 *", color = "Black" },
            },
            options = new { removePrefixLines = false, seed = 10 },
        };

        var response = await client.PostAsJsonAsync("/api/v1/pgn/split", request, ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<SplitResultDTO>>(ct);
        body.Should().NotBeNull();
        body!.IsSuccess.Should().BeTrue();
        body.Data!.Stats.OutputLines.Should().Be(3);
        body.Data.Stats.WhiteLines.Should().Be(2);
        body.Data.Stats.BlackLines.Should().Be(1);
        body.Data.Stats.SeedUsed.Should().Be(10);
        body.Data.Files.Should().ContainSingle();
        body.Data.Files[0].Pgn.Should().Contain("[Color \"White\"]").And.Contain("[Color \"Black\"]");
    }

    [Fact]
    public async Task Split_returns_400_with_api_response_when_sources_empty()
    {
        var client = _factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        var request = new { sources = Array.Empty<object>(), options = new { } };

        var response = await client.PostAsJsonAsync("/api/v1/pgn/split", request, ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<SplitResultDTO>>(ct);
        body!.IsSuccess.Should().BeFalse();
        body.Errors.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Split_returns_400_on_malformed_pgn()
    {
        var client = _factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        var request = new
        {
            sources = new[] { new { name = "bad.pgn", pgn = "1. e4 (e5 *", color = "White" } },
            options = new { },
        };

        var response = await client.PostAsJsonAsync("/api/v1/pgn/split", request, ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<SplitResultDTO>>(ct);
        body!.IsSuccess.Should().BeFalse();
        body.CorrelationId.Should().NotBeNullOrEmpty();
    }
}
