using FluentAssertions;
using LoanFlow.Application.Features.Admin.Queries.GetDashboardMetrics;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using LoanFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LoanFlow.Application.Tests.Admin;

public class GetDashboardMetricsQueryTests
{
    [Fact]
    public async Task GetDashboardMetrics_ShouldAccuratelyAggregateCountsAndAmounts()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<LoanFlowDbContext>()
            .UseInMemoryDatabase("TestMetricsDb_" + Guid.NewGuid())
            .Options;

        await using var context = new LoanFlowDbContext(options);

        var reviewer = new User("reviewer.metrics@example.com", "hash", "Reviewer Alpha", "+123", UserRole.Reviewer);
        context.Users.Add(reviewer);

        var loan1 = new LoanApplication(Guid.NewGuid(), 50_000_000, "Purpose 1", 12, 10_000_000);
        loan1.SetStatus(LoanStatus.UnderReview);
        loan1.AssignReviewer(reviewer.Id);
        context.LoanApplications.Add(loan1);

        var loan2 = new LoanApplication(Guid.NewGuid(), 100_000_000, "Purpose 2", 24, 20_000_000);
        loan2.SetStatus(LoanStatus.Disbursed);
        context.LoanApplications.Add(loan2);

        await context.SaveChangesAsync();

        var handler = new GetDashboardMetricsQueryHandler(context);

        // Act
        var result = await handler.Handle(new GetDashboardMetricsQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var metrics = result.Data!;

        metrics.TotalApplications.Should().Be(2);
        metrics.TotalRequestedVolume.Should().Be(150_000_000);
        metrics.TotalDisbursedVolume.Should().Be(100_000_000);
        metrics.ReviewerWorkloads.Should().HaveCount(1);
        metrics.ReviewerWorkloads.First().ActiveLoansCount.Should().Be(1);
    }
}
