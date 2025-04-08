using LoanFlow.Domain.Common;

namespace LoanFlow.Domain.Entities;

public class RefreshToken : BaseEntity
{
    public Guid UserId { get; private set; }
    public string Token { get; private set; } = string.Empty;
    public string JwtId { get; private set; } = string.Empty;
    public bool IsUsed { get; private set; }
    public bool IsRevoked { get; private set; }
    public DateTime ExpiryDateUtc { get; private set; }

    // Navigation
    public User? User { get; private set; }

    private RefreshToken() { } // For EF Core

    public RefreshToken(Guid userId, string token, string jwtId, DateTime expiryDateUtc)
    {
        UserId = userId;
        Token = token;
        JwtId = jwtId;
        ExpiryDateUtc = expiryDateUtc;
        IsUsed = false;
        IsRevoked = false;
    }

    public bool IsActive => !IsUsed && !IsRevoked && DateTime.UtcNow < ExpiryDateUtc;

    public void MarkAsUsed()
    {
        IsUsed = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Revoke()
    {
        IsRevoked = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
