using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Ecourier.Tests;

// One request as the server read it: the request line with the headers, and the body.
internal sealed record Received(string Head, string Body)
{
    internal string Method => Head.Split(' ')[0];

    internal string Target => Head.Split(' ')[1];

    // The value of the first header with the name, or null where the request has none.
    internal string? Header(string name) =>
        Headers(name) is [var line, ..] ? line[(line.IndexOf(':') + 1)..].Trim() : null;

    internal string[] Headers(string name) => Head.Split('\n').Select(line => line.Trim())
        .Where(line => line.StartsWith(name + ":", StringComparison.OrdinalIgnoreCase)).ToArray();
}

internal sealed class LocalServer : IAsyncDisposable
{
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource stop = new();
    private readonly ConcurrentBag<Task> clients = [];
    private readonly Func<NetworkStream, Received, CancellationToken, Task> respond;
    private readonly Task accepting;
    private int connections;

    internal LocalServer(Func<NetworkStream, Received, CancellationToken, Task> respond)
    {
        this.respond = respond;
        listener.Start();
        Address = $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/v1";
        accepting = AcceptAsync();
    }

    internal string Address { get; }
    internal int Connections => Volatile.Read(ref connections);

    internal static LocalServer WithBody(string body, int status = 200) =>
        new((stream, _, token) => ReplyAsync(stream, body, status, token));

    // Answers every request with the status, and keeps what it was sent.
    internal static LocalServer Recording(List<Received> requests, int status = 200) =>
        new((stream, request, token) =>
        {
            requests.Add(request);
            return ReplyAsync(stream, "{}", status, token);
        });

    internal static Task ReplyAsync(NetworkStream stream, string body, int status, CancellationToken token) =>
        WriteAsync(stream, $"HTTP/1.1 {status} Response\r\nContent-Length: {Encoding.UTF8.GetByteCount(body)}\r\n" +
            $"Content-Type: application/json\r\n\r\n{body}", token);

    internal static Task WriteAsync(NetworkStream stream, string text, CancellationToken token) =>
        stream.WriteAsync(Encoding.UTF8.GetBytes(text), token).AsTask();

    private async Task AcceptAsync()
    {
        while (!stop.IsCancellationRequested)
        {
            var client = await listener.AcceptTcpClientAsync(stop.Token);
            Interlocked.Increment(ref connections);
            clients.Add(ServeAsync(client));
        }
    }

    private async Task ServeAsync(TcpClient client)
    {
        using (client)
        using (var stream = client.GetStream())
        // Latin-1 has one character for each byte, so a body is read by the length its header gives.
        using (var reader = new StreamReader(stream, Encoding.Latin1, leaveOpen: true))
        {
            while (!stop.IsCancellationRequested)
            {
                var head = new StringBuilder();
                string? line;
                while ((line = await reader.ReadLineAsync(stop.Token)) is { Length: > 0 })
                {
                    head.AppendLine(line);
                }

                if (line is null)
                {
                    return;
                }

                var request = new Received(head.ToString(), "");
                var body = new char[request.Headers("Content-Length").Select(Length).FirstOrDefault()];
                if (body.Length > 0)
                {
                    await reader.ReadBlockAsync(body, stop.Token);
                }

                await respond(stream, request with { Body = new string(body) }, stop.Token);
            }
        }
    }

    private static int Length(string header) => int.Parse(header.Split(':')[1], CultureInfo.InvariantCulture);

    public async ValueTask DisposeAsync()
    {
        await stop.CancelAsync();
        listener.Stop();
        await DrainAsync(accepting);
        await DrainAsync(Task.WhenAll(clients));
        stop.Dispose();
    }

    private static async Task DrainAsync(Task task)
    {
        try
        {
            await task;
        }
        catch (Exception failure) when (failure is OperationCanceledException or IOException or SocketException)
        {
            // A test may close either peer while it is waiting for headers.
        }
    }
}
