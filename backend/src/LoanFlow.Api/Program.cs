using Hangfire;
using LoanFlow.Api.Extensions;
using LoanFlow.Api.Filters;
using LoanFlow.Api.Middleware;
using LoanFlow.Application;
using LoanFlow.Application.Features.Loans.Jobs;
using LoanFlow.Infrastructure;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] ({CorrelationId}) {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });
builder.Services.AddResponseCompression();
builder.Services.AddSwaggerDocumentation();
builder.Services.AddCors(options =>
{
    options.AddPolicy("DefaultCorsPolicy", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseResponseCompression();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("LoanFlow API - .NET 10");
        options.WithTheme(ScalarTheme.Moon);
    });

    try
    {
        app.UseHangfireDashboard("/hangfire", new DashboardOptions
        {
            Authorization = new[] { new HangfireAuthorizationFilter() }
        });
    }
    catch (Exception ex)
    {
        Log.Warning(ex, "Could not initialize Hangfire dashboard in the current runtime environment.");
    }
}

app.UseCors("DefaultCorsPolicy");
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Configure Hangfire Recurring Jobs if enabled
try
{
    var cronExpression = app.Configuration["AutoCancel:CronExpression"] ?? "0 2 * * *";
    RecurringJob.AddOrUpdate<IAutoCancelOverdueApplicationsJob>(
        "auto-cancel-overdue-loans",
        job => job.ExecuteAsync(CancellationToken.None),
        cronExpression);
}
catch (Exception ex)
{
    Log.Warning(ex, "Could not schedule recurring Hangfire jobs.");
}

// Auto-create database schema if localdb is present
using (var scope = app.Services.CreateScope())
{
    try
    {
        var context = scope.ServiceProvider.GetRequiredService<LoanFlow.Infrastructure.Persistence.LoanFlowDbContext>();
        context.Database.EnsureCreated();
    }
    catch (Exception ex)
    {
        Log.Warning(ex, "Database EnsureCreated skipped or failed on startup.");
    }
}

try
{
    Log.Information("Starting LoanFlow Web API host");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Host terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
