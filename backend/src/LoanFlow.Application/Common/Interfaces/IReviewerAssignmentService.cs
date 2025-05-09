using LoanFlow.Domain.Entities;

namespace LoanFlow.Application.Common.Interfaces;

public interface IReviewerAssignmentService
{
    Task<User?> GetNextAvailableReviewerAsync(CancellationToken cancellationToken = default);
}
