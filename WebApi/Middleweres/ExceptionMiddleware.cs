using System.Text.Json;
using Npgsql;

namespace WebApi.Middleweres;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public ExceptionMiddleware(RequestDelegate next,
        ILogger<ExceptionMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Bad request: {Message}", ex.Message);

            context.Response.ContentType = "application/json";
            context.Response.StatusCode = StatusCodes.Status400BadRequest;

            await context.Response.WriteAsync(
                JsonSerializer.Serialize(new { error = ex.Message, traceId = context.TraceIdentifier }));
        }
        catch (NpgsqlException ex)
        {
            _logger.LogError(ex, "Database error");

            context.Response.ContentType = "application/json";
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;

            await context.Response.WriteAsync(
                JsonSerializer.Serialize(new { error = "Database error", traceId = context.TraceIdentifier }));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception: {Message} | Inner: {Inner}",
                ex.Message, ex.InnerException?.Message);

            context.Response.ContentType = "application/json";
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;

            var payload = _environment.IsDevelopment()
                ? new
                {
                    error = ex.Message,
                    detail = ex.InnerException?.Message,
                    stack = ex.StackTrace,
                    traceId = context.TraceIdentifier
                }
                : new
                {
                    error = "An unexpected error occurred.",
                    detail = (string?)null,
                    stack = (string?)null,
                    traceId = context.TraceIdentifier
                };

            await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
        }
    }
}