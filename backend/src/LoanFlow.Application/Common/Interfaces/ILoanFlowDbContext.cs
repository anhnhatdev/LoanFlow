using LoanFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LoanFlow.Application.Common.Interfaces;

public interface ILoanFlowDbContext
{
    DbSet<User> Users { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<LoanApplication> LoanApplications { get; }
    DbSet<LoanDocument> LoanDocuments { get; }
    DbSet<LoanStatusHistory> LoanStatusHistories { get; }
    DbSet<Notification> Notifications { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
