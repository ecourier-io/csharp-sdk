using System.Text;
using System.Text.Json;

namespace Ecourier.Tests;

[TestClass]
internal sealed class ResponseTests
{
    private const string PrivateText = "sensitive-marker";

    private static string DeepJson => new string('[', 100) + new string(']', 100);

    [TestMethod]
    [DataRow(200)]
    [DataRow(422)]
    public async Task TestResponseOutlivesOutgoingRequestContent(int status)
    {
        await using var server = LocalServer.WithBody("{}", status);
        using var client = new EcourierClient("key", server.Address);
        var pending = client.RequestAsync("POST", "example", body: [1, 2, 3]);
        using var response = status == 200 ? await pending :
            (await Assert.ThrowsAsync<ValidationException>(() => pending)).Response;
        Assert.AreEqual("{}", await response.Content.ReadAsStringAsync());
        var outgoing = response.RequestMessage!.Content!;
        await Assert.ThrowsAsync<ObjectDisposedException>(() => outgoing.ReadAsByteArrayAsync());
    }

    [TestMethod]
    public async Task TestInvalidJsonKeepsParserCause()
    {
        const string body = "{\n  \"id\": ]\n}";
        var parser = Assert.Throws<JsonException>(() => JsonDocument.Parse(body));
        await using var server = LocalServer.WithBody(body);
        using var client = new EcourierClient("key", server.Address);
        var error = await Assert.ThrowsExactlyAsync<UnexpectedResponseException>(
            () => client.Companies.FindAsync("example"));
        using var response = error.Response;
        var diagnostic = Assert.IsInstanceOfType<JsonException>(error.InnerException);
        Assert.AreEqual(parser.LineNumber, diagnostic.LineNumber);
        Assert.AreEqual(parser.BytePositionInLine, diagnostic.BytePositionInLine);
        Assert.DoesNotContain(parser.Message, error.ToString());
        Assert.AreEqual(body, await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task TestUnreadableCompanyNameKeepsTheResponse()
    {
        const string body = """{"id":"id","name":"\uD800"}""";
        await using var server = LocalServer.WithBody(body);
        using var client = new EcourierClient("key", server.Address);
        var error = await Assert.ThrowsAsync<UnexpectedResponseException>(() => client.Companies.FindAsync("id"));
        using var response = error.Response;
        Assert.AreEqual(body, await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    [DataRow("""{"message":"\uD800"}""")]
    [DataRow("""{"message":"Invalid","errors":{"name":["\uD800"]}}""")]
    [DataRow("""{"errors":{"\uD800":["invalid"]}}""")]
    public async Task TestUnreadableErrorTextKeepsTheStatus(string body)
    {
        await using var server = LocalServer.WithBody(body, 422);
        using var client = new EcourierClient("key", server.Address);
        var error = await Assert.ThrowsAsync<ValidationException>(() => client.Companies.FindAsync("id"));
        using var response = error.Response;
        Assert.AreEqual(422, error.Status);
        Assert.AreEqual("Request failed with status 422.", error.Message);
        Assert.IsEmpty(error.Errors);
        Assert.AreEqual(body, await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public void TestUnreadableWebhookEventNameIsAnArgumentError()
    {
        var body = """{"event_id":"id","event":"\uD800"}"""u8.ToArray();
        var error = Assert.ThrowsExactly<ArgumentException>(() => WebhookEventFactory.FromRequestBody(body));
        Assert.AreEqual("body", error.ParamName);
    }

    // The body arrives in pieces and without a length, as a proxy's page can.
    [TestMethod]
    public async Task TestUnexpectedResponseBodyStaysReadable()
    {
        const string reply = "HTTP/1.1 200 OK\r\nTransfer-Encoding: chunked\r\n\r\n4\r\n<htm\r\n2\r\nl>\r\n0\r\n\r\n";
        await using var server = new LocalServer((stream, _, token) => LocalServer.WriteAsync(stream, reply, token));
        using var client = new EcourierClient("key", server.Address);
        var error = await Assert.ThrowsExactlyAsync<UnexpectedResponseException>(
            () => client.Companies.FindAsync("example"));
        using var reader = new StreamReader(await error.Response.Content.ReadAsStreamAsync());
        Assert.IsTrue(await reader.ReadToEndAsync() == "<html>", "the stream of the response");
        Assert.IsTrue(await error.Response.Content.ReadAsStringAsync() == "<html>", "the text of the response");
    }

    // The first is not JSON. The second is JSON with a value its field cannot hold, and the third lacks a field.
    [TestMethod]
    [DataRow(PrivateText)]
    [DataRow($$"""{"id":"1","name":["{{PrivateText}}"]}""")]
    [DataRow($$"""{"id":"{{PrivateText}}"}""")]
    public async Task TestUnexpectedResponseMessageHidesBody(string body)
    {
        await using var server = LocalServer.WithBody(body);
        using var client = new EcourierClient("key", server.Address);
        var error = await Assert.ThrowsAsync<UnexpectedResponseException>(() => client.Companies.FindAsync("example"));
        Assert.DoesNotContain(PrivateText, error.ToString());
    }

    [TestMethod]
    public async Task TestInvalidFieldMessageNamesTheField()
    {
        await using var server = LocalServer.WithBody("""{"id":"1","name":7}""");
        using var client = new EcourierClient("key", server.Address);
        var error = await Assert.ThrowsAsync<InvalidResponseFieldException>(
            () => client.Companies.FindAsync("example"));
        Assert.Contains("CompanyData.name", error.Message);
        Assert.DoesNotContain("7", error.Message);
    }

    [TestMethod]
    public async Task TestDeepJsonInResponseIsUnexpectedResponse()
    {
        await using var server = LocalServer.WithBody(DeepJson);
        using var client = new EcourierClient("key", server.Address);
        await Assert.ThrowsExactlyAsync<UnexpectedResponseException>(() => client.Companies.FindAsync("example"));
    }

    [TestMethod]
    public async Task TestDeepJsonInWebhookIsArgumentError()
    {
        var error = Assert.Throws<ArgumentException>(() =>
            WebhookEventFactory.FromRequestBody(Encoding.UTF8.GetBytes(DeepJson)));
        Assert.IsTrue(error.Message.Contains("not JSON", StringComparison.Ordinal), error.Message);
    }

    [TestMethod]
    public async Task TestDeepJsonInErrorResponseHasNoMessage()
    {
        await using var server = LocalServer.WithBody(DeepJson, 403);
        using var client = new EcourierClient("key", server.Address);
        var error = await Assert.ThrowsAsync<ForbiddenException>(() => client.Companies.FindAsync("example"));
        Assert.IsTrue(error.Message == "Request failed with status 403.", "unreadable error response");
    }

    [TestMethod]
    public async Task TestWebhookErrorSaysWhatIsWrong()
    {
        (string Body, string Words)[] cases =
        [
            (PrivateText, "not JSON"), ("[]", "not an object"),
            ("""{"event":"Document.Send.Created"}""", "event_id"),
            ("""{"event":"Document.Send.Created","event_id":"1","payload":{}}""", "payload.document"),
            ($$"""{"event":"Later","event_id":"1","occurred_at":"{{PrivateText}}"}""", "occurred_at"),
        ];
        foreach (var (body, words) in cases)
        {
            var error = Assert.Throws<ArgumentException>(() =>
                WebhookEventFactory.FromRequestBody(Encoding.UTF8.GetBytes(body)));
            Assert.IsTrue(error.ParamName == "body" && error.Message.Contains(words, StringComparison.Ordinal), words);
            Assert.IsTrue(!error.ToString().Contains(PrivateText, StringComparison.Ordinal), "body in the error");
        }
    }
}
