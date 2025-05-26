using FluentAssertions;
using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Features.Loans.Jobs;
using LoanFlow.Application.Features.Notifications.Services;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using LoanFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace LoanFlow.Application.Tests.Jobs;

public class AutoCancelOverdueApplicationsJobTests
{
    private readonly Mock<ILoanNotificationService> _mockNotificationService;
    private readonly Mock<ILogger<AutoCancelOverdueApplicationsJob>> _mockLogger;

    public AutoCancelOverdueApplicationsJobTests()
    {
        _mockNotificationService = new Mock<ILoanNotificationService>();
        _mockLogger = new Mock<ILogger<AutoCancelOverdueApplicationsJob>>();
    }

    [Fact]
    public async Task ExecuteAsync_ShouldCancelOverduePendingDocuments_AndSkipOtherStatuses()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<LoanFlowDbContext>()
            .UseInMemoryDatabase("TestJobDb_" + Guid.NewGuid())
            .Options;

        await using var context = new LoanFlowDbContext(options);

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AutoCancel:PendingDocumentsDaysLimit"] = "7"
            })
            .Build();

        var customer = new User("overdue.cust@example.com", "hash", "Overdue Customer", "+12345", UserRole.Customer);
        context.Users.Add(customer);

        // 1. Expired PendingDocuments loan (10 days old) -> MUST be cancelled
        var expiredLoan = new LoanApplication(customer.Id, 20_000_000, "Education", 12, 10_000_000);
        expiredLoan.SetStatus(LoanStatus.PendingDocuments);
        expiredLoan.UpdatedAtUtc = DateTime.UtcNow.AddDays(-10);
        context.LoanApplications.Add(expiredLoan);

        // 2. Expired WaitingApproval loan (10 days old) -> DD-04: MUST NOT be cancelled
        var waitingLoan = new LoanApplication(customer.Id, 30_000_000, "Business", 12, 10_000_000);
        waitingLoan.SetStatus(LoanStatus.WaitingApproval);
        waitingLoan.UpdatedAtUtc = DateTime.UtcNow.AddDays(-10);
        context.LoanApplications.Add(waitingLoan);

        // 3. Fresh PendingDocuments loan (2 days old) -> MUST NOT be cancelled
        var freshLoan = new LoanApplication(customer.Id, 15_000_000, "Medical", 12, 10_000_000);
        freshLoan.SetStatus(LoanStatus.PendingDocuments);
        freshLoan.UpdatedAtUtc = DateTime.UtcNow.AddDays(-2);
        context.LoanApplications.Add(freshLoan);

        await context.SaveChangesAsync();

        var job = new AutoCancelOverdueApplicationsJob(
            context,
            _mockNotificationService.Object,
            config,
            _mockLogger.Object
        );

        // Act
        await job.ExecuteAsync();

        // Assert
        var updatedExpiredLoan = await context.LoanApplications.FindAsync(expiredLoan.Id);
        updatedExpiredLoan!.Status.Should().Be(LoanStatus.Cancelled);

        var updatedWaitingLoan = await context.LoanApplications.FindAsync(waitingLoan.Id);
        updatedWaitingLoan!.Status.Should().Be(LoanStatus.WaitingApproval);

        var updatedFreshLoan = await context.LoanApplications.FindAsync(freshLoan.Id);
        updatedFreshLoan!.Status.Should().Be(LoanStatus.PendingDocuments);

        // Verify status history
        var history = await context.LoanStatusHistories
            .FirstOrDefaultAsync(h => h.LoanApplicationId == expiredLoan.Id && h.Action == LoanAction.AutoCancel);
        history.Should().NotBeNull();
        history!.ChangedByActor.Should().Be("SYSTEM");
    }
}
