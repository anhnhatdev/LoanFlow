using FluentValidation;
using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Common.Models;
using LoanFlow.Application.Features.Auth.DTOs;
using LoanFlow.Domain.Common;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LoanFlow.Application.Features.Auth.Commands.Register;

public record RegisterCommand(
    string Email,
    string Password,
    string FullName,
    string PhoneNumber,
    UserRole Role = UserRole.Customer
) : IRequest<Result<AuthResponseDto>>;

public class RegisterCommandHandler : IRequestHandler<RegisterCommand, Result<AuthResponseDto>>
{
    private readonly ILoanFlowDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public RegisterCommandHandler(
        ILoanFlowDbContext context,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<Result<AuthResponseDto>> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var exists = await _context.Users.AnyAsync(u => u.Email == normalizedEmail, cancellationToken);
        if (exists)
        {
            return Result<AuthResponseDto>.Failure("Email address is already registered.", "EMAIL_ALREADY_EXISTS");
        }

        var passwordHash = _passwordHasher.HashPassword(request.Password);
        var user = new User(normalizedEmail, passwordHash, request.FullName, request.PhoneNumber, request.Role);

        _context.Users.Add(user);

        var (accessToken, jwtId, expiryUtc) = _jwtTokenGenerator.GenerateAccessToken(user);
        var refreshTokenString = _jwtTokenGenerator.GenerateRefreshToken();
        var refreshTokenExpiry = DateTime.UtcNow.AddDays(7);

        var refreshToken = new Domain.Entities.RefreshToken(user.Id, refreshTokenString, jwtId, refreshTokenExpiry);
        _context.RefreshTokens.Add(refreshToken);

        await _context.SaveChangesAsync(cancellationToken);

        var response = new AuthResponseDto
        {
            UserId = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            Role = user.Role.ToString(),
            AccessToken = accessToken,
            RefreshToken = refreshTokenString,
            ExpiresAtUtc = expiryUtc
        };

        return Result<AuthResponseDto>.Success(response);
    }
}
