using System.Globalization;

namespace Ecourier;

/// <summary>
/// Represents a request refused by the rate limit (429). The API answers it to a team that sends more requests in a
/// minute than its limit. The SDK does not send the request again: wait for <see cref="RetryAfter"/> seconds first.
/// </summary>
public sealed class RateLimitExceededException : EcourierException
{
    /// <summary>Creates an exception for the supplied HTTP response, and reads its rate limit headers.</summary>
    /// <param name="message">Message seen by the caller.</param>
    /// <param name="response">Response carrying the status, the rate limit headers, and readable body.</param>
    /// <param name="errorCode">Machine-readable code supplied by the API.</param>
    public RateLimitExceededException(
        string message, HttpResponseMessage response, string? errorCode = null)
        : base(message, response, errorCode)
    {
        // Number gives nothing above the largest value it is passed, so each cast keeps the number it was given.
        RetryAfter = (int?)Number(response, "Retry-After", int.MaxValue);
        Limit = (int?)Number(response, "X-RateLimit-Limit", int.MaxValue);
        Remaining = (int?)Number(response, "X-RateLimit-Remaining", int.MaxValue);
        ResetsAt = Number(response, "X-RateLimit-Reset", DateTimeOffset.MaxValue.ToUnixTimeSeconds()) is { } seconds
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : null;
    }

    /// <summary>
    /// The seconds until the API takes a request from the team again, from the <c>Retry-After</c> header. Null when
    /// the response has no such header, or one that is not a whole number, such as a date.
    /// </summary>
    public int? RetryAfter { get; }

    /// <summary>
    /// The requests the team can make in a minute, from the <c>X-RateLimit-Limit</c> header. Null when the response
    /// has no such header, or one that is not a whole number.
    /// </summary>
    public int? Limit { get; }

    /// <summary>
    /// The requests the team has left in the current minute, from the <c>X-RateLimit-Remaining</c> header. Null when
    /// the response has no such header, or one that is not a whole number.
    /// </summary>
    public int? Remaining { get; }

    /// <summary>
    /// When the limit resets, from the <c>X-RateLimit-Reset</c> header. Null when the response has no such header, or
    /// one that is not a whole number of seconds since 1970.
    /// </summary>
    public DateTimeOffset? ResetsAt { get; }

    // A header is read as it arrived, and only digits make a number: no sign, no space, and no fraction. Anything
    // else leaves the member empty, and so does a number larger than the member holds. Reading a header never throws.
    private static long? Number(HttpResponseMessage response, string name, long largest) =>
        response.Headers.NonValidated.TryGetValues(name, out var values) &&
        long.TryParse(values.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out var number) &&
        number <= largest ? number : null;
}
