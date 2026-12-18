using System.Collections;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ecourier.Tests;

// Each data object of a request is written by a function that names its fields. These tests set every property a
// caller can set, by reflection, and compare what the server gets with what the properties hold. A property that a
// later change adds and forgets to write fails here.
[TestClass]
internal sealed class RequestBodyTests
{
    private sealed class RequestSample
    {
        private int sequence;

        internal T Filled<T>() => (T)Model(typeof(T), typeof(T).Name);

        private object Model(Type type, string path)
        {
            var model = Activator.CreateInstance(type)!;
            foreach (var property in type.GetProperties().Where(property => property.SetMethod is not null))
            {
                var held = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
                property.SetValue(model, Sample(held, $"{path}.{property.Name}"));
            }

            return model;
        }

        private object Sample(Type type, string path)
        {
            if (type == typeof(string))
            {
                return path;
            }

            if (type == typeof(int))
            {
                return ++sequence;
            }

            if (type == typeof(DateOnly))
            {
                return new DateOnly(2026, 1, 1).AddDays(++sequence);
            }

            if (type.IsGenericType)
            {
                var item = type.GenericTypeArguments[0];
                var items = Array.CreateInstance(item, 1);
                items.SetValue(Sample(item, path + "[0]"), 0);
                return items;
            }

            // An open enum can hold its path as its wire value, just like a string property.
            return type.IsValueType ? Activator.CreateInstance(type, path)! : Model(type, path);
        }
    }

    private static JsonNode? Expected(object? value) => value switch
    {
        null => null,
        string text => text,
        int number => number,
        DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        IEnumerable items => new JsonArray(items.Cast<object?>().Select(Expected).ToArray()),
        ValueType open => open.ToString(),
        _ => new JsonObject(value.GetType().GetProperties().Select(property => KeyValuePair.Create(
            JsonNamingPolicy.SnakeCaseLower.ConvertName(property.Name), Expected(property.GetValue(value))))),
    };

    private static async Task SendsEveryFieldAsync<T>(
        Func<EcourierClient, T, Task> send, Func<JsonNode?, JsonNode?> wrap)
    {
        List<Received> requests = [];
        await using var server = LocalServer.Recording(requests, 400);
        using var client = new EcourierClient("key", server.Address);
        var data = new RequestSample().Filled<T>();
        await Assert.ThrowsAsync<BadRequestException>(() => send(client, data));
        var sent = JsonNode.Parse(requests[0].Body);
        var expected = wrap(Expected(data));
        Assert.IsTrue(JsonNode.DeepEquals(sent, expected),
            $"sent {sent?.ToJsonString()}, set {expected?.ToJsonString()}");
    }

    [TestMethod]
    public Task TestCreateCompanySendsEveryField() => SendsEveryFieldAsync<CreateCompanyData>(
        (client, data) => client.Companies.CreateAsync(data), body => body);

    [TestMethod]
    public Task TestUpdateCompanySendsEveryField() => SendsEveryFieldAsync<UpdateCompanyData>(
        (client, data) => client.Companies.UpdateAsync("id", data), body => body);

    [TestMethod]
    public Task TestCreateParticipantSendsEveryField() => SendsEveryFieldAsync<CreateParticipantData>(
        (client, data) => client.Participants.CreateAsync(data), body => body);

    [TestMethod]
    public Task TestUpdateParticipantSendsEveryField() => SendsEveryFieldAsync<UpdateParticipantData>(
        (client, data) => client.Participants.UpdateAsync("id", data), body => body);

    [TestMethod]
    public Task TestSendJsonSendsEveryField() => SendsEveryFieldAsync<InvoiceDocumentData>(
        (client, data) => client.Documents.SendJsonAsync(Channel.Peppol, data),
        body => new JsonObject { ["channel"] = "Peppol", ["document"] = body });

    [TestMethod]
    public void TestRequestSampleSetsOptionalFields()
    {
        // The comparison above means something only if the sample really sets the optional properties.
        var line = new RequestSample().Filled<InvoiceDocumentData>().Lines[0];
        Assert.AreEqual("InvoiceDocumentData.Lines[0].TaxCategory.Percent", line.TaxCategory?.Percent);
        Assert.AreNotEqual(line.SellersItemId, line.BuyersItemId);
    }

    [TestMethod]
    [DataRow(0xD800)]
    [DataRow(0xDC00)]
    public async Task TestInvoiceWithUnpairedSurrogateNamesItsField(int codeUnit)
    {
        await using var server = LocalServer.WithBody("{}");
        using var client = new EcourierClient("key", server.Address);
        var source = new RequestSample().Filled<InvoiceDocumentData>();
        var invalid = source.Lines[0] with { SellersItemId = "private-marker" + (char)codeUnit };
        var invoice = source with { Lines = [source.Lines[0], invalid] };
        var error = Assert.ThrowsExactly<ArgumentException>(() =>
        {
            _ = client.Documents.SendJsonAsync(Channel.Peppol, invoice);
        });
        Assert.AreEqual("document.Lines[1].SellersItemId", error.ParamName);
        Assert.DoesNotContain("private-marker", error.ToString());
        Assert.AreEqual(0, server.Connections);
    }

    [TestMethod]
    public async Task TestEnumListWithUnpairedSurrogateNamesItsItem()
    {
        await using var server = LocalServer.WithBody("{}");
        using var client = new EcourierClient("key", server.Address);
        var data = new UpdateParticipantData { Channels = [Channel.Peppol, new Channel("a\uDC00b")] };
        var error = Assert.ThrowsExactly<ArgumentException>(() =>
        {
            _ = client.Participants.UpdateAsync("id", data);
        });
        Assert.AreEqual("data.Channels[1]", error.ParamName);
        Assert.AreEqual(0, server.Connections);
    }

    private static CompanyAuthorisationSignerData Signer =>
        new() { FirstName = "𐀀da", LastName = "Dahl�", Title = "Direktør" };

    [TestMethod]
    public async Task TestCompanyJsonPreservesSignerText()
    {
        List<Received> requests = [];
        await using var server = LocalServer.Recording(requests, 400);
        using var client = new EcourierClient("key", server.Address);
        var signer = Signer;
        var company = new CreateCompanyData { Name = "Example", CompanyNo = "1", Country = "DK", Signer = signer };
        var error = await Assert.ThrowsAsync<BadRequestException>(() => client.Companies.CreateAsync(company));
        using var response = error.Response;
        var bytes = Encoding.Latin1.GetBytes(requests.Single().Body);
        using var json = JsonDocument.Parse(bytes);
        var sent = json.RootElement.GetProperty("signer");
        Assert.AreEqual(signer.FirstName, sent.GetProperty("first_name").GetString());
        Assert.AreEqual(signer.LastName, sent.GetProperty("last_name").GetString());
        Assert.AreEqual(signer.Title, sent.GetProperty("title").GetString());
    }

    [TestMethod]
    public async Task TestCompanyJsonRejectsUnpairedSurrogateInSigner()
    {
        await using var server = LocalServer.WithBody("{}");
        using var client = new EcourierClient("key", server.Address);
        var signer = Signer with { FirstName = "a\uD800" };
        var company = new CreateCompanyData { Name = "Example", CompanyNo = "1", Country = "DK", Signer = signer };
        var error = Assert.ThrowsExactly<ArgumentException>(() =>
        {
            _ = client.Companies.CreateAsync(company);
        });
        Assert.AreEqual("company.Signer.FirstName", error.ParamName);
        Assert.AreEqual(0, server.Connections);
    }

    [TestMethod]
    [DataRow("FirstName", 0xD800)]
    [DataRow("LastName", 0xDC00)]
    [DataRow("Title", 0xD800)]
    public async Task TestPdfUploadRejectsUnpairedSurrogateInSigner(string field, int codeUnit)
    {
        await using var server = LocalServer.WithBody("{}");
        using var client = new EcourierClient("key", server.Address);
        var invalid = "private-marker" + (char)codeUnit;
        var signer = new CompanyAuthorisationSignerData
        {
            FirstName = field == "FirstName" ? invalid : "Ada",
            LastName = field == "LastName" ? invalid : "Jensen",
            Title = field == "Title" ? invalid : "Director",
        };
        var data = new SubmitAuthorisationPdfData { Pdf = [1], Signer = signer };
        var error = Assert.ThrowsExactly<ArgumentException>(() =>
        {
            _ = client.Companies.SubmitAuthorisationPdfAsync("id", data);
        });
        Assert.AreEqual("data.Signer." + field, error.ParamName);
        Assert.DoesNotContain("private-marker", error.ToString());
        Assert.AreEqual(0, server.Connections);
    }

    [TestMethod]
    public async Task TestPdfUploadPreservesSignerText()
    {
        List<Received> requests = [];
        await using var server = LocalServer.Recording(requests, 400);
        using var client = new EcourierClient("key", server.Address);
        var signer = Signer;
        var data = new SubmitAuthorisationPdfData { Pdf = [0, 0xFF], Signer = signer };
        var error = await Assert.ThrowsAsync<BadRequestException>(() =>
            client.Companies.SubmitAuthorisationPdfAsync("id", data));
        using var response = error.Response;
        var parts = Conformance.FormPart.Of(requests.Single()).ToDictionary(part => part.Name, part => part.Content);
        CollectionAssert.AreEqual(Encoding.UTF8.GetBytes(signer.FirstName), parts["signer[first_name]"]);
        CollectionAssert.AreEqual(Encoding.UTF8.GetBytes(signer.LastName), parts["signer[last_name]"]);
        CollectionAssert.AreEqual(Encoding.UTF8.GetBytes(signer.Title), parts["signer[title]"]);
        CollectionAssert.AreEqual(data.Pdf, parts["pdf"]);
    }

    [TestMethod]
    public async Task TestInvoicePreservesSupplementaryCharacters()
    {
        List<Received> requests = [];
        await using var server = new LocalServer((stream, request, token) =>
        {
            requests.Add(request);
            return LocalServer.ReplyAsync(stream, """{"id":"sent"}""", 200, token);
        });
        using var client = new EcourierClient("key", server.Address);
        const string description = "📦 A𐀀�";
        var source = new RequestSample().Filled<InvoiceDocumentData>();
        var invoice = source with { Lines = [source.Lines[0] with { Description = description }] };
        await client.Documents.SendJsonAsync(Channel.Peppol, invoice);
        var json = JsonNode.Parse(requests.Single().Body);
        Assert.AreEqual(description, json!["document"]!["lines"]![0]!["description"]!.GetValue<string>());
    }

    [TestMethod]
    public async Task TestIdempotencyKeyWhitespace()
    {
        List<string?> keys = [];
        await using var server = new LocalServer((stream, request, token) =>
        {
            keys.Add(request.Header("Idempotency-Key"));
            return LocalServer.ReplyAsync(stream, """{"id":"sent"}""", 201, token);
        });
        using var client = new EcourierClient("key", server.Address);
        var invoice = new RequestSample().Filled<InvoiceDocumentData>();
        var scheme = IdentifierScheme.GLN;
        const string quoted = "\" job,7 \"";
        Func<string, Task>[] submissions =
        [
            key => client.Documents.SendJsonAsync(Channel.Peppol, invoice, key),
            key => client.Documents.SendXmlAsync([], Channel.Peppol, scheme, "1", scheme, "2", key),
        ];
        foreach (var send in submissions)
        {
            foreach (var key in new[] { " job", "job ", "\tjob", "job\t" })
            {
                var error = await Assert.ThrowsAsync<ArgumentException>(() => send(key));
                Assert.AreEqual("idempotencyKey", error.ParamName);
            }

            await send(quoted);
        }

        CollectionAssert.AreEqual(new[] { quoted, quoted }, keys);
    }

    [TestMethod]
    public async Task TestDisposedClientRejectsInvoiceBeforeSerialization()
    {
        await using var server = LocalServer.WithBody("{}");
        using var client = new EcourierClient("key", server.Address);
        client.Dispose();
        var invoice = new RequestSample().Filled<InvoiceDocumentData>() with
        {
            Lines = new UnreadList<InvoiceLineData>(),
        };
        Assert.ThrowsExactly<ObjectDisposedException>(() =>
        {
            _ = client.Documents.SendJsonAsync(Channel.Peppol, invoice);
        });
        Assert.AreEqual(0, server.Connections);
    }

    [TestMethod]
    public async Task TestPreCanceledSubmissionReturnsCanceledTaskBeforeSerialization()
    {
        await using var server = LocalServer.WithBody("{}");
        using var client = new EcourierClient("key", server.Address);
        var invoice = new RequestSample().Filled<InvoiceDocumentData>() with
        {
            Lines = new UnreadList<InvoiceLineData>(),
        };
        var token = new CancellationToken(canceled: true);
        var pending = client.Documents.SendJsonAsync(Channel.Peppol, invoice, cancellationToken: token);
        Assert.IsTrue(pending.IsCanceled);
        var error = await Assert.ThrowsAsync<OperationCanceledException>(() => pending);
        Assert.AreEqual(token, error.CancellationToken);
        Assert.AreEqual(0, server.Connections);
    }
}
