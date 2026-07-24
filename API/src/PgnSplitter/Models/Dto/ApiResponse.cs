namespace PgnSplitter.Models.Dto;

/// <summary>
/// Jednolity kontrakt odpowiedzi API (przeniesiony z CyberLosowania). Każdy endpoint
/// zwraca <see cref="ApiResponse{T}"/>, dzięki czemu frontend ma jeden kształt do obsługi
/// zarówno sukcesu, jak i błędu. Twórz przez fabryki, nie ustawiaj pól ręcznie.
/// </summary>
/// <typeparam name="T">Typ danych zwracanych przy powodzeniu.</typeparam>
public sealed class ApiResponse<T>
{
    public bool IsSuccess { get; init; }

    public T? Data { get; init; }

    public string? Message { get; init; }

    /// <summary>Lista komunikatów błędów (walidacja, parsowanie). Pusta przy sukcesie.</summary>
    public IReadOnlyList<string> Errors { get; init; } = [];

    public int StatusCode { get; init; }

    /// <summary>Identyfikator korelacji żądania — do powiązania odpowiedzi z logami.</summary>
    public string? CorrelationId { get; init; }

    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;

    public static ApiResponse<T> Success(T data, string? message = null, int statusCode = 200) => new()
    {
        IsSuccess = true,
        Data = data,
        Message = message,
        StatusCode = statusCode,
    };

    public static ApiResponse<T> Error(string message, int statusCode, string? correlationId = null) => new()
    {
        IsSuccess = false,
        Message = message,
        Errors = [message],
        StatusCode = statusCode,
        CorrelationId = correlationId,
    };

    public static ApiResponse<T> ValidationError(
        IReadOnlyList<string> errors,
        string message = "Walidacja nie powiodła się.",
        int statusCode = 400,
        string? correlationId = null) => new()
    {
        IsSuccess = false,
        Message = message,
        Errors = errors,
        StatusCode = statusCode,
        CorrelationId = correlationId,
    };
}
