namespace Ecourier;

/// <summary>
/// A successful response could not be read as the expected type: its body is not JSON, or not a JSON object.
/// <see cref="MissingResponseFieldException"/> and <see cref="InvalidResponseFieldException"/> extend it, so catching
/// it catches every response the SDK could not read.
/// </summary>
/// <param name="message">Description of what could not be read.</param>
/// <param name="response">Original response with its buffered body.</param>
/// <param name="innerException">Parser failure, when available.</param>
public class UnexpectedResponseException(
    string message, HttpResponseMessage response, Exception? innerException = null)
    : Exception(message, innerException)
{
    /// <summary>Original HTTP response, including its body.</summary>
    /// <remarks>The SDK has disposed the outgoing content attached to the response's request message.</remarks>
    public HttpResponseMessage Response { get; } = response;
}
