using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Features.Loans.DTOs;
using LoanFlow.Domain.Common;
using LoanFlow.Domain.Enums;
using LoanFlow.Domain.Rules;
using LoanFlow.Domain.StateMachine;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LoanFlow.Application.Features.Loans.Queries.GetLoanById;

public record GetLoanByIdQuery(Guid LoanApplicationId, Guid CurrentUserId) : IRequest<Result<LoanDetailDto>>;

public class GetLoanByIdQueryHandler : IRequestHandler<GetLoanByIdQuery, Result<LoanDetailDto>>
{
    private readonly ILoanFlowDbContext _context;
    private readonly ICacheService _cacheService;

    public GetLoanByIdQueryHandler(ILoanFlowDbContext context, ICacheService cacheService)
    {
        _context = context;
        _cacheService = cacheService;
    }

    public async Task<Result<LoanDetailDto>> Handle(GetLoanByIdQuery request, CancellationToken cancellationToken)
    {
        var currentUser = await _context.Users.FindAsync(new object[] { request.CurrentUserId }, cancellationToken);
        if (currentUser is null)
        {
            return Result<LoanDetailDto>.Failure("User not found.", "USER_NOT_FOUND");
        }

        var cacheKey = $"loans:detail:{request.LoanApplicationId}";

        // Attempt cache read
        var cached = await _cacheService.GetAsync<LoanDetailDto>(cacheKey, cancellationToken);
        if (cached != null)
        {
            // Verify customer authorization even on cached payload
            if (currentUser.Role == UserRole.Customer && cached.CustomerId != currentUser.Id)
            {
                return Result<LoanDetailDto>.Failure("You do not have permission to view this loan application.", "UNAUTHORIZED_ACCESS");
            }
            return Result<LoanDetailDto>.Success(cached);
        }

        var loan = await _context.LoanApplications
            .Include(l => l.Customer)
            .Include(l => l.Reviewer)
            .Include(l => l.Approver)
            .Include(l => l.Documents)
            .Include(l => l.StatusHistories.OrderByDescending(h => h.ChangedAtUtc))
            .FirstOrDefaultAsync(l => l.Id == request.LoanApplicationId, cancellationToken);

        if (loan is null)
        {
            return Result<LoanDetailDto>.Failure("Loan application not found.", "LOAN_NOT_FOUND");
        }

        // Authorization check: Customer can only view own loans
        if (currentUser.Role == UserRole.Customer && loan.CustomerId != currentUser.Id)
        {
            return Result<LoanDetailDto>.Failure("You do not have permission to view this loan application.", "UNAUTHORIZED_ACCESS");
        }

        var allowedActions = LoanStateMachine.GetAllowedActions(loan.Status)
            .Select(a => a.ToString())
            .ToList();

        var detailDto = new LoanDetailDto
        {
            Id = loan.Id,
            CustomerId = loan.CustomerId,
            CustomerName = loan.Customer?.FullName ?? string.Empty,
            CustomerEmail = loan.Customer?.Email ?? string.Empty,
            CustomerPhone = loan.Customer?.PhoneNumber ?? string.Empty,
            Amount = loan.Amount,
            Purpose = loan.Purpose,
            TermMonths = loan.TermMonths,
            MonthlyIncome = loan.MonthlyIncome,
            Status = loan.Status.ToString(),
            ReviewerId = loan.ReviewerId,
            ReviewerName = loan.Reviewer?.FullName,
            ApproverId = loan.ApproverId,
            ApproverName = loan.Approver?.FullName,
            ReviewerNotes = loan.ReviewerNotes,
            ApproverNotes = loan.ApproverNotes,
            RejectionReason = loan.RejectionReason,
            AdditionalDocsRequestedNote = loan.AdditionalDocsRequestedNote,
            RowVersion = Convert.ToBase64String(loan.RowVersion),
            CreatedAtUtc = loan.CreatedAtUtc,
            SubmittedAtUtc = loan.SubmittedAtUtc,
            ApprovedAtUtc = loan.ApprovedAtUtc,
            RejectedAtUtc = loan.RejectedAtUtc,
            DisbursedAtUtc = loan.DisbursedAtUtc,
            CancelledAtUtc = loan.CancelledAtUtc,
            MaxAllowedBorrowingCapacity = LoanBorrowingLimitRule.CalculateMaxAllowedAmount(loan.MonthlyIncome),
            AllowedActions = allowedActions,
            Documents = loan.Documents.Select(d => new LoanDocumentDto
            {
                Id = d.Id,
                LoanApplicationId = d.LoanApplicationId,
                DocumentType = d.DocumentType.ToString(),
                FileName = d.FileName,
                FilePath = d.FilePath,
                ContentType = d.ContentType,
                FileSizeBytes = d.FileSizeBytes,
                UploadedAtUtc = d.UploadedAtUtc
            }).ToList(),
            StatusHistories = loan.StatusHistories.Select(h => new LoanStatusHistoryDto
            {
                Id = h.Id,
                FromStatus = h.FromStatus.ToString(),
                ToStatus = h.ToStatus.ToString(),
                Action = h.Action.ToString(),
                ChangedByUserId = h.ChangedByUserId,
                ChangedByActor = h.ChangedByActor,
                ChangedAtUtc = h.ChangedAtUtc,
                Note = h.Note
            }).ToList()
        };

        // Cache for 5 minutes
        await _cacheService.SetAsync(cacheKey, detailDto, TimeSpan.FromMinutes(5), cancellationToken);

        return Result<LoanDetailDto>.Success(detailDto);
    }
}
