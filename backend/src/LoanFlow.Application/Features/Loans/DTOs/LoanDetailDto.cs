namespace LoanFlow.Application.Features.Loans.DTOs;

public class LoanDetailDto : LoanApplicationDto
{
    public string CustomerPhone { get; set; } = string.Empty;
    public decimal MaxAllowedBorrowingCapacity { get; set; }
    public ICollection<LoanDocumentDto> Documents { get; set; } = new List<LoanDocumentDto>();
    public ICollection<LoanStatusHistoryDto> StatusHistories { get; set; } = new List<LoanStatusHistoryDto>();
    public IReadOnlyCollection<string> AllowedActions { get; set; } = new List<string>();
}
