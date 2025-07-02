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

public class OptimisticConcurrencyConflictTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private static readonly string DbName = "TestConcurrencyConflictDb_" + Guid.NewGuid();

    public OptimisticConcurrencyConflictTests(WebApplicationFactory<Program> factory)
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
            "Reviewer User",
            "+15551122334",
            role
        );

        var response = await _client.PostAsJsonAsync("/api/auth/register", registerCommand);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        return body!.Data!.AccessToken;
    }

    [Fact]
    public async Task DoubleDecision_ShouldFail_WhenSecondUserAttemptsActionOnTransitedState()
    {
        // 1. Setup Admin, Reviewer 1, Reviewer 2, Customer
        var adminToken = await RegisterAndGetTokenAsync("admin.concur@example.com", UserRole.Admin);
        var reviewerToken1 = await RegisterAndGetTokenAsync("reviewer1.concur@example.com", UserRole.Reviewer);
        var reviewerToken2 = await RegisterAndGetTokenAsync("reviewer2.concur@example.com", UserRole.Reviewer);
        var customerToken = await RegisterAndGetTokenAsync("cust.concur@example.com", UserRole.Customer);

        // 2. Customer creates and submits loan
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var createRes = await _client.PostAsJsonAsync("/api/loans", new CreateLoanRequest(50_000_000, "Working Capital", 24, 15_000_000));
        var createBody = await createRes.Content.ReadFromJsonAsync<ApiResponse<LoanApplicationDto>>();
        var loanId = createBody!.Data!.Id;

        // Upload and submit
        var multipartContent = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(new byte[] { 1, 2, 3 });
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        multipartContent.Add(fileContent, "file", "proof.pdf");
        multipartContent.Add(new StringContent("IncomeProof"), "documentType");
        await _client.PostAsync($"/api/loans/{loanId}/documents", multipartContent);
        await _client.PostAsync($"/api/loans/{loanId}/submit", null);

        // 3. Admin assigns Reviewer 1
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var userId1 = (await _client.GetFromJsonAsync<ApiResponse<List<UserDto>>>("/api/admin/users?role=Reviewer"))!.Data!.First(u => u.Email == "reviewer1.concur@example.com").Id;
        await _client.PostAsJsonAsync($"/api/reviewer/loans/{loanId}/assign", new AssignReviewerRequest(userId1));

        // 4. Reviewer 1 proposes approve -> loan moves to WaitingApproval
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", reviewerToken1);
        var proposeRes1 = await _client.PostAsJsonAsync($"/api/reviewer/loans/{loanId}/propose-approve", new ProposeDecisionRequest("Looks good"));
        proposeRes1.StatusCode.Should().Be(HttpStatusCode.OK);

        // 5. Reviewer 1 (or another reviewer) concurrently tries to execute another action on the now-WaitingApproval loan (e.g. request docs)
        var secondActionRes = await _client.PostAsJsonAsync($"/api/reviewer/loans/{loanId}/request-docs", 
            new RequestMoreDocsRequest("Need more docs", "Wait a second"));
        
        // Assert: MUST fail with 400 Bad Request because current status WaitingApproval does not allow RequestMoreDocs
        secondActionRes.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errorBody = await secondActionRes.Content.ReadFromJsonAsync<ApiResponse<object>>();
        errorBody!.Success.Should().BeFalse();
        errorBody.ErrorCode.Should().Be("INVALID_STATE_TRANSITION");
    }
}
