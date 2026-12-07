namespace Ecourier;

/// <summary>
/// Represents a payment requirement (402). The API answers it for an insufficient balance: top up your balance to send
/// documents.
/// </summary>
public sealed class PaymentRequiredException : EcourierException
{
    /// <summary>Creates an exception for the supplied HTTP response.</summary>
    /// <param name="message">Message seen by the caller.</param>
    /// <param name="response">Response carrying the status and readable body.</param>
    /// <param name="errorCode">Machine-readable code supplied by the API.</param>
    public PaymentRequiredException(
        string message, HttpResponseMessage response, string? errorCode = null)
        : base(message, response, errorCode)
    {
    }
}

