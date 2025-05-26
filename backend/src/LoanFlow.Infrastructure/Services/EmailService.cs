using LoanFlow.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace LoanFlow.Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly ILogger<EmailService> _logger;

    public EmailService(ILogger<EmailService> logger)
    {
        _logger = logger;
    }

    public async Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        // Mock / SMTP resilient dispatcher logging delivery for dev/demo portfolio
        _logger.LogInformation("Dispatching notification email to {Recipient}. Subject: '{Subject}'", toEmail, subject);

        // Simulate async I/O network roundtrip
        await Task.Delay(50, cancellationToken);

        _logger.LogInformation("Notification email successfully delivered to {Recipient}.", toEmail);
        return true;
    }
}
