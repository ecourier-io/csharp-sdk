namespace Ecourier;

internal sealed partial class HttpTransport
{
    internal Task<HttpResponseMessage> GetAsync(string path, CancellationToken token) =>
        SendAsync(Request(HttpMethod.Get, path), false, token);

    internal Task<T> GetAsync<T>(string path, Func<ModelReader, T> read, CancellationToken token) =>
        GetAsync(path, typeof(T).Name, read, token);

    internal Task<T> GetAsync<T>(string path, string dataClass, Func<ModelReader, T> read, CancellationToken token) =>
        ReadAsync(Request(HttpMethod.Get, path), dataClass, read, token);

    internal Task<T> JsonAsync<TBody, T>(HttpMethod method, string path, TBody body,
        Action<ModelWriter, TBody> write, Func<ModelReader, T> read, CancellationToken token, string? argument = null,
        IEnumerable<(string Name, string Value, string Parameter)>? headers = null)
    {
        EnsureOpen();
        if (token.IsCancellationRequested)
        {
            return Task.FromCanceled<T>(token);
        }

        var content = RequestData.Json(body, write, argument);
        var request = Request(method, path, content);
        AddHeaders(request, headers ?? []);
        return ReadAsync(request, typeof(T).Name, read, token);
    }

    internal Task<Stream> StreamAsync(string path, CancellationToken token) =>
        BodyAsync(GetAsync(path, token), token);

    internal Task DeleteAsync(string path, CancellationToken token) =>
        DiscardAsync(SendAsync(Request(HttpMethod.Delete, path), false, token));

    internal Task<T> UploadAsync<T>(string path, byte[] payload,
        IEnumerable<(string Name, string Value, string Parameter)> headers,
        Func<ModelReader, T> read, CancellationToken token)
    {
        var request = Request(HttpMethod.Post, path, RequestData.Bytes(payload, "application/xml"));
        AddHeaders(request, headers);
        return ReadAsync(request, typeof(T).Name, read, token);
    }

    private static void AddHeaders(HttpRequestMessage request,
        IEnumerable<(string Name, string Value, string Parameter)> headers)
    {
        foreach (var (name, value, parameter) in headers)
        {
            Header(request, name, value, parameter);
        }
    }

    internal Task<T> FormAsync<T>(string path, byte[] pdf, Dictionary<string, string> fields,
        Func<ModelReader, T> read, CancellationToken token)
    {
        var form = new MultipartFormDataContent { { new ByteArrayContent(pdf), "pdf", "authorisation.pdf" } };
        foreach (var (name, value) in fields)
        {
            form.Add(new StringContent(value), name);
        }

        return ReadAsync(Request(HttpMethod.Post, path, form), typeof(T).Name, read, token);
    }
}
