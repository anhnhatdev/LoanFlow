namespace LoanFlow.Application.Common.Models;

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? ErrorCode { get; set; }
    public T? Data { get; set; }
    public IDictionary<string, string[]>? Errors { get; set; }
    public string? CorrelationId { get; set; }

    public static ApiResponse<T> Ok(T data, string message = "Success", string? correlationId = null) =>
        new()
        {
            Success = true,
            Message = message,
            Data = data,
            CorrelationId = correlationId
        };

    public static ApiResponse<T> Fail(string message, string? errorCode = "ERROR", IDictionary<string, string[]>? errors = null, string? correlationId = null) =>
        new()
        {
            Success = false,
            Message = message,
            ErrorCode = errorCode,
            Errors = errors,
            CorrelationId = correlationId
        };
}

public class ApiResponse : ApiResponse<object>
{
    public static ApiResponse Ok(string message = "Success", string? correlationId = null) =>
        new()
        {
            Success = true,
            Message = message,
            CorrelationId = correlationId
        };

    public new static ApiResponse Fail(string message, string? errorCode = "ERROR", IDictionary<string, string[]>? errors = null, string? correlationId = null) =>
        new()
        {
            Success = false,
            Message = message,
            ErrorCode = errorCode,
            Errors = errors,
            CorrelationId = correlationId
        };
}
