using FluentValidation;
using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Features.Loans.DTOs;
using LoanFlow.Domain.Common;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using LoanFlow.Domain.Rules;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LoanFlow.Application.Features.Loans.Commands.CreateLoan;

public record CreateLoanCommand(
    Guid CustomerId,
    decimal Amount,
    string Purpose,
    int TermMonths,
    decimal MonthlyIncome
) : IRequest<Result<LoanApplicationDto>>;

public class CreateLoanCommandHandler : IRequestHandler<CreateLoanCommand, Result<LoanApplicationDto>>
{
    private readonly ILoanFlowDbContext _context;

    public CreateLoanCommandHandler(ILoanFlowDbContext context)
    {
        _context = context;
    }

    public async Task<Result<LoanApplicationDto>> Handle(CreateLoanCommand request, CancellationToken cancellationToken)
    {
        var customer = await _context.Users.FirstOrDefaultAsync(u => u.Id == request.CustomerId, cancellationToken);
        if (customer is null)
        {
            return Result<LoanApplicationDto>.Failure("Customer not found.", "CUSTOMER_NOT_FOUND");
        }

        // Validate domain borrowing limit
        var limitCheck = LoanBorrowingLimitRule.ValidateLoanAmount(request.Amount, request.MonthlyIncome);
        if (!limitCheck.IsSuccess)
        {
            return Result<LoanApplicationDto>.Failure(limitCheck.ErrorMessage!, limitCheck.ErrorCode);
        }

        var loan = new LoanApplication(
            request.CustomerId,
            request.Amount,
            request.Purpose,
            request.TermMonths,
            request.MonthlyIncome
        );

        var history = new LoanStatusHistory(
            loan.Id,
            LoanStatus.Draft,
            LoanStatus.Draft,
            LoanAction.Submit,
            customer.Id,
            customer.FullName,
            "Created initial draft loan application."
        );

        _context.LoanApplications.Add(loan);
        _context.LoanStatusHistories.Add(history);

        await _context.SaveChangesAsync(cancellationToken);

        var dto = new LoanApplicationDto
        {
            Id = loan.Id,
            CustomerId = loan.CustomerId,
            CustomerName = customer.FullName,
            CustomerEmail = customer.Email,
            Amount = loan.Amount,
            Purpose = loan.Purpose,
            TermMonths = loan.TermMonths,
            MonthlyIncome = loan.MonthlyIncome,
            Status = loan.Status.ToString(),
            RowVersion = Convert.ToBase64String(loan.RowVersion),
            CreatedAtUtc = loan.CreatedAtUtc
        };

        return Result<LoanApplicationDto>.Success(dto);
    }
}
