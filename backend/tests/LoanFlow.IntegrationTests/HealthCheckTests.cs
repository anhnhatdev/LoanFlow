using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LoanFlow.Application.Common.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace LoanFlow.IntegrationTests;

public class HealthCheckTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public HealthCheckTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetHealth_ShouldReturnOk_AndIncludeCorrelationId()
    {
        // Act
        var response = await _client.GetAsync("/api/health");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Contains("X-Correlation-ID").Should().BeTrue();

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        body.Should().NotBeNull();
        body!.Success.Should().BeTrue();
        body.Message.Should().Be("LoanFlow service is healthy");
    }
}
