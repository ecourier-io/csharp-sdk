namespace Ecourier;

/// <summary>The request failed while connecting or reading the response.</summary>
/// <param name="message">Description of the transport failure.</param>
/// <param name="innerException">Underlying transport exception.</param>
public sealed class NetworkException(string message, Exception? innerException = null)
    : Exception(message, innerException);
