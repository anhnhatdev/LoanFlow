using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;

namespace LoanFlow.Application.Features.Notifications.Services;

public interface ILoanNotificationService
{
    Task NotifyStatusChangeAsync(
        LoanApplication loan,
        NotificationType type,
        string recipientEmail,
        string customerName,
        string? additionalNotes = null,
        CancellationToken cancellationToken = default);
}
