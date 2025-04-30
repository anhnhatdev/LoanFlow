namespace LoanFlow.Application.Features.Loans.DTOs;

public class LoanStatusHistoryDto
{
    public Guid Id { get; set; }
    public string FromStatus { get; set; } = string.Empty;
    public string ToStatus { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public Guid? ChangedByUserId { get; set; }
    public string ChangedByActor { get; set; } = string.Empty;
    public DateTime ChangedAtUtc { get; set; }
    public string Note { get; set; } = string.Empty;
}
