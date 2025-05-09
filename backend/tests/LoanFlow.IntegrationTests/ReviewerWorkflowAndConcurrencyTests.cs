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

public class ReviewerWorkflowAndConcurrencyTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private static readonly string DbName = "TestReviewerWorkflowDb_" + Guid.NewGuid();

    public ReviewerWorkflowAndConcurrencyTests(WebApplicationFactory<Program> factory)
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

    private async Task<(string Token, Guid UserId)> RegisterAndGetTokenAsync(string email, string fullName, UserRole role)
    {
        var registerCommand = new RegisterCommand(
            email,
            "SecurePass123!",
            fullName,
            "+15559876543",
            role
        );

        var response = await _client.PostAsJsonAsync("/api/auth/register", registerCommand);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        return (body!.Data!.AccessToken, body.Data.UserId);
    }

    [Fact]
    public async Task ReviewerWorkflow_RequestDocs_Resubmit_ProposeApprove_ShouldTransitionCorrectly()
    {
        // 1. Setup Admin, Reviewer, and Customer
        var (adminToken, _) = await RegisterAndGetTokenAsync("admin.reviewerflow@example.com", "Admin User", UserRole.Admin);
        var (reviewerToken, reviewerId) = await RegisterAndGetTokenAsync("reviewer.dan@example.com", "Dan Reviewer", UserRole.Reviewer);
        var (customerToken, _) = await RegisterAndGetTokenAsync("cust.emily@example.com", "Emily Customer", UserRole.Customer);

        // 2. Customer creates and submits loan
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var createRes = await _client.PostAsJsonAsync("/api/loans", new CreateLoanRequest(40_000_000, "Business", 12, 10_000_000));
        var createBody = await createRes.Content.ReadFromJsonAsync<ApiResponse<LoanApplicationDto>>();
        var loanId = createBody!.Data!.Id;

        // Upload doc
        var multipartContent = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(new byte[] { 1, 2, 3 });
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        multipartContent.Add(fileContent, "file", "statement.pdf");
        multipartContent.Add(new StringContent("IncomeProof"), "documentType");
        await _client.PostAsync($"/api/loans/{loanId}/documents", multipartContent);

        // Submit
        await _client.PostAsync($"/api/loans/{loanId}/submit", null);

        // 3. Admin assigns Reviewer
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var assignRes = await _client.PostAsJsonAsync($"/api/reviewer/loans/{loanId}/assign", new AssignReviewerRequest(reviewerId));
        assignRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var assignBody = await assignRes.Content.ReadFromJsonAsync<ApiResponse<LoanApplicationDto>>();
        assignBody!.Data!.Status.Should().Be("UnderReview");
        assignBody.Data.ReviewerId.Should().Be(reviewerId);

        // 4. Reviewer requests more documents
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", reviewerToken);
        var reqDocsRes = await _client.PostAsJsonAsync($"/api/reviewer/loans/{loanId}/request-docs", 
            new RequestMoreDocsRequest("Please provide latest 3 months bank statements", "Income proof incomplete"));
        reqDocsRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var reqDocsBody = await reqDocsRes.Content.ReadFromJsonAsync<ApiResponse<LoanApplicationDto>>();
        reqDocsBody!.Data!.Status.Should().Be("PendingDocuments");

        // 5. Customer uploads supplementary doc and resubmits
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var resubmitRes = await _client.PostAsJsonAsync($"/api/reviewer/loans/{loanId}/resubmit-docs", 
            new ResubmitDocsRequest("Uploaded bank statements as requested."));
        resubmitRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var resubmitBody = await resubmitRes.Content.ReadFromJsonAsync<ApiResponse<LoanApplicationDto>>();
        resubmitBody!.Data!.Status.Should().Be("UnderReview");

        // 6. Reviewer proposes approval
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", reviewerToken);
        var proposeRes = await _client.PostAsJsonAsync($"/api/reviewer/loans/{loanId}/propose-approve", 
            new ProposeDecisionRequest("Credit score high and income verified. Recommendation: Approve."));
        proposeRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var proposeBody = await proposeRes.Content.ReadFromJsonAsync<ApiResponse<LoanApplicationDto>>();
        proposeBody!.Data!.Status.Should().Be("WaitingApproval");
    }
}
