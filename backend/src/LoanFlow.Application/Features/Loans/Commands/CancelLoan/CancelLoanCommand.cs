using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Features.Loans.DTOs;
using LoanFlow.Domain.Common;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using LoanFlow.Domain.StateMachine;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LoanFlow.Application.Features.Loans.Commands.CancelLoan;

public record CancelLoanCommand(Guid LoanApplicationId, Guid UserId, string? Reason = null) : IRequest<Result<LoanApplicationDto>>;

public class CancelLoanCommandHandler : IRequestHandler<CancelLoanCommand, Result<LoanApplicationDto>>
{
    private readonly ILoanFlowDbContext _context;

    public CancelLoanCommandHandler(ILoanFlowDbContext context)
    {
        _context = context;
    }

    public async Task<Result<LoanApplicationDto>> Handle(CancelLoanCommand request, CancellationToken cancellationToken)
    {
        var loan = await _context.LoanApplications
            .Include(l => l.Customer)
            .FirstOrDefaultAsync(l => l.Id == request.LoanApplicationId, cancellationToken);

        if (loan is null)
        {
            return Result<LoanApplicationDto>.Failure("Loan application not found.", "LOAN_NOT_FOUND");
        }

        var actor = await _context.Users.FindAsync(new object[] { request.UserId }, cancellationToken);
        if (actor is null)
        {
            return Result<LoanApplicationDto>.Failure("User not found.", "USER_NOT_FOUND");
        }

        // Only loan owner or Admin can cancel
        if (loan.CustomerId != request.UserId && actor.Role != UserRole.Admin)
        {
            return Result<LoanApplicationDto>.Failure("You do not have permission to cancel this loan application.", "UNAUTHORIZED_ACCESS");
        }

        if (!loan.CanBeCancelledByCustomer && actor.Role != UserRole.Admin)
        {
            return Result<LoanApplicationDto>.Failure($"Cannot cancel loan in current status '{loan.Status}'.", "CANNOT_CANCEL_LOAN");
        }

        var currentStatus = loan.Status;
        var nextStatus = LoanStateMachine.GetNextStatus(currentStatus, LoanAction.Cancel);

        loan.SetStatus(nextStatus);

        var history = new LoanStatusHistory(
            loan.Id,
            currentStatus,
            nextStatus,
            LoanAction.Cancel,
            actor.Id,
            actor.FullName,
            string.IsNullOrWhiteSpace(request.Reason) ? "Loan cancelled by user request." : request.Reason.Trim()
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
            RowVersion = Convert.ToBase64String(loan.RowVersion),
            CreatedAtUtc = loan.CreatedAtUtc,
            CancelledAtUtc = loan.CancelledAtUtc
        };

        return Result<LoanApplicationDto>.Success(dto);
    }
}
