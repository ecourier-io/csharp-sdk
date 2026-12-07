using System.Text.Json;

namespace Ecourier;

internal sealed partial class HttpTransport
{
    private static readonly HashSet<string> Owned =
        new(StringComparer.OrdinalIgnoreCase) { "Authorization", "User-Agent", "Host" };

    internal Task<HttpResponseMessage> RawAsync(string method, string path,
        IReadOnlyDictionary<string, string[]>? query, IReadOnlyDictionary<string, string>? headers,
        JsonElement json, byte[]? body, CancellationToken token)
    {
        EnsureOpen();
        if (!IsToken(method))
        {
            throw new ArgumentException("method is not an HTTP method.", nameof(method));
        }

        var request = Request(new HttpMethod(method), Address(path, query), Content(json, body));
        // The client's own headers are kept, and a request is not refused for one of them.
        foreach (var (name, value) in headers?.Where(header => !Owned.Contains(header.Key)) ?? [])
        {
            Header(request, name, value, nameof(headers));
        }

        return SendAsync(request, false, token);
    }

    private Uri Address(string path, IReadOnlyDictionary<string, string[]>? parameters)
    {
        var query = new Query();
        if (parameters is not null)
        {
            foreach (var (name, values) in parameters)
            {
                query.Add(name, values);
            }
        }

        // Resolve once using the same URI rules as the HTTP library and verify the resulting destination.
        var root = client.BaseAddress!;
        if (path.Contains('\\', StringComparison.Ordinal) || path.StartsWith("//", StringComparison.Ordinal) ||
            !Uri.TryCreate(root, query.Append("./" + path.TrimStart('/')), out var url) || !root.IsBaseOf(url))
        {
            throw new ArgumentException("path does not stay under the base URL.", nameof(path));
        }

        return url;
    }

    private static HttpContent? Content(JsonElement json, byte[]? body)
    {
        if (json.ValueKind == JsonValueKind.Undefined)
        {
            return body is null ? null : new ByteArrayContent(body);
        }

        if (body is not null)
        {
            throw new ArgumentException("Pass json or body, and not both.", nameof(body));
        }

        return RequestData.Json(json);
    }

    // The parameter is the one of the public method that the header came from. The message names the header, which
    // the SDK or the caller's code chose, and never its value.
    private static void Header(HttpRequestMessage request, string name, string value, string parameter)
    {
        if (!IsToken(name))
        {
            throw new ArgumentException("A header has a name that is not an HTTP token.", parameter);
        }

        if (value is null || !Sendable(value))
        {
            throw new ArgumentException(
                $"The value for the header {name} is null or has a character that cannot be sent.", parameter);
        }

        if (request.Headers.TryAddWithoutValidation(name, value))
        {
            return;
        }

        // A header that describes the body, such as Content-Type, goes on the content. The caller's value takes
        // the place of the one the SDK set.
        var described = request.Content!.Headers;
        if (described.NonValidated.Contains(name))
        {
            described.Remove(name);
        }

        if (!described.TryAddWithoutValidation(name, value))
        {
            throw new ArgumentException($"The header {name} cannot be sent with a request.", parameter);
        }
    }
}
