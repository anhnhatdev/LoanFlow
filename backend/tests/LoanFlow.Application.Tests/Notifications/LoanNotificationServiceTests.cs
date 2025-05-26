using FluentAssertions;
using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Features.Notifications.Services;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using LoanFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace LoanFlow.Application.Tests.Notifications;

public class LoanNotificationServiceTests
{
    private readonly Mock<IEmailService> _mockEmailService;
    private readonly Mock<ILogger<LoanNotificationService>> _mockLogger;

    public LoanNotificationServiceTests()
    {
        _mockEmailService = new Mock<IEmailService>();
        _mockLogger = new Mock<ILogger<LoanNotificationService>>();
    }

    [Fact]
    public async Task NotifyStatusChangeAsync_ShouldRecordSentNotification_WhenEmailSucceeds()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<LoanFlowDbContext>()
            .UseInMemoryDatabase("TestNotifDb_" + Guid.NewGuid())
            .Options;

        await using var context = new LoanFlowDbContext(options);

        var loan = new LoanApplication(Guid.NewGuid(), 50_000_000, "Home Renovation", 24, 15_000_000);
        context.LoanApplications.Add(loan);
        await context.SaveChangesAsync();

        _mockEmailService.Setup(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var service = new LoanNotificationService(context, _mockEmailService.Object, _mockLogger.Object);

        // Act
        await service.NotifyStatusChangeAsync(loan, NotificationType.LoanApproved, "customer@example.com", "John Doe");

        // Assert
        var savedNotif = await context.Notifications.FirstOrDefaultAsync(n => n.LoanApplicationId == loan.Id);
        savedNotif.Should().NotBeNull();
        savedNotif!.Status.Should().Be(NotificationStatus.Sent);
        savedNotif.RecipientEmail.Should().Be("customer@example.com");
    }

    [Fact]
    public async Task NotifyStatusChangeAsync_ShouldRecordFailedStatus_WhenEmailThrows()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<LoanFlowDbContext>()
            .UseInMemoryDatabase("TestNotifDb_" + Guid.NewGuid())
            .Options;

        await using var context = new LoanFlowDbContext(options);

        var loan = new LoanApplication(Guid.NewGuid(), 50_000_000, "Home Renovation", 24, 15_000_000);
        context.LoanApplications.Add(loan);
        await context.SaveChangesAsync();

        _mockEmailService.Setup(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException("SMTP Server Unreachable"));

        var service = new LoanNotificationService(context, _mockEmailService.Object, _mockLogger.Object);

        // Act
        await service.NotifyStatusChangeAsync(loan, NotificationType.LoanSubmitted, "customer@example.com", "John Doe");

        // Assert
        var savedNotif = await context.Notifications.FirstOrDefaultAsync(n => n.LoanApplicationId == loan.Id);
        savedNotif.Should().NotBeNull();
        savedNotif!.Status.Should().Be(NotificationStatus.Failed);
        savedNotif.RetryCount.Should().Be(1);
        savedNotif.LastError.Should().Contain("SMTP Server Unreachable");
    }
}
