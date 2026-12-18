# eCourier C# SDK

Send and receive electronic business documents through Peppol and NemHandel. The SDK targets .NET 10 and also runs on .NET 11.

## Installation

```sh
dotnet add package ecourier
```

Import the public types with `using Ecourier;`. Supply your API key from your application’s secret store. The key selects test or live mode. The package has no dependencies, and works in an application that is trimmed or compiled with native AOT.

```csharp
using var client = new EcourierClient(apiKey,
    connectTimeout: TimeSpan.FromSeconds(10), requestTimeout: TimeSpan.FromSeconds(100));
var company = await client.Companies.FindAsync("company-id");
Console.WriteLine(company.Name);
```

Reuse one client across requests and threads. Read each response stream from one thread at a time and dispose it after reading. Dispose the client when your application finishes. Override the versioned API root with `baseUrl` when needed. Plain HTTP is supported for loopback testing.

Pass a `CancellationToken` as the last argument to an asynchronous request. Timeouts use `TimeSpan`. The request deadline covers the headers of a successful download. The caller can continue reading its body after that deadline.

A download that goes quiet still ends. An asynchronous read of a stream from `ContentAsXmlAsync`, `RenderAsHtmlAsync`, or `RenderAsPdfAsync` throws `IOException` when no byte arrives for as long as the request timeout. A synchronous read has no such limit, and neither has the body of an `HttpResponseMessage` from `GetAsync` or `RequestAsync`: pass a `CancellationToken` when you read it.

## Companies

List returns a paginator immediately. Enumerate its items to fetch pages as needed, or request a numbered page to read its totals. For a single filter value, pass a one-element list.

```csharp
var companies = client.Companies.List(country: ["DK"], perPage: 25);
await foreach (var item in companies.Items())
{
    Console.WriteLine(item.Name);
}

var page = await companies.PageAsync(2);
Console.WriteLine($"{page.CurrentPage} of {page.LastPage}");
```

For standard signing, create the company with its signer details. Use the returned company ID for subsequent calls.

```csharp
var signer = new CompanyAuthorisationSignerData { FirstName = "Ada", LastName = "Jensen", Title = "Director" };
var registered = await client.Companies.CreateAsync(new CreateCompanyData
{
    Name = "Example ApS",
    Country = "DK",
    CompanyNo = "12345678",
    Signer = signer,
});
var updated = await client.Companies.UpdateAsync(registered.Id, new UpdateCompanyData { Name = "Example A/S" });
Console.WriteLine(updated.Name);

using HttpResponseMessage raw = await client.Companies.GetAsync(registered.Id);
Console.WriteLine(await raw.Content.ReadAsStringAsync());
```

To delete the company created above, use its returned ID.

```csharp
await client.Companies.DeleteAsync(registered.Id);
```

**Custom signing.** If your team uses custom signing, supply the ID of the company the signed PDF belongs to, the PDF bytes, and that agreement’s signer. If a signer field contains an unpaired UTF-16 surrogate, the call throws `ArgumentException` before uploading the PDF. Its `ParamName` identifies the field, for example `data.Signer.FirstName`.

```csharp
var agreement = new SubmitAuthorisationPdfData { Pdf = signedPdf, Signer = signer };
await client.Companies.SubmitAuthorisationPdfAsync(customCompanyId, agreement);
```

## Documents

Filter the list by `type`, `ublId` or `ublUuid`. Each accepts multiple values.
Spaces, commas and leading zeroes are part of an identifier. Each list item exposes
`Ubl.Id` and `Ubl.Uuid` when available. The creation window includes `createdFrom`
and excludes `createdTo`. Use `DateTimeOffset` values for both bounds.
The SDK converts the bounds to UTC. The API accepts up to six fractional digits.

Pass `cancellationToken` by name when omitting the new send options.
For JSON and XML sends, set `idempotencyKey` to identify one submission.
If the outcome is uncertain, repeat the same request with the same key in the same team
and mode before expiry to get the original document ID. A different request with that
key returns HTTP 422 (`Api.IdempotencyConflict`). Quote keys containing commas.
The SDK rejects leading or trailing spaces and tabs. Spaces inside quotes are preserved.
The default lifetime is 24 hours. Set `idempotencyKeyTtl` in seconds (86400 to 2592000).
The SDK does not retry automatically. A send without a key or after expiry can create a duplicate.

The following calls assume an `InvoiceDocumentData` named `invoice`, XML bytes, and a destination stream. Decimal amounts and quantities are strings. Use `DateOnly` for issue and due dates and `DateTimeOffset` for timestamps.

Typed submissions and custom JSON requests preserve supplementary characters such as emoji. If a string contains an unpaired UTF-16 surrogate, the call throws `ArgumentException` before sending. Its `ParamName` identifies the field, for example `document.Lines[0].Description`.

```csharp
await foreach (var item in client.Documents.List(direction: [Direction.Receive]))
{
    Console.WriteLine(item.Id);
}

var document = await client.Documents.FindAsync(documentId);
Console.WriteLine(document.Status);
using HttpResponseMessage raw = await client.Documents.GetAsync(documentId);

var submission = await client.Documents.SendJsonAsync(Channel.Peppol, invoice);
Console.WriteLine(submission.Id);
await client.Documents.SendXmlAsync(xml, Channel.Peppol,
    IdentifierScheme.GLN, "5790000000001", IdentifierScheme.GLN, "5790000000002");

using var original = await client.Documents.ContentAsXmlAsync(documentId);
await original.CopyToAsync(destination);
using var html = await client.Documents.RenderAsHtmlAsync(documentId, locale: Locale.EN);
using var pdf = await client.Documents.RenderAsPdfAsync(documentId, locale: Locale.DA);
await client.Documents.MarkDeliveredAsync(documentId);
```

## Participants

Use the eCourier participant ID when updating or deleting a registration. The network identifier is the address used for lookup. Omit an optional property from the object initializer to leave it unset. Assign null to a nullable field to send an explicit JSON null.

```csharp
var page = await client.Participants.List(companyId: [companyId]).PageAsync(1);
Console.WriteLine(page.Total);
var participant = await client.Participants.CreateAsync(new CreateParticipantData
{
    CompanyId = companyId,
    Scheme = IdentifierScheme.GLN,
    Identifier = "5790000000001",
    Channels = [Channel.Peppol],
});
var updated = await client.Participants.UpdateAsync(participant.Id,
    new UpdateParticipantData { CapabilitySetId = null });
Console.WriteLine(updated.FullIdentifier);

var details = await client.Participants.FindAsync(participant.Id);
Console.WriteLine(details.FullIdentifier);
using HttpResponseMessage raw = await client.Participants.GetAsync(participant.Id);
```

To delete the participant created above, use its returned ID.

```csharp
await client.Participants.DeleteAsync(participant.Id);
```

## Lookup

Look up a network identifier under its channel and addressing scheme. The result has the participant's business card, with its websites and contacts, and the document types it has registered, each with its profiles. A participant with no business card in the network's directory has `null` for `EntityName`, `RegistrationDate`, and `OrgNo`, and still has its document types.

```csharp
var registration = await client.Lookup.FindParticipantAsync(Channel.Peppol, IdentifierScheme.GLN, networkId);
Console.WriteLine(registration.EntityName ?? "No business card");
foreach (var documentType in registration.DocumentTypes)
{
    var supported = documentType.Profiles.Count(profile => profile.Supported);
    Console.WriteLine($"{documentType.Name ?? documentType.Id}: {supported} supported profiles");
}

using HttpResponseMessage raw = await client.Lookup.GetAsync(Channel.Peppol, IdentifierScheme.GLN, networkId);
```

## Other requests

Supply a relative path under the client’s API root. The optional `json` argument accepts any `System.Text.Json.JsonElement`, including JSON null. Omit it for an absent body or use `body` for raw bytes.

Read the reply through `response.Content`. The SDK disposes the outgoing `response.RequestMessage.Content` when the exchange ends. Keep your original payload if you need to inspect what you sent.

```csharp
var query = new Dictionary<string, string[]> { ["filter[country][]"] = ["DK", "SE"] };
using HttpResponseMessage response = await client.RequestAsync("GET", "companies", query: query);
Console.WriteLine(await response.Content.ReadAsStringAsync());
```

## Errors

An API error carries the HTTP status, server message, optional machine-readable `ErrorCode`, and the original `HttpResponseMessage`. Its body stays readable after the exception is raised. Server messages and response bodies may contain customer data.

The same request lifetime applies on failure. Use `error.Response.Content` for the server’s reply and your retained payload for the outgoing request.

| HTTP status | Exception |
| --- | --- |
| 400 | `BadRequestException` |
| 401 | `AuthenticationException` |
| 402 | `PaymentRequiredException` |
| 403 | `ForbiddenException` |
| 404 | `NotFoundException` |
| 410 | `GoneException` |
| 422 | `ValidationException` |
| 424 | `FailedDependencyException` |
| 429 | `RateLimitExceededException` |
| Other unsuccessful status | `EcourierException` |

```csharp
try
{
    await client.Companies.FindAsync(companyId);
}
catch (ValidationException error)
{
    foreach (var field in error.Errors.Keys)
    {
        Console.WriteLine(field);
    }
}
catch (RateLimitExceededException error)
{
    Console.WriteLine($"Try again in {error.RetryAfter} seconds. The limit resets at {error.ResetsAt}.");
}
catch (EcourierException error)
{
    Console.WriteLine($"{error.Status} ({error.ErrorCode})");
}
```

**Rate limit.** The API answers 429 to a team that sends more requests in a minute than its limit. The SDK never sends the request again by itself. `RateLimitExceededException` says when to try again: `RetryAfter` is the number of seconds to wait, `Limit` and `Remaining` are the requests the team can make in a minute and has left, and `ResetsAt` is when the limit resets. Each is read from a header of the response, and is `null` when the response has no such header or one that is not a whole number.

A transport failure or timeout raises `NetworkException` with its cause in `InnerException`. Invalid arguments raise `ArgumentException`, which names the parameter and never quotes its value. A call on a disposed client raises `ObjectDisposedException`. Both are thrown at the call, before a task is returned.

A successful response that the SDK cannot read raises `UnexpectedResponseException`, which has the original `HttpResponseMessage` as `Response`: the body is not JSON, or is not a JSON object. Two exceptions extend it, so one `catch` takes all three. `MissingResponseFieldException` is raised for a required field that is missing, and `InvalidResponseFieldException` for a value its field cannot hold, such as a number where text belongs. Both name the type being read as `DataClass` and the field as `Field`. None of the three is an `EcourierException`.

For malformed JSON, the inner `JsonException` carries the line number and byte position when the parser supplies them. The diagnostic omits response text. The original bytes remain available through `UnexpectedResponseException.Response.Content`.

Network enum values preserve their wire spelling, including one introduced after this version. Compare a channel with `Channel.Peppol` or read its text with `ToString()`. Create a changed copy of a model using a `with` expression. Record equality compares list properties by reference. For optional request fields, equality also accounts for whether you set the field. Leaving `CapabilitySetId` unset and assigning it `null` produce different requests and unequal records.

## Webhooks

Read the exact request bytes and verify the signature before parsing. Deduplicate deliveries by `EventId`, persist or enqueue the work, and respond with 2xx quickly. eCourier retries unsuccessful deliveries. A historical document snapshot can have empty fields, including fields normally required by the REST API. An empty string or object is `null`, an empty list has no items, an empty `DateTimeOffset` is its default value, and an empty enum value has an empty string.

```csharp
if (!WebhookSignature.Verify(body, signature, secret))
{
    return false;
}

var delivery = WebhookEventFactory.FromRequestBody(body);
Console.WriteLine(delivery.EventId);
if (delivery is DocumentWebhook known)
{
    Console.WriteLine(known.Document.Id);
}

if (delivery is UnknownWebhook unknown)
{
    Console.WriteLine(unknown.EventName);
}

return true;
```

## Testing your code

The client, the resources, and the paginator are sealed classes, so a mocking library cannot replace them. Put the calls your code makes behind an interface of your own, and replace that in a unit test. The response types are records with public properties, so a test can make one with an object initializer. To test the calls themselves, start an HTTP server on loopback and pass its address as `baseUrl`.

See the [eCourier documentation](https://docs.ecourier.io/) for integration guides and network requirements.
