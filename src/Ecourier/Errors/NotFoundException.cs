namespace Ecourier;

/// <summary>Represents a missing resource (404).</summary>
public sealed class NotFoundException : EcourierException
{
    /// <summary>Creates an exception for the supplied HTTP response.</summary>
    /// <param name="message">Message seen by the caller.</param>
    /// <param name="response">Response carrying the status and readable body.</param>
    /// <param name="errorCode">Machine-readable code supplied by the API.</param>
    public NotFoundException(
        string message, HttpResponseMessage response, string? errorCode = null)
        : base(message, response, errorCode)
    {
    }
}

