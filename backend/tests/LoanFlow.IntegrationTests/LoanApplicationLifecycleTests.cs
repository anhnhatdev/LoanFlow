using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using LoanFlow.Api.Controllers;
using LoanFlow.Application.Common.Models;
using LoanFlow.Application.Features.Auth.Commands.Register;
using LoanFlow.Application.Features.Auth.DTOs;
using LoanFlow.Application.Features.Loans.DTOs;
using LoanFlow.Domain.Enums;
using LoanFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LoanFlow.IntegrationTests;

public class LoanApplicationLifecycleTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private static readonly string DbName = "TestLoanLifecycleDb_" + Guid.NewGuid();

    public LoanApplicationLifecycleTests(WebApplicationFactory<Program> factory)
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

    private async Task<string> RegisterAndGetTokenAsync(string email, UserRole role)
    {
        var registerCommand = new RegisterCommand(
            email,
            "SecurePass123!",
            "Test Customer",
            "+15551234567",
            role
        );

        var response = await _client.PostAsJsonAsync("/api/auth/register", registerCommand);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        return body!.Data!.AccessToken;
    }

    [Fact]
    public async Task CreateUploadSubmit_ShouldSucceed_AndProgressStatus()
    {
        // 1. Authenticate Customer
        var token = await RegisterAndGetTokenAsync("bob.smith@example.com", UserRole.Customer);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 2. Create Draft Loan
        var createRequest = new CreateLoanRequest(
            Amount: 50_000_000,
            Purpose: "Home Renovation",
            TermMonths: 24,
            MonthlyIncome: 15_000_000
        );

        var createResponse = await _client.PostAsJsonAsync("/api/loans", createRequest);
        createResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var createBody = await createResponse.Content.ReadFromJsonAsync<ApiResponse<LoanApplicationDto>>();
        createBody.Should().NotBeNull();
        createBody!.Success.Should().BeTrue();
        createBody.Data!.Status.Should().Be("Draft");
        var loanId = createBody.Data.Id;

        // 3. Upload Document
        var multipartContent = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(new byte[] { 1, 2, 3, 4, 5 });
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        multipartContent.Add(fileContent, "file", "id_card.pdf");
        multipartContent.Add(new StringContent("IdCard"), "documentType");

        var uploadResponse = await _client.PostAsync($"/api/loans/{loanId}/documents", multipartContent);
        uploadResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // 4. Submit Loan
        var submitResponse = await _client.PostAsync($"/api/loans/{loanId}/submit", null);
        submitResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var submitBody = await submitResponse.Content.ReadFromJsonAsync<ApiResponse<LoanApplicationDto>>();
        submitBody!.Success.Should().BeTrue();
        submitBody.Data!.Status.Should().Be("Submitted");

        // 5. Get Detail
        var detailResponse = await _client.GetAsync($"/api/loans/{loanId}");
        detailResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var detailBody = await detailResponse.Content.ReadFromJsonAsync<ApiResponse<LoanDetailDto>>();
        detailBody!.Data!.Documents.Should().HaveCount(1);
        detailBody.Data.StatusHistories.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateLoan_ShouldFail_WhenAmountExceedsBorrowingLimit()
    {
        var token = await RegisterAndGetTokenAsync("exceed.limit@example.com", UserRole.Customer);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 10M income * 12 = 120M max capacity. Asking for 300M!
        var createRequest = new CreateLoanRequest(
            Amount: 300_000_000,
            Purpose: "Luxury car purchase",
            TermMonths: 36,
            MonthlyIncome: 10_000_000
        );

        var response = await _client.PostAsJsonAsync("/api/loans", createRequest);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        body!.Success.Should().BeFalse();
        body.ErrorCode.Should().Be("EXCEEDS_MAX_BORROWING_CAPACITY");
    }
}
