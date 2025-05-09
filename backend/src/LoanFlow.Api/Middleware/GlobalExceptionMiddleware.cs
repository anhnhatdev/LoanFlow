using System.Net;
using System.Text.Json;
using LoanFlow.Application.Common.Models;
using LoanFlow.Domain.Common;

namespace LoanFlow.Api.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var correlationId = context.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");
            _logger.LogError(ex, "Unhandled exception occurred. CorrelationId: {CorrelationId}", correlationId);
            await HandleExceptionAsync(context, ex, correlationId);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception, string correlationId)
    {
        context.Response.ContentType = "application/json";

        var (statusCode, message, errorCode) = exception switch
        {
            ConcurrencyException ce => (HttpStatusCode.Conflict, ce.Message, ce.ErrorCode),
            Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException => (HttpStatusCode.Conflict, "The loan application was modified concurrently by another user. Please reload the latest data.", "CONCURRENCY_CONFLICT"),
            DomainException de => (HttpStatusCode.BadRequest, de.Message, de.ErrorCode),
            KeyNotFoundException knf => (HttpStatusCode.NotFound, knf.Message, "RESOURCE_NOT_FOUND"),
            UnauthorizedAccessException uae => (HttpStatusCode.Unauthorized, uae.Message, "UNAUTHORIZED"),
            _ => (HttpStatusCode.InternalServerError, "An unexpected internal server error occurred. Please contact support.", "INTERNAL_SERVER_ERROR")
        };

        context.Response.StatusCode = (int)statusCode;

        var response = ApiResponse.Fail(message, errorCode, correlationId: correlationId);
        var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, jsonOptions));
    }
}
