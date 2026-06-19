using System.Net;
using System.Text.Json;

namespace backend.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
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
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Nie znaleziono zasobu.");
            await HandleExceptionAsync(context, HttpStatusCode.NotFound, "Nie znaleziono zasobu.");
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Nieprawidłowa operacja.");
            await HandleExceptionAsync(context, HttpStatusCode.BadRequest, ex.Message);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Błąd komunikacji HTTP.");
            await HandleExceptionAsync(context, HttpStatusCode.ServiceUnavailable, "Błąd komunikacji z zewnętrznym API.");
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "Przekroczono czas oczekiwania.");
            await HandleExceptionAsync(context, HttpStatusCode.RequestTimeout, "Przekroczono czas oczekiwania na odpowiedź.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Nieobsłużony błąd aplikacji.");
            await HandleExceptionAsync(context, HttpStatusCode.InternalServerError, "Wystąpił nieoczekiwany błąd serwera.");
        }
    }

    private static async Task HandleExceptionAsync(
        HttpContext context,
        HttpStatusCode statusCode,
        string message)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var response = new
        {
            statusCode = context.Response.StatusCode,
            message
        };

        var json = JsonSerializer.Serialize(response);
        await context.Response.WriteAsync(json);
    }
}