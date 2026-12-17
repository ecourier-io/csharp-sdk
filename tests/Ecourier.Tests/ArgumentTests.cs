using System.Text.Json;

namespace Ecourier.Tests;

[TestClass]
internal sealed class ArgumentTests
{
    private const string PrivateText = "sensitive-marker";

    private static CompanyAuthorisationSignerData Signer =>
        new() { FirstName = "Ada", LastName = "Example", Title = "Director" };

    [TestMethod]
    public async Task TestArgumentMessagesHideRejectedValues()
    {
        await using var server = LocalServer.WithBody("{}");
        using var client = new EcourierClient("key", server.Address);
        var scheme = IdentifierScheme.GLN;
        Func<Task>[] invalid =
        [
            () => Task.FromResult(new EcourierClient(PrivateText + "\n")),
            () => Task.FromResult(new EcourierClient("key", "http://" + PrivateText)),
            () => client.RequestAsync("GET", "/../" + PrivateText),
            () => client.RequestAsync(PrivateText + " GET", "/"),
            () => client.RequestAsync("GET", "/",
                headers: new Dictionary<string, string> { ["X-Test"] = PrivateText + "\r" }),
            () => client.Documents.SendXmlAsync([], Channel.Peppol, scheme, PrivateText + "\n", scheme, "id"),
        ];
        foreach (var call in invalid)
        {
            var error = await Assert.ThrowsAsync<ArgumentException>(call);
            Assert.IsTrue(!error.Message.Contains(PrivateText, StringComparison.Ordinal), "value in message");
        }

        Assert.IsTrue(server.Connections == 0, "a refused value reached the network");
    }

    [TestMethod]
    public async Task TestArgumentErrorsNameTheParameter()
    {
        await using var server = LocalServer.WithBody("{}");
        using var client = new EcourierClient("key", server.Address);
        using var json = JsonDocument.Parse("{}");
        var scheme = IdentifierScheme.GLN;
        (Func<Task> Call, string Parameter)[] invalid =
        [
            (() => client.Companies.FindAsync(""), "company"),
            (() => client.Documents.FindAsync(".."), "document"),
            (() => client.Lookup.FindParticipantAsync(default, scheme, "id"), "channel"),
            (() => client.Documents.SendXmlAsync([], Channel.Peppol, scheme, "id", scheme, "a\nb"), "recipientId"),
            (() => client.Documents.SendXmlAsync([], Channel.Peppol, scheme, "id", scheme, "id",
                idempotencyKey: "a\0b"), "idempotencyKey"),
            (() => client.RequestAsync("G E T", "/"), "method"),
            (() => client.RequestAsync("GET", "/../other"), "path"),
            (() => client.RequestAsync("POST", "/", json: json.RootElement, body: []), "body"),
            (() => client.RequestAsync("GET", "/", headers: new Dictionary<string, string> { ["A B"] = "1" }),
                "headers"),
        ];
        foreach (var (call, parameter) in invalid)
        {
            var error = await Assert.ThrowsAsync<ArgumentException>(call);
            Assert.IsTrue(error.ParamName == parameter, $"{error.ParamName} for {parameter}");
        }

        Assert.IsTrue(server.Connections == 0, "a refused value reached the network");
    }

    [TestMethod]
    public void TestOpenEnumConstructorsRejectNull()
    {
        Func<string, object>[] constructors =
        [
            value => new AccountSchemeId(value),
            value => new Channel(value),
            value => new Currency(value),
            value => new Direction(value),
            value => new DocumentAttemptStatus(value),
            value => new DocumentStatus(value),
            value => new DocumentType(value),
            value => new IdentifierScheme(value),
            value => new InvoiceDocumentType(value),
            value => new Locale(value),
            value => new Mode(value),
            value => new PaymentMeansCode(value),
            value => new SubmissionFormat(value),
            value => new TaxCategoryCode(value),
        ];
        foreach (var create in constructors)
        {
            var name = create("Future").GetType().Name;
            var error = Assert.ThrowsExactly<ArgumentNullException>(() => create(null!), name);
            Assert.AreEqual("value", error.ParamName, name);
        }
    }

    [TestMethod]
    public async Task TestNullArgumentsAreArgumentErrors()
    {
        await using var server = LocalServer.WithBody("{}");
        using var client = new EcourierClient("key", server.Address);
        var scheme = IdentifierScheme.GLN;
        Func<Task>[] calls =
        [
            () => Task.FromResult(new EcourierClient(null!)),
            () => client.Companies.FindAsync(null!),
            () => client.Companies.CreateAsync(null!),
            () => client.Companies.UpdateAsync("id", null!),
            () => client.Companies.SubmitAuthorisationPdfAsync("id", null!),
            () => client.Companies.SubmitAuthorisationPdfAsync("id", new() { Pdf = null!, Signer = Signer }),
            () => client.Companies.SubmitAuthorisationPdfAsync("id", new() { Pdf = [], Signer = null! }),
            () => client.Companies.SubmitAuthorisationPdfAsync("id",
                new() { Pdf = [], Signer = Signer with { Title = null! } }),
            () => client.Participants.CreateAsync(null!),
            () => client.Participants.UpdateAsync("id", null!),
            () => client.Documents.SendJsonAsync(Channel.Peppol, null!),
            () => client.Documents.SendXmlAsync(null!, Channel.Peppol, scheme, "a", scheme, "b"),
            () => client.Documents.SendXmlAsync([], Channel.Peppol, scheme, null!, scheme, "b"),
            () => client.Documents.SendXmlAsync([], Channel.Peppol, scheme, "a", scheme, null!),
            () => client.Lookup.FindParticipantAsync(Channel.Peppol, scheme, null!),
            () => client.RequestAsync(null!, "/"),
            () => client.RequestAsync("GET", null!),
            () => client.RequestAsync("GET", "/", headers: new Dictionary<string, string> { ["X-Test"] = null! }),
            () => Task.FromResult(WebhookEventFactory.FromRequestBody(null!)),
            () => Task.FromResult(WebhookSignature.Verify(null!, "signature", "secret")),
        ];
        foreach (var call in calls)
        {
            await Assert.ThrowsAsync<ArgumentException>(call);
        }

        Assert.IsTrue(server.Connections == 0, "a call with a null argument reached the network");
    }

    // A call that cannot be made says so where it is written, and not where its task is awaited.
    [TestMethod]
    public void TestUsageErrorsAreThrownAtTheCall()
    {
        var closed = new EcourierClient("key");
        closed.Dispose();
        using var client = new EcourierClient("key");
        Func<Task>[] calls =
        [
            () => closed.Companies.FindAsync("id"), () => closed.Companies.DeleteAsync("id"),
            () => closed.Documents.ContentAsXmlAsync("id"), () => closed.RequestAsync("GET", "/"),
            () => client.Companies.FindAsync(""), () => client.Companies.CreateAsync(null!),
            () => client.Documents.MarkDeliveredAsync(".."), () => client.RequestAsync("G E T", "/"),
        ];
        foreach (var call in calls)
        {
            try
            {
                _ = call();
            }
            catch (Exception failure) when (failure is ArgumentException or ObjectDisposedException)
            {
                continue;
            }

            throw new InvalidOperationException("A call that cannot be made returned a task.");
        }
    }

    [TestMethod]
    public async Task TestHeaderOutsideHttpEncodingIsArgumentError()
    {
        await using var server = LocalServer.WithBody("{}");
        using var client = new EcourierClient("key", server.Address);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            client.RequestAsync("GET", "/", headers: new Dictionary<string, string> { ["X-Example"] = "☃" }));
        Assert.IsTrue(server.Connections == 0, "invalid header reached the network");
    }

    [TestMethod]
    public async Task TestHostHeaderIsOwnedByTheClient()
    {
        List<Received> requests = [];
        await using var server = LocalServer.Recording(requests);
        using var client = new EcourierClient("key", server.Address);
        using var response = await client.RequestAsync("GET", "/",
            headers: new Dictionary<string, string> { ["hOSt"] = "other.example" });
        Assert.IsTrue(requests[0].Headers("Host") is [var host] && host == $"Host: {new Uri(server.Address).Authority}",
            "Host");
    }

    [TestMethod]
    [DataRow("\"secret\\ud800\"", "json", false)]
    [DataRow("{\"list\":[\"secret\\udc00\"]}", "json.list[0]", false)]
    [DataRow("{\"list\":[{\"secret\\ud800\":1}]}", "json.list[0]", true)]
    public async Task TestCustomJsonRejectsInvalidUnicode(string text, string path, bool key)
    {
        await using var server = LocalServer.WithBody("{}");
        using var client = new EcourierClient("key", server.Address);
        using var json = JsonDocument.Parse(text);
        var error = await Assert.ThrowsAsync<ArgumentException>(() =>
            client.RequestAsync("POST", "check", json: json.RootElement));
        Assert.AreEqual(path, error.ParamName);
        Assert.IsFalse(error.Message.Contains("secret", StringComparison.Ordinal));
        Assert.AreEqual(key, error.Message.Contains("key", StringComparison.Ordinal));
        Assert.AreEqual(0, server.Connections);
    }

    [TestMethod]
    public async Task TestCustomJsonPreservesUnicode()
    {
        List<Received> requests = [];
        await using var server = LocalServer.Recording(requests);
        using var client = new EcourierClient("key", server.Address);
        using var json = JsonDocument.Parse("""{"\ud83d\ude00\ufffd":"\ud83d\ude00\ufffd"}""");
        using var response = await client.RequestAsync("POST", "check", json: json.RootElement);
        using var sent = JsonDocument.Parse(requests.Single().Body);
        Assert.AreEqual("😀�", sent.RootElement.GetProperty("😀�").GetString());
    }

    [TestMethod]
    public async Task TestCallerContentTypeReplacesTheClients()
    {
        List<Received> requests = [];
        await using var server = LocalServer.Recording(requests);
        using var client = new EcourierClient("key", server.Address);
        using var json = JsonDocument.Parse("""{"name":"Example"}""");
        var headers = new Dictionary<string, string> { ["content-type"] = "application/vnd.example+json" };
        using var response = await client.RequestAsync("POST", "check", headers: headers, json: json.RootElement);
        Assert.IsTrue(requests[0].Headers("Content-Type") is [var type] &&
            type.EndsWith(": application/vnd.example+json", StringComparison.Ordinal), "Content-Type");
        Assert.IsTrue(requests[0].Body == """{"name":"Example"}""", "body");
    }

    [TestMethod]
    public async Task TestContentHeaderWithoutBodyIsSent()
    {
        List<Received> requests = [];
        await using var server = LocalServer.Recording(requests);
        using var client = new EcourierClient("key", server.Address);
        var headers = new Dictionary<string, string> { ["Content-Language"] = "da" };
        using var response = await client.RequestAsync("GET", "check", headers: headers);
        Assert.IsTrue(requests[0].Headers("Content-Language") is ["Content-Language: da"], "Content-Language");
    }

    [TestMethod]
    [DataRow("check?country=NO#list", "/v1/check?country=NO&country=DK&country=SE")]
    [DataRow("check#list?country=NO", "/v1/check?country=DK&country=SE")]
    [DataRow("check?#list", "/v1/check?country=DK&country=SE")]
    [DataRow("check?q=abc?#list", "/v1/check?q=abc?&country=DK&country=SE")]
    [DataRow("check?q=%23list", "/v1/check?q=%23list&country=DK&country=SE")]
    public async Task TestRawFiltersReachTheServer(string path, string expected)
    {
        List<Received> requests = [];
        await using var server = LocalServer.Recording(requests);
        using var client = new EcourierClient("key", server.Address);
        var query = new Dictionary<string, string[]> { ["country"] = ["DK", "SE"] };
        using var response = await client.RequestAsync("GET", path, query);
        Assert.AreEqual(expected, requests.Single().Target);
    }
}
