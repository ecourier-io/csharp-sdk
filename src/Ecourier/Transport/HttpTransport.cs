using System.Buffers;
using System.Globalization;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Ecourier;

internal sealed partial class HttpTransport : IDisposable
{
    private readonly SocketsHttpHandler handler;
    private readonly HttpClient client;
    private readonly string apiKey;
    private readonly TimeSpan requestTimeout;
    private readonly ConditionalWeakTable<Stream, object> connections = [];
    private volatile bool disposed;

    internal HttpTransport(string apiKey, string baseUrl, TimeSpan connectTimeout, TimeSpan requestTimeout)
    {
        ArgumentException.ThrowIfNullOrEmpty(apiKey);
        if (!Sendable(apiKey))
        {
            throw new ArgumentException("apiKey has a character that cannot be sent in a header.", nameof(apiKey));
        }

        var root = Root(baseUrl);
        Limit(connectTimeout, LongestConnectTimeout, nameof(connectTimeout));
        Limit(requestTimeout, LongestRequestTimeout, nameof(requestTimeout));
        this.apiKey = apiKey;
        this.requestTimeout = requestTimeout;
        handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false, // Redirect statuses reach the caller as API errors.
            ConnectTimeout = connectTimeout,
            PlaintextStreamFilter = TrackConnection, // Dispose must also end bodies handed to the caller.
        };
        client = new HttpClient(handler)
        {
            BaseAddress = root,
            Timeout = Timeout.InfiniteTimeSpan, // One deadline also covers buffered body reads.
        };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent());
    }

    internal static string Segment(string value, [CallerArgumentExpression(nameof(value))] string? name = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(value, name);
        if (value is "." or "..")
        {
            // Percent-encoding leaves a dot as it is, and such a segment would change the path.
            throw new ArgumentException($"{name} cannot be a path segment of dots alone.", name);
        }

        return Uri.EscapeDataString(value);
    }

    // A request without a body gets empty content. The handler otherwise sends such a request again when the
    // connection closes before a response, and a header that describes the body needs content to go on.
    internal static HttpRequestMessage Request(HttpMethod method, Uri target, HttpContent? content = null) =>
        new(method, target) { Content = content ?? new ByteArrayContent([]) };

    internal static HttpRequestMessage Request(HttpMethod method, string path, HttpContent? content = null) =>
        Request(method, new Uri(path, UriKind.Relative), content);

    internal void EnsureOpen() => ObjectDisposedException.ThrowIf(disposed, typeof(EcourierClient));

    // What is wrong before a request is made is thrown here, at the call, and not from the task.
    internal Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, bool buffer, CancellationToken token)
    {
        EnsureOpen();
        return ExchangeAsync(request, buffer, token);
    }

    private async Task<HttpResponseMessage> ExchangeAsync(
        HttpRequestMessage request, bool buffer, CancellationToken token)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(requestTimeout);
        using (request)
        {
            return await ReceiveAsync(request, buffer, deadline.Token, token).ConfigureAwait(false);
        }
    }

    private async Task<HttpResponseMessage> ReceiveAsync(
        HttpRequestMessage request, bool buffer, CancellationToken deadline, CancellationToken caller)
    {
        HttpResponseMessage? response = null;
        byte[]? body = null;
        try
        {
            response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline)
                .ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                body = await response.Content.ReadAsByteArrayAsync(deadline).ConfigureAwait(false);
            }
            else if (buffer)
            {
                await response.Content.LoadIntoBufferAsync(deadline).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException failure) when (caller.IsCancellationRequested)
        {
            response?.Dispose();
            throw new TaskCanceledException(failure.Message, failure, caller);
        }
        catch (Exception failure) when (!caller.IsCancellationRequested)
        {
            response?.Dispose();
            throw new NetworkException(Failure(failure, deadline.IsCancellationRequested), failure);
        }

        if (!response.IsSuccessStatusCode)
        {
            throw ResponseErrors.Create(response, body!, apiKey);
        }

        return response;
    }

    // The message has the kind of the failure and not its text, which can name a host.
    private string Failure(Exception failure, bool timedOut)
    {
        var kind = failure.GetType().Name;
        if (disposed)
        {
            return $"The client was disposed before the request finished ({kind}).";
        }

        if (!timedOut && failure.GetBaseException() is TimeoutException)
        {
            return string.Create(CultureInfo.InvariantCulture,
                $"The connection timed out after {handler.ConnectTimeout.TotalSeconds:0.###} seconds ({kind}).");
        }

        return timedOut
            ? string.Create(CultureInfo.InvariantCulture,
                $"The request timed out after {requestTimeout.TotalSeconds:0.###} seconds ({kind}).")
            : $"The request failed ({kind}).";
    }

    private Task<T> ReadAsync<T>(
        HttpRequestMessage request, string dataClass, Func<ModelReader, T> read, CancellationToken token) =>
        ParseAsync(SendAsync(request, true, token), dataClass, read);

    private static async Task<T> ParseAsync<T>(
        Task<HttpResponseMessage> pending, string dataClass, Func<ModelReader, T> read)
    {
        var response = await pending.ConfigureAwait(false);
        // The whole body is in the response by now, and stays there for a caller who gets an error. The parser reads
        // it from a rented array, so that no second array is made for each response.
        var body = response.Content.ReadAsStream();
        var rented = ArrayPool<byte>.Shared.Rent((int)body.Length);
        try
        {
            var length = body.ReadAtLeast(rented, (int)body.Length);
            body.Position = 0; // A caller who reads the response's stream after an error starts at its first byte.
            using var document = JsonDocument.Parse(rented.AsMemory(0, length));
            var result = ModelReader.Read(document.RootElement, dataClass, read);
            response.Dispose();
            return result;
        }
        catch (JsonException failure)
        {
            // Exception.ToString includes the inner message. Keep the parser location without its input text.
            var diagnostic = new JsonException("Invalid JSON in the response.", null,
                failure.LineNumber, failure.BytePositionInLine);
            throw new UnexpectedResponseException("The response body is not JSON.", response, diagnostic);
        }
        catch (MissingValueException failure)
        {
            throw new MissingResponseFieldException(failure.DataClass, failure.Field, response);
        }
        catch (InvalidValueException failure)
        {
            throw new InvalidResponseFieldException(failure.DataClass, failure.Field, response, failure);
        }
        catch (UnreadableException failure)
        {
            throw new UnexpectedResponseException(failure.Message, response, failure);
        }
        catch
        {
            response.Dispose();
            throw;
        }
        finally
        {
            // A body can hold customer data, which is not left in an array that other code rents next.
            ArrayPool<byte>.Shared.Return(rented, clearArray: true);
        }
    }

    private async Task<Stream> BodyAsync(Task<HttpResponseMessage> pending, CancellationToken token)
    {
        var response = await pending.ConfigureAwait(false);
        var body = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        return new IdleTimeoutStream(body, requestTimeout);
    }

    private static async Task DiscardAsync(Task<HttpResponseMessage> pending)
    {
        using var response = await pending.ConfigureAwait(false);
    }

    private ValueTask<Stream> TrackConnection(SocketsHttpPlaintextStreamFilterContext context, CancellationToken token)
    {
        lock (connections)
        {
            EnsureOpen();
            // The handler owns the stream. Weak keys let it reclaim closed connections during normal operation.
            connections.Add(context.PlaintextStream, new object());
        }

        return ValueTask.FromResult(context.PlaintextStream);
    }

    public void Dispose()
    {
        Stream[] active;
        lock (connections)
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            active = connections.Select(entry => entry.Key).ToArray();
            connections.Clear();
        }

        client.Dispose();
        foreach (var stream in active)
        {
            stream.Dispose();
        }
    }
}
