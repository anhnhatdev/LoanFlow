using Hangfire.Dashboard;
using LoanFlow.Domain.Enums;

namespace LoanFlow.Api.Filters;

public class HangfireAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        if (httpContext?.User?.Identity?.IsAuthenticated != true)
        {
            // Allow access in development environment for monitoring
            return httpContext?.Request.Host.Host == "localhost" || httpContext?.Request.Host.Host == "127.0.0.1";
        }

        return httpContext.User.IsInRole(UserRole.Admin.ToString());
    }
}
