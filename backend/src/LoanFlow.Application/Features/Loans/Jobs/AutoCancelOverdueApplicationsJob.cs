using Hangfire;
using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Features.Notifications.Services;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using LoanFlow.Domain.StateMachine;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace LoanFlow.Application.Features.Loans.Jobs;

public interface IAutoCancelOverdueApplicationsJob
{
    Task ExecuteAsync(CancellationToken cancellationToken = default);
}

public class AutoCancelOverdueApplicationsJob : IAutoCancelOverdueApplicationsJob
{
    private readonly ILoanFlowDbContext _context;
    private readonly ILoanNotificationService _notificationService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AutoCancelOverdueApplicationsJob> _logger;

    public AutoCancelOverdueApplicationsJob(
        ILoanFlowDbContext context,
        ILoanNotificationService notificationService,
        IConfiguration configuration,
        ILogger<AutoCancelOverdueApplicationsJob> logger)
    {
        _context = context;
        _notificationService = notificationService;
        _configuration = configuration;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 3)]
    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var daysLimit = int.TryParse(_configuration["AutoCancel:PendingDocumentsDaysLimit"], out var days) ? days : 7;
        var cutoffDate = DateTime.UtcNow.AddDays(-daysLimit);

        _logger.LogInformation("Starting AutoCancelOverdueApplications job. Cutoff date: {CutoffDate} ({Days} days threshold)", cutoffDate, daysLimit);

        // DD-04: Only PendingDocuments are subject to auto-cancellation
        var overdueLoans = await _context.LoanApplications
            .Include(l => l.Customer)
            .Where(l => l.Status == LoanStatus.PendingDocuments
                     && (l.UpdatedAtUtc ?? l.CreatedAtUtc) < cutoffDate)
            .ToListAsync(cancellationToken);

        if (!overdueLoans.Any())
        {
            _logger.LogInformation("No overdue applications found in PendingDocuments state.");
            return;
        }

        _logger.LogInformation("Found {Count} overdue loan applications to cancel.", overdueLoans.Count);

        foreach (var loan in overdueLoans)
        {
            var previousStatus = loan.Status;
            var nextStatus = LoanStateMachine.GetNextStatus(previousStatus, LoanAction.AutoCancel);

            loan.SetStatus(nextStatus);

            var history = new LoanStatusHistory(
                loan.Id,
                previousStatus,
                nextStatus,
                LoanAction.AutoCancel,
                null,
                "SYSTEM",
                $"Automatically cancelled due to inactivity in PendingDocuments exceeding {daysLimit} days."
            );

            _context.LoanStatusHistories.Add(history);

            if (loan.Customer != null)
            {
                await _notificationService.NotifyStatusChangeAsync(
                    loan,
                    NotificationType.LoanAutoCancelled,
                    loan.Customer.Email,
                    loan.Customer.FullName,
                    $"Application timed out after {daysLimit} days in PendingDocuments without supplementary uploads.",
                    cancellationToken);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Successfully auto-cancelled {Count} overdue applications.", overdueLoans.Count);
    }
}
