using System.Text.Json;
using PgnSplitter.Exceptions;
using PgnSplitter.Models.Dto;

namespace PgnSplitter.Middleware;

/// <summary>
/// Jedno miejsce mapujące wyjątki na odpowiedzi HTTP. Wyjątki domenowe dostają swoje kody
/// (400), a wszystko inne 500 bez ujawniania szczegółów poza środowiskiem Development.
/// Do odpowiedzi dokleja <c>CorrelationId</c> (TraceIdentifier) i loguje zdarzenie.
/// </summary>
public sealed class GlobalExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionHandlingMiddleware> logger,
    IHostEnvironment environment)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleAsync(context, ex);
        }
    }

    private async Task HandleAsync(HttpContext context, Exception exception)
    {
        var correlationId = context.TraceIdentifier;

        var (statusCode, errors, message) = exception switch
        {
            PgnParseException parse =>
                (StatusCodes.Status400BadRequest, (IReadOnlyList<string>)[parse.Message], parse.Message),
            BusinessValidationException business =>
                (StatusCodes.Status400BadRequest, business.Errors, business.Message),
            _ => (
                StatusCodes.Status500InternalServerError,
                (IReadOnlyList<string>)[environment.IsDevelopment() ? exception.Message : "Wystąpił nieoczekiwany błąd."],
                "Wystąpił nieoczekiwany błąd."),
        };

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Nieobsłużony wyjątek {CorrelationId}", correlationId);
        }
        else
        {
            logger.LogWarning("Odrzucono żądanie {CorrelationId}: {Message}", correlationId, exception.Message);
        }

        var response = new ApiResponse<object>
        {
            IsSuccess = false,
            Message = message,
            Errors = errors,
            StatusCode = statusCode,
            CorrelationId = correlationId,
        };

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }
}
