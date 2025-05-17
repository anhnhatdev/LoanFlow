using System.Text;
using LoanFlow.Domain.Enums;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace LoanFlow.Api.Extensions;

public static class AuthExtensions
{
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var secret = configuration["JwtSettings:Secret"] ?? "LoanFlowSuperSecureMasterKey2025ForJwtAuthenticationProductionLengthRequirement!";
        var issuer = configuration["JwtSettings:Issuer"] ?? "LoanFlowApi";
        var audience = configuration["JwtSettings:Audience"] ?? "LoanFlowClient";

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata = false;
            options.SaveToken = true;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };
        });

        services.AddAuthorization(options =>
        {
            options.AddPolicy("RequireCustomer", policy => policy.RequireRole(UserRole.Customer.ToString()));
            options.AddPolicy("RequireReviewer", policy => policy.RequireRole(UserRole.Reviewer.ToString()));
            options.AddPolicy("RequireApprover", policy => policy.RequireRole(UserRole.Approver.ToString()));
            options.AddPolicy("RequireAdmin", policy => policy.RequireRole(UserRole.Admin.ToString()));
            options.AddPolicy("RequireStaff", policy => policy.RequireRole(
                UserRole.Reviewer.ToString(),
                UserRole.Approver.ToString(),
                UserRole.Admin.ToString()));
        });

        services.AddSingleton<IAuthorizationHandler, Authorization.CanApproveLoanAuthorizationHandler>();

        return services;
    }
}
