using System.Security.Cryptography;
using System.Text;

namespace Ecourier;

/// <summary>Verifies the signature of an eCourier webhook delivery.</summary>
public static class WebhookSignature
{
    /// <summary>Checks the lower-case HMAC-SHA256 signature of the original request body in constant time.</summary>
    /// <param name="body">Exact bytes received from eCourier.</param>
    /// <param name="signature">
    /// The <c>Signature</c> header: the HMAC-SHA256 hex digest of the raw JSON request body, using your webhook secret
    /// as the key. Null when the request has none.
    /// </param>
    /// <param name="secret">Webhook signing secret.</param>
    /// <returns>
    /// True when the signature is that of the body. False for a missing, malformed, or wrong signature, and for an
    /// empty secret.
    /// </returns>
    public static bool Verify(byte[] body, string? signature, string secret)
    {
        ArgumentNullException.ThrowIfNull(body);
        if (string.IsNullOrEmpty(secret) || signature?.Length != 64)
        {
            return false;
        }

        var digest = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body);
        var expected = Encoding.ASCII.GetBytes(Convert.ToHexStringLower(digest));
        return CryptographicOperations.FixedTimeEquals(expected, Encoding.UTF8.GetBytes(signature));
    }
}
