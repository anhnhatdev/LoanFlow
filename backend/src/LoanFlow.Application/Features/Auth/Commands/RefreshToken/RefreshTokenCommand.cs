using FluentValidation;
using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Features.Auth.DTOs;
using LoanFlow.Domain.Common;
using LoanFlow.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LoanFlow.Application.Features.Auth.Commands.RefreshToken;

public record RefreshTokenCommand(string AccessToken, string RefreshToken) : IRequest<Result<AuthResponseDto>>;

public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, Result<AuthResponseDto>>
{
    private readonly ILoanFlowDbContext _context;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public RefreshTokenCommandHandler(
        ILoanFlowDbContext context,
        IJwtTokenGenerator jwtTokenGenerator)
    {
        _context = context;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<Result<AuthResponseDto>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var storedToken = await _context.RefreshTokens
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Token == request.RefreshToken, cancellationToken);

        if (storedToken is null)
        {
            return Result<AuthResponseDto>.Failure("Invalid refresh token.", "INVALID_REFRESH_TOKEN");
        }

        if (storedToken.IsUsed)
        {
            // Possible token reuse attack - revoke all user refresh tokens for security
            var userTokens = await _context.RefreshTokens
                .Where(r => r.UserId == storedToken.UserId && !r.IsRevoked)
                .ToListAsync(cancellationToken);

            foreach (var token in userTokens)
            {
                token.Revoke();
            }

            await _context.SaveChangesAsync(cancellationToken);
            return Result<AuthResponseDto>.Failure("Compromised token detected. All sessions revoked.", "COMPROMISED_TOKEN_REUSED");
        }

        if (storedToken.IsRevoked || storedToken.ExpiryDateUtc <= DateTime.UtcNow)
        {
            return Result<AuthResponseDto>.Failure("Expired or revoked refresh token.", "EXPIRED_REFRESH_TOKEN");
        }

        var user = storedToken.User;
        if (user is null || !user.IsActive)
        {
            return Result<AuthResponseDto>.Failure("Associated user account is unavailable.", "USER_UNAVAILABLE");
        }

        // Rotate token
        storedToken.MarkAsUsed();

        var (newAccessToken, newJwtId, newExpiryUtc) = _jwtTokenGenerator.GenerateAccessToken(user);
        var newRefreshTokenString = _jwtTokenGenerator.GenerateRefreshToken();
        var newRefreshTokenExpiry = DateTime.UtcNow.AddDays(7);

        var newRefreshToken = new Domain.Entities.RefreshToken(user.Id, newRefreshTokenString, newJwtId, newRefreshTokenExpiry);
        _context.RefreshTokens.Add(newRefreshToken);

        await _context.SaveChangesAsync(cancellationToken);

        var response = new AuthResponseDto
        {
            UserId = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            Role = user.Role.ToString(),
            AccessToken = newAccessToken,
            RefreshToken = newRefreshTokenString,
            ExpiresAtUtc = newExpiryUtc
        };

        return Result<AuthResponseDto>.Success(response);
    }
}
