using LoanFlow.Domain.Common;
using LoanFlow.Domain.Enums;

namespace LoanFlow.Domain.Entities;

public class LoanDocument : BaseEntity
{
    public Guid LoanApplicationId { get; private set; }
    public DocumentType DocumentType { get; private set; }
    public string FileName { get; private set; } = string.Empty;
    public string FilePath { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long FileSizeBytes { get; private set; }
    public DateTime UploadedAtUtc { get; private set; } = DateTime.UtcNow;

    // Navigation
    public LoanApplication? LoanApplication { get; private set; }

    private LoanDocument() { } // For EF Core

    public LoanDocument(Guid loanApplicationId, DocumentType documentType, string fileName, string filePath, string contentType, long fileSizeBytes)
    {
        LoanApplicationId = loanApplicationId;
        DocumentType = documentType;
        FileName = fileName.Trim();
        FilePath = filePath.Trim();
        ContentType = contentType.Trim();
        FileSizeBytes = fileSizeBytes;
        UploadedAtUtc = DateTime.UtcNow;
    }
}
