using Hangfire;
using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Infrastructure.Authentication;
using LoanFlow.Infrastructure.Persistence;
using LoanFlow.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LoanFlow.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? "Server=(localdb)\\mssqllocaldb;Database=LoanFlowDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        services.AddDbContext<LoanFlowDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<ILoanFlowDbContext>(provider => provider.GetRequiredService<LoanFlowDbContext>());
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        services.AddScoped<IReviewerAssignmentService, ReviewerAssignmentService>();
        services.AddScoped<IEmailService, EmailService>();

        // Hangfire Background Scheduler
        services.AddHangfire(config =>
        {
            config.SetDataCompatibilityLevel(Hangfire.CompatibilityLevel.Version_180)
                  .UseSimpleAssemblyNameTypeSerializer()
                  .UseRecommendedSerializerSettings()
                  .UseSqlServerStorage(connectionString);
        });
        services.AddHangfireServer();

        return services;
    }
}
