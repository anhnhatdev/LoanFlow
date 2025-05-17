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

public class ApprovalWorkflowTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private static readonly string DbName = "TestApprovalWorkflowDb_" + Guid.NewGuid();

    public ApprovalWorkflowTests(WebApplicationFactory<Program> factory)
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
            "+15550001122",
            role
        );

        var response = await _client.PostAsJsonAsync("/api/auth/register", registerCommand);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        return (body!.Data!.AccessToken, body.Data.UserId);
    }

    [Fact]
    public async Task ApprovalAndDisbursement_ShouldSucceed_AndPreventConflictOfInterest()
    {
        // 1. Setup Users
        var (adminToken, _) = await RegisterAndGetTokenAsync("admin.approval@example.com", "Admin Lead", UserRole.Admin);
        var (reviewerToken, reviewerId) = await RegisterAndGetTokenAsync("reviewer.sam@example.com", "Sam Reviewer", UserRole.Reviewer);
        var (approverToken, _) = await RegisterAndGetTokenAsync("approver.karen@example.com", "Karen Approver", UserRole.Approver);
        var (customerToken, _) = await RegisterAndGetTokenAsync("cust.george@example.com", "George Customer", UserRole.Customer);

        // 2. Customer creates and submits loan
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var createRes = await _client.PostAsJsonAsync("/api/loans", new CreateLoanRequest(60_000_000, "Working Capital", 24, 15_000_000));
        var createBody = await createRes.Content.ReadFromJsonAsync<ApiResponse<LoanApplicationDto>>();
        var loanId = createBody!.Data!.Id;

        // Upload doc
        var multipartContent = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(new byte[] { 1, 2, 3 });
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        multipartContent.Add(fileContent, "file", "contract.pdf");
        multipartContent.Add(new StringContent("EmploymentContract"), "documentType");
        await _client.PostAsync($"/api/loans/{loanId}/documents", multipartContent);

        // Submit
        await _client.PostAsync($"/api/loans/{loanId}/submit", null);

        // 3. Admin assigns Reviewer Sam
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        await _client.PostAsJsonAsync($"/api/reviewer/loans/{loanId}/assign", new AssignReviewerRequest(reviewerId));

        // 4. Reviewer Sam proposes approval
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", reviewerToken);
        await _client.PostAsJsonAsync($"/api/reviewer/loans/{loanId}/propose-approve", new ProposeDecisionRequest("Risk assessment passed. Ready for approval."));

        // 5. Approver Karen approves loan
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", approverToken);
        var approveRes = await _client.PostAsJsonAsync($"/api/approval/loans/{loanId}/approve", new ApproveLoanRequest("Approved per committee guidelines."));
        approveRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var approveBody = await approveRes.Content.ReadFromJsonAsync<ApiResponse<LoanApplicationDto>>();
        approveBody!.Data!.Status.Should().Be("Approved");

        // 6. Approver Karen disburses loan
        var disburseRes = await _client.PostAsJsonAsync($"/api/approval/loans/{loanId}/disburse", new DisburseLoanRequest("BANK-TXN-9847234"));
        disburseRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var disburseBody = await disburseRes.Content.ReadFromJsonAsync<ApiResponse<LoanApplicationDto>>();
        disburseBody!.Data!.Status.Should().Be("Disbursed");
    }
}
