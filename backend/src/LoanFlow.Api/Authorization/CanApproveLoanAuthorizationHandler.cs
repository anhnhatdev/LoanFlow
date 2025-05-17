using System.Security.Claims;
using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using Microsoft.AspNetCore.Authorization;

namespace LoanFlow.Api.Authorization;

public class CanApproveLoanAuthorizationHandler : AuthorizationHandler<CanApproveLoanRequirement, LoanApplication>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CanApproveLoanRequirement requirement,
        LoanApplication resource)
    {
        var role = context.User.FindFirst(ClaimTypes.Role)?.Value;
        if (role == UserRole.Admin.ToString())
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        if (role == UserRole.Approver.ToString())
        {
            var userIdStr = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (Guid.TryParse(userIdStr, out var currentUserId))
            {
                // Conflict of interest policy: Approver must NOT be the assigned reviewer
                if (resource.ReviewerId != currentUserId)
                {
                    context.Succeed(requirement);
                }
            }
        }

        return Task.CompletedTask;
    }
}
