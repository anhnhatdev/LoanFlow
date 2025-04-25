namespace LoanFlow.Application.Features.Loans.DTOs;

public class LoanDocumentDto
{
    public Guid Id { get; set; }
    public Guid LoanApplicationId { get; set; }
    public string DocumentType { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime UploadedAtUtc { get; set; }
}
