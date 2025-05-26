using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace LoanFlow.Application.Features.Notifications.Services;

public class LoanNotificationService : ILoanNotificationService
{
    private readonly ILoanFlowDbContext _context;
    private readonly IEmailService _emailService;
    private readonly ILogger<LoanNotificationService> _logger;

    public LoanNotificationService(
        ILoanFlowDbContext context,
        IEmailService emailService,
        ILogger<LoanNotificationService> logger)
    {
        _context = context;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task NotifyStatusChangeAsync(
        LoanApplication loan,
        NotificationType type,
        string recipientEmail,
        string customerName,
        string? additionalNotes = null,
        CancellationToken cancellationToken = default)
    {
        var (subject, body) = BuildEmailContent(loan, type, customerName, additionalNotes);

        var notification = new Notification(
            loan.Id,
            type,
            recipientEmail,
            subject,
            body
        );

        _context.Notifications.Add(notification);

        try
        {
            var sent = await _emailService.SendEmailAsync(recipientEmail, subject, body, cancellationToken);
            if (sent)
            {
                notification.MarkAsSent();
            }
            else
            {
                notification.RecordFailure("Email service returned false status.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send notification email to {Recipient}", recipientEmail);
            notification.RecordFailure(ex.Message);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private static (string Subject, string Body) BuildEmailContent(
        LoanApplication loan,
        NotificationType type,
        string customerName,
        string? additionalNotes)
    {
        return type switch
        {
            NotificationType.LoanSubmitted => (
                $"[LoanFlow] Application Received - Loan #{loan.Id.ToString()[..8]}",
                $"<p>Dear {customerName},</p><p>We have successfully received your loan application for <strong>{loan.Amount:N0} VND</strong>. Our underwriting team is currently reviewing your documents.</p>"
            ),
            NotificationType.DocumentsRequested => (
                $"[LoanFlow] Action Required: Additional Documents Requested for Loan #{loan.Id.ToString()[..8]}",
                $"<p>Dear {customerName},</p><p>Your reviewer has requested additional documents before we can proceed with your application.</p><p><strong>Reviewer remarks:</strong> {additionalNotes}</p><p>Please log in to your portal to upload the requested files.</p>"
            ),
            NotificationType.LoanApproved => (
                $"[LoanFlow] Congratulations! Your Loan #{loan.Id.ToString()[..8]} has been Approved",
                $"<p>Dear {customerName},</p><p>Great news! Your loan application for <strong>{loan.Amount:N0} VND</strong> has been approved. Disbursement will follow shortly.</p>"
            ),
            NotificationType.LoanRejected => (
                $"[LoanFlow] Update Regarding Your Loan Application #{loan.Id.ToString()[..8]}",
                $"<p>Dear {customerName},</p><p>After careful review, we regret to inform you that we are unable to approve your application at this time.</p><p><strong>Reason:</strong> {additionalNotes}</p>"
            ),
            NotificationType.LoanDisbursed => (
                $"[LoanFlow] Funds Disbursed for Loan #{loan.Id.ToString()[..8]}",
                $"<p>Dear {customerName},</p><p>The approved funds of <strong>{loan.Amount:N0} VND</strong> have been transferred to your designated account.</p>"
            ),
            NotificationType.LoanAutoCancelled => (
                $"[LoanFlow] Notice: Loan Application #{loan.Id.ToString()[..8]} Cancelled",
                $"<p>Dear {customerName},</p><p>Your application was automatically cancelled because requested supplementary documents were not provided within the allotted timeframe.</p>"
            ),
            _ => (
                $"[LoanFlow] Status Update for Loan #{loan.Id.ToString()[..8]}",
                $"<p>Dear {customerName},</p><p>Your loan application status has been updated to <strong>{loan.Status}</strong>.</p>"
            )
        };
    }
}
