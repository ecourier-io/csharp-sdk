using System.Reflection;

namespace Ecourier.Tests;

[TestClass]
internal sealed class OptionTests
{
    // Reads a private field of the SDK, for what a caller cannot see without a request to the real API.
    private static T Field<T>(object instance, string name) =>
        (T)instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(instance)!;

    private static object Transport(EcourierClient client) => Field<object>(client, "transport");

    [TestMethod]
    public void TestNullBaseUrlNamesTheArgument()
    {
        var error = Assert.ThrowsExactly<ArgumentNullException>(() => new EcourierClient("key", null!));
        Assert.AreEqual("baseUrl", error.ParamName);
    }

    [TestMethod]
    public void TestDefaultBaseUrl()
    {
        using var client = new EcourierClient("key");
        Assert.IsTrue(Field<HttpClient>(Transport(client), "client").BaseAddress?.AbsoluteUri ==
            "https://api.ecourier.io/v1/", "default API root");
    }

    [TestMethod]
    public async Task TestPlainHttpIsRefusedOutsideLoopback()
    {
        // The last is a loopback address to .NET, and is not one of the hosts the SDK accepts.
        string[] hosts =
        [
            "example.test", "localhost.example.test", "notlocalhost", "localhost.", "128.0.0.1", "126.255.255.255",
            "0.0.0.0", "[::2]", "[::ffff:127.0.0.1]",
        ];
        foreach (var host in hosts)
        {
            ArgumentException? error = null;
            try
            {
                using var client = new EcourierClient("key", $"http://{host}/v1");
            }
            catch (ArgumentException refused)
            {
                error = refused;
            }

            Assert.IsTrue(error is { ParamName: "baseUrl" }, $"plain HTTP to {host} was not refused");
            Assert.Contains("https", error.Message);
        }
    }

    [TestMethod]
    public void TestPlainHttpIsAcceptedForLoopback()
    {
        string[] hosts = ["localhost", "LOCALHOST", "app.localhost", "127.0.0.1", "127.255.255.255", "[::1]"];
        foreach (var host in hosts)
        {
            using var client = new EcourierClient("key", $"http://{host}:8080/v1");
        }
    }

    [TestMethod]
    public async Task TestBaseUrlErrorSaysWhatIsWrong()
    {
        (string Url, string Words)[] cases =
        [
            ("api.example.test/v1", "absolute"), ("https://user@example.test/v1", "user information"),
            ("https://example.test/v1?page=1", "query"), ("ftp://example.test/v1", "https"),
        ];
        foreach (var (url, words) in cases)
        {
            var error = Assert.Throws<ArgumentException>(() => new EcourierClient("key", url));
            Assert.IsTrue(error.ParamName == "baseUrl" && error.Message.Contains(words, StringComparison.Ordinal), url);
        }
    }

    [TestMethod]
    public void TestTimeoutDefaults() => CheckTimeouts(null, null, 10, 100);

    [TestMethod]
    public void TestTimeoutOverrides() => CheckTimeouts(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(3), 2, 3);

    private static void CheckTimeouts(TimeSpan? connect, TimeSpan? request, int expectedConnect, int expectedRequest)
    {
        using var client = new EcourierClient("key", connectTimeout: connect, requestTimeout: request);
        var handler = Field<SocketsHttpHandler>(Transport(client), "handler");
        Assert.IsTrue(handler.ConnectTimeout.TotalSeconds == expectedConnect, "connection timeout");
        Assert.IsTrue(Field<TimeSpan>(Transport(client), "requestTimeout").TotalSeconds == expectedRequest,
            "request timeout");
    }

    [TestMethod]
    public async Task TestEmptyApiKeyIsRefused()
    {
        var error = Assert.Throws<ArgumentException>(() => new EcourierClient(""));
        Assert.IsTrue(error.ParamName == "apiKey", "the error does not name apiKey");
    }

    [TestMethod]
    public async Task TestApiKeyThatCannotBeSentIsRefused()
    {
        foreach (var key in new[] { "key\nX-Other: 1", "key\0", "nøgle" })
        {
            var error = Assert.Throws<ArgumentException>(() => new EcourierClient(key));
            Assert.IsTrue(error.ParamName == "apiKey", "the error does not name apiKey");
        }
    }

    [TestMethod]
    public async Task TestUnusableConnectTimeoutIsRefused()
    {
        foreach (var timeout in UnusableTimeouts)
        {
            var error = Assert.Throws<ArgumentException>(() => new EcourierClient("key", connectTimeout: timeout));
            Assert.IsTrue(error.ParamName == "connectTimeout", "the error does not name connectTimeout");
        }
    }

    [TestMethod]
    public async Task TestUnusableRequestTimeoutIsRefused()
    {
        foreach (var timeout in UnusableTimeouts)
        {
            var error = Assert.Throws<ArgumentException>(() => new EcourierClient("key", requestTimeout: timeout));
            Assert.IsTrue(error.ParamName == "requestTimeout", "the error does not name requestTimeout");
        }
    }

    // Zero, negative, and the two values .NET has for a duration without an end.
    private static TimeSpan[] UnusableTimeouts =>
        [TimeSpan.Zero, TimeSpan.FromSeconds(-1), Timeout.InfiniteTimeSpan, TimeSpan.MaxValue];
}
