namespace Ecourier;

/// <summary>
/// Represents a failed dependency (424). The API answers it when the lookup service of the network could not be
/// reached, or gave an invalid answer. Try again later.
/// </summary>
public sealed class FailedDependencyException : EcourierException
{
    /// <summary>Creates an exception for the supplied HTTP response.</summary>
    /// <param name="message">Message seen by the caller.</param>
    /// <param name="response">Response carrying the status and readable body.</param>
    /// <param name="errorCode">Machine-readable code supplied by the API.</param>
    public FailedDependencyException(
        string message, HttpResponseMessage response, string? errorCode = null)
        : base(message, response, errorCode)
    {
    }
}

