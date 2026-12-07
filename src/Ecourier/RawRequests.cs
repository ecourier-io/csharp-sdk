using System.Text.Json;

namespace Ecourier;

public sealed partial class EcourierClient
{
    /// <summary>Sends a request under the API root. The caller disposes the returned HTTP response.</summary>
    /// <remarks>
    /// The SDK disposes the outgoing request content when the exchange ends. Keep the original payload if you
    /// need to inspect what you sent. Read the reply through the returned response's content.
    /// </remarks>
    /// <param name="method">HTTP method token.</param>
    /// <param name="path">Path relative to the versioned API root, including any query.</param>
    /// <param name="query">Additional query parameters, in order, including repeated values.</param>
    /// <param name="headers">Additional request and content headers.</param>
    /// <param name="json">Any JSON value. An undefined element omits the body.</param>
    /// <param name="body">Raw bytes, as an alternative to JSON.</param>
    /// <param name="cancellationToken">Cancels the pending request.</param>
    public Task<HttpResponseMessage> RequestAsync(string method, string path,
        IReadOnlyDictionary<string, string[]>? query = null, IReadOnlyDictionary<string, string>? headers = null,
        JsonElement json = default, byte[]? body = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(path);
        return transport.RawAsync(method, path, query, headers, json, body, cancellationToken);
    }
}
