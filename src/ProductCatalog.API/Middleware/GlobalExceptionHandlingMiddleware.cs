using System.Diagnostics;
using System.Text.Json;
using ProductCatalog.Application.DTOs.Common;
using ProductCatalog.Domain.Exceptions;

namespace ProductCatalog.API.Middleware;

public class GlobalExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger;

    public GlobalExceptionHandlingMiddleware(RequestDelegate next, ILogger<GlobalExceptionHandlingMiddleware> logger)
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
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;

        var (statusCode, message, errors) = exception switch
        {
            NotFoundException notFoundEx =>
                (StatusCodes.Status404NotFound, notFoundEx.Message, Enumerable.Empty<string>()),

            BadRequestException badRequestEx =>
                (StatusCodes.Status400BadRequest, badRequestEx.Message,
                    badRequestEx.Errors?.SelectMany(e => e.Value) ?? Enumerable.Empty<string>()),

            UnauthorizedException unauthorizedEx =>
                (StatusCodes.Status401Unauthorized, unauthorizedEx.Message, Enumerable.Empty<string>()),

            ConflictException conflictEx =>
                (StatusCodes.Status409Conflict, conflictEx.Message, Enumerable.Empty<string>()),

            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.",
                    Enumerable.Empty<string>())
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception. TraceId: {TraceId}", traceId);
        }
        else
        {
            _logger.LogWarning("Handled exception: {ExceptionType} - {Message}. TraceId: {TraceId}",
                exception.GetType().Name, exception.Message, traceId);
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var response = new ApiErrorResponse
        {
            TraceId = traceId,
            Message = message,
            StatusCode = statusCode,
            Errors = errors
        };

        var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, jsonOptions));
    }
}
