namespace Ecourier;

/// <summary>
/// Represents a resource that is no longer available (410). The API answers it for a document that has expired, and
/// whose content has been deleted for privacy reasons.
/// </summary>
public sealed class GoneException : EcourierException
{
    /// <summary>Creates an exception for the supplied HTTP response.</summary>
    /// <param name="message">Message seen by the caller.</param>
    /// <param name="response">Response carrying the status and readable body.</param>
    /// <param name="errorCode">Machine-readable code supplied by the API.</param>
    public GoneException(
        string message, HttpResponseMessage response, string? errorCode = null)
        : base(message, response, errorCode)
    {
    }
}

