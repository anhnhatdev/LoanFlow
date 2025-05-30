using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace LoanFlow.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddOpenBehavior(typeof(Common.Behaviors.CacheInvalidationBehavior<,>));
        });
        services.AddValidatorsFromAssembly(assembly);
        services.AddScoped<Features.Notifications.Services.ILoanNotificationService, Features.Notifications.Services.LoanNotificationService>();
        services.AddScoped<Features.Loans.Jobs.IAutoCancelOverdueApplicationsJob, Features.Loans.Jobs.AutoCancelOverdueApplicationsJob>();

        return services;
    }
}
