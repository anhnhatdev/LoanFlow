using FluentValidation;
using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Features.Loans.DTOs;
using LoanFlow.Domain.Common;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LoanFlow.Application.Features.Loans.Commands.UploadDocument;

public record UploadDocumentCommand(
    Guid LoanApplicationId,
    Guid UserId,
    DocumentType DocumentType,
    Stream FileStream,
    string FileName,
    string ContentType
) : IRequest<Result<LoanDocumentDto>>;

public class UploadDocumentCommandHandler : IRequestHandler<UploadDocumentCommand, Result<LoanDocumentDto>>
{
    private readonly ILoanFlowDbContext _context;
    private readonly IFileStorageService _fileStorageService;

    public UploadDocumentCommandHandler(ILoanFlowDbContext context, IFileStorageService fileStorageService)
    {
        _context = context;
        _fileStorageService = fileStorageService;
    }

    public async Task<Result<LoanDocumentDto>> Handle(UploadDocumentCommand request, CancellationToken cancellationToken)
    {
        var loan = await _context.LoanApplications
            .Include(l => l.Documents)
            .FirstOrDefaultAsync(l => l.Id == request.LoanApplicationId, cancellationToken);

        if (loan is null)
        {
            return Result<LoanDocumentDto>.Failure("Loan application not found.", "LOAN_NOT_FOUND");
        }

        // Check ownership or staff access
        if (loan.CustomerId != request.UserId)
        {
            var user = await _context.Users.FindAsync(new object[] { request.UserId }, cancellationToken);
            if (user == null || user.Role == UserRole.Customer)
            {
                return Result<LoanDocumentDto>.Failure("You do not have permission to upload documents for this loan.", "UNAUTHORIZED_ACCESS");
            }
        }

        // Only allow uploads in Draft, Submitted, or PendingDocuments status
        if (loan.Status is not (LoanStatus.Draft or LoanStatus.Submitted or LoanStatus.PendingDocuments))
        {
            return Result<LoanDocumentDto>.Failure($"Cannot upload documents to a loan in status '{loan.Status}'.", "INVALID_STATUS_FOR_UPLOAD");
        }

        // Save file via storage service
        var uploadResult = await _fileStorageService.SaveFileAsync(
            request.FileStream,
            request.FileName,
            request.ContentType,
            cancellationToken);

        if (!uploadResult.IsSuccess)
        {
            return Result<LoanDocumentDto>.Failure(uploadResult.ErrorMessage!, uploadResult.ErrorCode);
        }

        var (filePath, fileName, fileSize) = uploadResult.Data;

        var document = new LoanDocument(
            loan.Id,
            request.DocumentType,
            fileName,
            filePath,
            request.ContentType,
            fileSize);

        loan.AddDocument(document);
        _context.LoanDocuments.Add(document);

        await _context.SaveChangesAsync(cancellationToken);

        var dto = new LoanDocumentDto
        {
            Id = document.Id,
            LoanApplicationId = document.LoanApplicationId,
            DocumentType = document.DocumentType.ToString(),
            FileName = document.FileName,
            FilePath = document.FilePath,
            ContentType = document.ContentType,
            FileSizeBytes = document.FileSizeBytes,
            UploadedAtUtc = document.UploadedAtUtc
        };

        return Result<LoanDocumentDto>.Success(dto);
    }
}
