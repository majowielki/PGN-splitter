using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using PgnSplitter.Controllers;
using PgnSplitter.Models.Dto;

namespace PgnSplitter.Tests.Api;

public sealed class HealthEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory = factory;

    [Fact]
    public async Task Get_health_returns_ok_status()
    {
        var client = _factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        var response = await client.GetAsync("/api/v1/health", ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<HealthStatusDTO>>(ct);
        body.Should().NotBeNull();
        body!.IsSuccess.Should().BeTrue();
        body.Data!.Status.Should().Be("ok");
    }
}
