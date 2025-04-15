using LoanFlow.Domain.Entities;

namespace LoanFlow.Application.Common.Interfaces;

public interface IJwtTokenGenerator
{
    (string Token, string JwtId, DateTime ExpiryUtc) GenerateAccessToken(User user);
    string GenerateRefreshToken();
}
