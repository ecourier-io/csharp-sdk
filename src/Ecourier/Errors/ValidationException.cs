namespace Ecourier;

/// <summary>Represents a request rejected by validation (422).</summary>
public sealed class ValidationException : EcourierException
{
    /// <summary>Creates an exception for the supplied HTTP response.</summary>
    /// <param name="message">Message seen by the caller.</param>
    /// <param name="response">Response carrying the status and readable body.</param>
    /// <param name="errorCode">Machine-readable code supplied by the API.</param>
    /// <param name="errors">Validation messages grouped by field.</param>
    public ValidationException(
        string message, HttpResponseMessage response, string? errorCode = null,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? errors = null)
        : base(message, response, errorCode)
    {
        Errors = errors ?? new Dictionary<string, IReadOnlyList<string>>();
    }

    /// <summary>
    /// The messages for each field that failed validation, keyed by the field's wire name. Empty when the request was
    /// rejected for another reason, such as a body that is not valid JSON.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Errors { get; }
}

