using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Features.Loans.DTOs;
using LoanFlow.Domain.Common;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using LoanFlow.Domain.StateMachine;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LoanFlow.Application.Features.Loans.Commands.ResubmitDocs;

public record ResubmitDocsCommand(Guid LoanApplicationId, Guid CustomerId, string? Remarks = null) : IRequest<Result<LoanApplicationDto>>;

public class ResubmitDocsCommandHandler : IRequestHandler<ResubmitDocsCommand, Result<LoanApplicationDto>>
{
    private readonly ILoanFlowDbContext _context;

    public ResubmitDocsCommandHandler(ILoanFlowDbContext context)
    {
        _context = context;
    }

    public async Task<Result<LoanApplicationDto>> Handle(ResubmitDocsCommand request, CancellationToken cancellationToken)
    {
        var loan = await _context.LoanApplications
            .Include(l => l.Customer)
            .Include(l => l.Reviewer)
            .Include(l => l.Documents)
            .FirstOrDefaultAsync(l => l.Id == request.LoanApplicationId, cancellationToken);

        if (loan is null)
        {
            return Result<LoanApplicationDto>.Failure("Loan application not found.", "LOAN_NOT_FOUND");
        }

        if (loan.CustomerId != request.CustomerId)
        {
            return Result<LoanApplicationDto>.Failure("You do not have permission to modify this loan application.", "UNAUTHORIZED_ACCESS");
        }

        if (loan.Status != LoanStatus.PendingDocuments)
        {
            return Result<LoanApplicationDto>.Failure($"Cannot resubmit documents for a loan in status '{loan.Status}'.", "INVALID_STATUS_FOR_RESUBMISSION");
        }

        var currentStatus = loan.Status;
        var nextStatus = LoanStateMachine.GetNextStatus(currentStatus, LoanAction.ResubmitDocs);

        loan.SetStatus(nextStatus);

        var history = new LoanStatusHistory(
            loan.Id,
            currentStatus,
            nextStatus,
            LoanAction.ResubmitDocs,
            loan.CustomerId,
            loan.Customer?.FullName ?? "Customer",
            string.IsNullOrWhiteSpace(request.Remarks)
                ? "Supplementary documents submitted by customer."
                : $"Supplementary documents submitted: {request.Remarks.Trim()}"
        );

        _context.LoanStatusHistories.Add(history);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new LoanApplicationDto
        {
            Id = loan.Id,
            CustomerId = loan.CustomerId,
            CustomerName = loan.Customer?.FullName ?? string.Empty,
            CustomerEmail = loan.Customer?.Email ?? string.Empty,
            Amount = loan.Amount,
            Purpose = loan.Purpose,
            TermMonths = loan.TermMonths,
            MonthlyIncome = loan.MonthlyIncome,
            Status = loan.Status.ToString(),
            ReviewerId = loan.ReviewerId,
            ReviewerName = loan.Reviewer?.FullName,
            RowVersion = Convert.ToBase64String(loan.RowVersion),
            CreatedAtUtc = loan.CreatedAtUtc
        };

        return Result<LoanApplicationDto>.Success(dto);
    }
}
