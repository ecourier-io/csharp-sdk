namespace Ecourier;

/// <summary>Represents an unsuccessful HTTP response.</summary>
public class EcourierException : Exception
{
    /// <summary>Creates an exception for the supplied HTTP response.</summary>
    /// <param name="message">Message seen by the caller.</param>
    /// <param name="response">Response carrying the status and readable body.</param>
    /// <param name="errorCode">Machine-readable code supplied by the API.</param>
    public EcourierException(
        string message, HttpResponseMessage response, string? errorCode = null)
        : base(message)
    {
        Response = response;
        ErrorCode = errorCode;
    }

    /// <summary>Numeric HTTP status returned by the API.</summary>
    public int Status => (int)Response.StatusCode;

    /// <summary>
    /// The API's error code, such as <c>Billing.InsufficientBalance</c>. Null when the response has none, or one that
    /// is not a string.
    /// </summary>
    public string? ErrorCode { get; }

    /// <summary>Original response with its buffered body.</summary>
    /// <remarks>The SDK has disposed the outgoing content attached to the response's request message.</remarks>
    public HttpResponseMessage Response { get; }
}

