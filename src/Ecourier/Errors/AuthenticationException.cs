namespace Ecourier;

/// <summary>Represents a failed authentication (401).</summary>
public sealed class AuthenticationException : EcourierException
{
    /// <summary>Creates an exception for the supplied HTTP response.</summary>
    /// <param name="message">Message seen by the caller.</param>
    /// <param name="response">Response carrying the status and readable body.</param>
    /// <param name="errorCode">Machine-readable code supplied by the API.</param>
    public AuthenticationException(
        string message, HttpResponseMessage response, string? errorCode = null)
        : base(message, response, errorCode)
    {
    }
}

