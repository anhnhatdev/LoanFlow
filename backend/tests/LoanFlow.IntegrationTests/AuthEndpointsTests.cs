using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using LoanFlow.Application.Common.Models;
using LoanFlow.Application.Features.Auth.Commands.Login;
using LoanFlow.Application.Features.Auth.Commands.RefreshToken;
using LoanFlow.Application.Features.Auth.Commands.Register;
using LoanFlow.Application.Features.Auth.DTOs;
using LoanFlow.Domain.Enums;
using LoanFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LoanFlow.IntegrationTests;

public class AuthEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private static readonly string DbName = "TestAuthDb_" + Guid.NewGuid();

    public AuthEndpointsTests(WebApplicationFactory<Program> factory)
    {
        var customFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<LoanFlowDbContext>));
                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<LoanFlowDbContext>(options =>
                {
                    options.UseInMemoryDatabase(DbName);
                });
            });
        });

        _client = customFactory.CreateClient();
    }

    [Fact]
    public async Task RegisterAndLogin_ShouldSucceed_AndReturnValidTokens()
    {
        // 1. Register User
        var registerCommand = new RegisterCommand(
            "alice.johnson@example.com",
            "SecurePass123!",
            "Alice Johnson",
            "+15551234567",
            UserRole.Customer
        );

        var regResponse = await _client.PostAsJsonAsync("/api/auth/register", registerCommand);
        regResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var regBody = await regResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        regBody.Should().NotBeNull();
        regBody!.Success.Should().BeTrue();
        regBody.Data!.Email.Should().Be("alice.johnson@example.com");
        regBody.Data.AccessToken.Should().NotBeNullOrEmpty();
        regBody.Data.RefreshToken.Should().NotBeNullOrEmpty();

        // 2. Login User
        var loginCommand = new LoginCommand("alice.johnson@example.com", "SecurePass123!");
        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginCommand);
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var loginBody = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        loginBody.Should().NotBeNull();
        loginBody!.Success.Should().BeTrue();
        loginBody.Data!.AccessToken.Should().NotBeNullOrEmpty();

        // 3. Refresh Token
        var refreshCommand = new RefreshTokenCommand(loginBody.Data.AccessToken, loginBody.Data.RefreshToken);
        var refreshResponse = await _client.PostAsJsonAsync("/api/auth/refresh-token", refreshCommand);
        refreshResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var refreshBody = await refreshResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        refreshBody.Should().NotBeNull();
        refreshBody!.Success.Should().BeTrue();
        refreshBody.Data!.RefreshToken.Should().NotBe(loginBody.Data.RefreshToken); // Token rotated!
    }

    [Fact]
    public async Task Login_ShouldFail_WithInvalidCredentials()
    {
        var loginCommand = new LoginCommand("nonexistent@example.com", "WrongPassword123!");
        var response = await _client.PostAsJsonAsync("/api/auth/login", loginCommand);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        body.Should().NotBeNull();
        body!.Success.Should().BeFalse();
        body.ErrorCode.Should().Be("INVALID_CREDENTIALS");
    }
}
