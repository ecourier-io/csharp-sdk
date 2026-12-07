using System.Net;
using System.Net.Sockets;

namespace Ecourier.Tests;


[TestClass]
internal sealed class TransportTests
{
    private static TimeSpan ShortDeadline => TimeSpan.FromMilliseconds(250);

    private static LocalServer Silent() => new((_, _, token) => Task.Delay(Timeout.Infinite, token));

    [TestMethod]
    public async Task TestConnectionTimeoutNamesTheConnectionDeadline()
    {
        // TCP accepts the connection, but this listener never completes the TLS handshake.
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var client = new EcourierClient("key", $"https://{listener.LocalEndpoint}/v1",
            connectTimeout: ShortDeadline, requestTimeout: TimeSpan.FromSeconds(5));
        var error = await Assert.ThrowsAsync<NetworkException>(() => client.Companies.FindAsync("example"));
        Assert.Contains("connection timed out after 0.25 seconds", error.Message);
        Assert.IsInstanceOfType<TimeoutException>(error.GetBaseException());
    }

    [TestMethod]
    public async Task TestTimeoutPreservesUnderlyingCause()
    {
        await using var server = Silent();
        using var client = new EcourierClient("key", server.Address, requestTimeout: ShortDeadline);
        var error = await Assert.ThrowsAsync<NetworkException>(() => client.Companies.FindAsync("example"));
        Assert.IsTrue(error.InnerException is OperationCanceledException, "missing timeout cause");
    }

    [TestMethod]
    public async Task TestTimeoutAfterErrorHeadersIsNetworkFailure()
    {
        await using var server = new LocalServer(async (stream, _, token) =>
        {
            await LocalServer.WriteAsync(stream, "HTTP/1.1 404 Missing\r\nContent-Length: 12\r\n\r\npart", token);
            await Task.Delay(Timeout.Infinite, token);
        });
        using var client = new EcourierClient("key", server.Address, requestTimeout: ShortDeadline);
        var error = await Assert.ThrowsAsync<NetworkException>(() => client.Companies.FindAsync("example"));
        Assert.IsTrue(error.InnerException is OperationCanceledException, "missing timeout cause");
    }

    private static async Task<NetworkException> RefusedAsync()
    {
        // Reserve a loopback port without listening, so another test cannot claim it.
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        using var client = new EcourierClient("key", $"http://{socket.LocalEndPoint}/v1");
        return await Assert.ThrowsAsync<NetworkException>(() => client.Companies.FindAsync("example"));
    }

    [TestMethod]
    public async Task TestTimeoutAndRefusalHaveDifferentMessages()
    {
        var refused = await RefusedAsync();
        await using var server = Silent();
        using var client = new EcourierClient("key", server.Address, requestTimeout: ShortDeadline);
        var timeout = await Assert.ThrowsAsync<NetworkException>(() => client.Companies.FindAsync("example"));
        Assert.IsTrue(timeout.Message != refused.Message, "indistinguishable failures");
    }

    [TestMethod]
    public async Task TestTimeoutMessageSaysThatItWasATimeout()
    {
        var refused = await RefusedAsync();
        await using var server = Silent();
        using var client = new EcourierClient("key", server.Address, requestTimeout: ShortDeadline);
        var timeout = await Assert.ThrowsAsync<NetworkException>(() => client.Companies.FindAsync("example"));
        Assert.Contains("timed out after 0.25 seconds", timeout.Message);
        Assert.IsTrue(!refused.Message.Contains("timed out", StringComparison.Ordinal), refused.Message);
    }

    [TestMethod]
    public async Task TestDisposeDuringARequestSaysSo()
    {
        var arrived = new TaskCompletionSource();
        await using var server = new LocalServer((_, _, token) =>
        {
            arrived.SetResult();
            return Task.Delay(Timeout.Infinite, token);
        });
        using var client = new EcourierClient("key", server.Address);
        var pending = client.Companies.FindAsync("example");
        await arrived.Task;
        client.Dispose();
        var error = await Assert.ThrowsAsync<NetworkException>(() => pending);
        Assert.IsTrue(error.Message.Contains("disposed", StringComparison.Ordinal), error.Message);
    }

    [TestMethod]
    public async Task TestPendingRequestCancellationKeepsCallerToken()
    {
        var arrived = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var server = new LocalServer((_, _, token) =>
        {
            arrived.SetResult();
            return Task.Delay(Timeout.Infinite, token);
        });
        using var client = new EcourierClient("key", server.Address);
        using var cancel = new CancellationTokenSource();
        var pending = client.Companies.FindAsync("example", cancel.Token);
        await arrived.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cancel.Cancel();
        var error = await Assert.ThrowsAsync<OperationCanceledException>(() => pending);
        Assert.AreEqual(cancel.Token, error.CancellationToken);
        Assert.IsTrue(pending.IsCanceled);
    }

    [TestMethod]
    public Task TestReplyThatIsNotHttpKeepsLibraryCause() => UnreadableReplyAsync("garbled\r\n\r\n");

    [TestMethod]
    public Task TestOversizeHeadersKeepLibraryCause() =>
        UnreadableReplyAsync("HTTP/1.1 200 OK\r\nX-Test: " + new string('x', 100000) + "\r\n\r\n");

    private static async Task UnreadableReplyAsync(string reply)
    {
        await using var server = new LocalServer((stream, _, token) => LocalServer.WriteAsync(stream, reply, token));
        using var client = new EcourierClient("key", server.Address);
        var error = await Assert.ThrowsAsync<NetworkException>(() => client.Companies.FindAsync("example"));
        Assert.IsTrue(error.InnerException is HttpRequestException, "missing HTTP parser cause");
    }

    // Sends the headers and one byte of a longer body, and then nothing.
    private static LocalServer WithOutstandingBody() => new(async (stream, _, token) =>
    {
        await LocalServer.WriteAsync(stream, "HTTP/1.1 200 OK\r\nContent-Length: 256\r\n\r\na", token);
        await Task.Delay(Timeout.Infinite, token);
    });

    [TestMethod]
    public async Task TestStreamReturnsBeforeBodyCompletes()
    {
        await using var server = WithOutstandingBody();
        using var client = new EcourierClient("key", server.Address, requestTimeout: ShortDeadline);
        using var stream = await client.Documents.ContentAsXmlAsync("example").WaitAsync(ShortDeadline * 3);
        var first = new byte[1];
        Assert.IsTrue(await stream.ReadAsync(first) == 1 && first[0] == 'a', "first byte unavailable");
    }

    [TestMethod]
    public async Task TestStreamingPastRequestDeadline()
    {
        // The pieces take twice the timeout together. A pause is a fifth of it, so that a slow machine does not
        // turn one into a download that went quiet.
        await using var server = new LocalServer(async (stream, _, token) =>
        {
            await LocalServer.WriteAsync(stream, "HTTP/1.1 200 OK\r\nContent-Length: 10\r\n\r\n", token);
            for (var index = 0; index < 10; index++)
            {
                await Task.Delay(ShortDeadline / 5, token);
                await LocalServer.WriteAsync(stream, "x", token);
            }
        });
        using var client = new EcourierClient("key", server.Address, requestTimeout: ShortDeadline);
        using var stream = await client.Documents.RenderAsPdfAsync("example");
        using var reader = new StreamReader(stream);
        Assert.IsTrue(await reader.ReadToEndAsync() == "xxxxxxxxxx", "stream ended at request deadline");
    }

    [TestMethod]
    public async Task TestStreamThatGoesQuietGivesUp()
    {
        await using var server = WithOutstandingBody();
        using var client = new EcourierClient("key", server.Address, requestTimeout: ShortDeadline);
        using var stream = await client.Documents.RenderAsHtmlAsync("example");
        var error = await Assert.ThrowsAsync<IOException>(() => stream.CopyToAsync(Stream.Null));
        Assert.IsTrue(error.Message.Contains("0.25 seconds", StringComparison.Ordinal), error.Message);
        Assert.IsTrue(error.InnerException is OperationCanceledException, "missing cause");
    }

    [TestMethod]
    public async Task TestPendingStreamReadCancellationKeepsCallerToken()
    {
        await using var server = WithOutstandingBody();
        using var client = new EcourierClient("key", server.Address);
        using var stream = await client.Documents.RenderAsHtmlAsync("example");
        using var cancel = new CancellationTokenSource();
        var buffer = new byte[1];
        await stream.ReadExactlyAsync(buffer);
        var pending = stream.ReadAsync(buffer.AsMemory(), cancel.Token).AsTask();
        cancel.Cancel();
        var error = await Assert.ThrowsAsync<OperationCanceledException>(() => pending);
        Assert.AreEqual(cancel.Token, error.CancellationToken);
        Assert.IsTrue(pending.IsCanceled);
    }

    [TestMethod]
    public async Task TestSequentialRequestsReuseConnections()
    {
        await using var server = LocalServer.WithBody("{}");
        using var client = new EcourierClient("key", server.Address);
        for (var count = 0; count < 5; count++)
        {
            using var response = await client.RequestAsync("GET", "check");
            await response.Content.ReadAsByteArrayAsync();
        }

        Assert.IsTrue(server.Connections < 5, "no connection reuse");
    }

    [TestMethod]
    public async Task TestExceptionLogIncludesStackAndCause()
    {
        var error = await RefusedAsync();
        var text = error.ToString();
        Assert.IsTrue(error.StackTrace is { Length: > 0 } && text.Contains(error.StackTrace, StringComparison.Ordinal),
            "missing stack");
        Assert.IsTrue(error.InnerException is not null &&
            text.Contains(error.InnerException.GetType().Name, StringComparison.Ordinal), "missing cause");
    }

    [TestMethod]
    public async Task TestDisposeWithUnreadRawBody()
    {
        await using var server = WithOutstandingBody();
        using var client = new EcourierClient("key", server.Address);
        using var response = await client.Companies.GetAsync("example");
        await Task.Run(client.Dispose).WaitAsync(TimeSpan.FromSeconds(1));
        await BodyWasClosedAsync(await response.Content.ReadAsStreamAsync());
    }

    [TestMethod]
    public async Task TestDisposeWithUnreadStreamBody()
    {
        await using var server = WithOutstandingBody();
        using var client = new EcourierClient("key", server.Address);
        using var stream = await client.Documents.RenderAsPdfAsync("example");
        await Task.Run(client.Dispose).WaitAsync(TimeSpan.FromSeconds(1));
        await BodyWasClosedAsync(stream);
    }

    private static async Task BodyWasClosedAsync(Stream stream)
    {
        try
        {
            // One byte may already be buffered, but the incomplete response cannot finish.
            await stream.CopyToAsync(Stream.Null).WaitAsync(TimeSpan.FromSeconds(1));
        }
        catch (Exception failure) when (failure is IOException or ObjectDisposedException or HttpRequestException)
        {
            return;
        }

        throw new InvalidOperationException("The unread response was not interrupted.");
    }

    [TestMethod]
    public void TestDisposedListsRejectCallsBeforeReadingFilters()
    {
        using var client = new EcourierClient("key", "http://127.0.0.1");
        client.Dispose();
        var filters = new UnreadList<string>();
        Assert.ThrowsExactly<ObjectDisposedException>(() => { _ = client.Companies.List(country: filters); });
        Assert.ThrowsExactly<ObjectDisposedException>(() => { _ = client.Documents.List(companyId: filters); });
        Assert.ThrowsExactly<ObjectDisposedException>(() => { _ = client.Participants.List(companyId: filters); });
    }

    [TestMethod]
    public async Task TestEveryCallOnDisposedClientFailsImmediately()
    {
        await using var server = LocalServer.WithBody("{}");
        var client = new EcourierClient("key", server.Address);
        var list = client.Companies.List();
        client.Dispose();
        Func<Task>[] calls =
        [
            () => client.Companies.FindAsync("id"), () => client.Companies.GetAsync("id"),
            () => client.Documents.RenderAsPdfAsync("id"), () => Task.FromResult(client.Companies.List()),
            () => client.RequestAsync("GET", "/"), () => list.PageAsync(1),
        ];
        foreach (var call in calls)
        {
            var error = await Assert.ThrowsAsync<ObjectDisposedException>(call);
            Assert.IsTrue(error.ObjectName == typeof(EcourierClient).FullName, "the error names another type");
        }

        Assert.IsTrue(server.Connections == 0, "disposed client reached network");
    }
}
