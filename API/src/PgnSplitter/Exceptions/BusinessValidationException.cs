namespace PgnSplitter.Exceptions;

/// <summary>
/// Rzucany, gdy żądanie jest składniowo poprawne, ale narusza regułę domenową
/// (np. poprawny PGN, z którego nie da się wyodrębnić ani jednej linii). Middleware
/// mapuje go na HTTP 400. Niesie listę komunikatów do zwrócenia w <c>Errors</c>.
/// </summary>
public sealed class BusinessValidationException : Exception
{
    public BusinessValidationException(string message)
        : base(message) => Errors = [message];

    public BusinessValidationException(IReadOnlyList<string> errors, string message)
        : base(message) => Errors = errors;

    public IReadOnlyList<string> Errors { get; }
}
