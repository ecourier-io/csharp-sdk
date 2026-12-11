using Ecourier;

namespace Ecourier.Tests;

// These examples are compiled against both the project reference and the installed package.
internal static class Examples
{
    internal static async Task ConnectAsync(string apiKey)
    {
        using var client = new EcourierClient(apiKey,
            connectTimeout: TimeSpan.FromSeconds(10), requestTimeout: TimeSpan.FromSeconds(100));
        var company = await client.Companies.FindAsync("company-id");
        Console.WriteLine(company.Name);
    }

    internal static async Task CompaniesAsync(EcourierClient client)
    {
        var companies = client.Companies.List(country: ["DK"], perPage: 25);
        await foreach (var item in companies.Items())
        {
            Console.WriteLine(item.Name);
        }

        var page = await companies.PageAsync(2);
        Console.WriteLine($"{page.CurrentPage} of {page.LastPage}");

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
        await client.Companies.DeleteAsync(registered.Id);
    }

    internal static async Task CustomSigningAsync(EcourierClient client, string customCompanyId,
        byte[] signedPdf, CompanyAuthorisationSignerData signer)
    {
        var agreement = new SubmitAuthorisationPdfData { Pdf = signedPdf, Signer = signer };
        await client.Companies.SubmitAuthorisationPdfAsync(customCompanyId, agreement);
    }

    internal static async Task DocumentsAsync(EcourierClient client, string documentId,
        InvoiceDocumentData invoice, byte[] xml, Stream destination)
    {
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
    }

    internal static async Task ParticipantsAsync(EcourierClient client, string companyId)
    {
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
        await client.Participants.DeleteAsync(participant.Id);
    }

    internal static async Task LookupAsync(EcourierClient client, string networkId)
    {
        var registration = await client.Lookup.FindParticipantAsync(Channel.Peppol, IdentifierScheme.GLN, networkId);
        Console.WriteLine(registration.EntityName ?? "No business card");
        foreach (var documentType in registration.DocumentTypes)
        {
            var supported = documentType.Profiles.Count(profile => profile.Supported);
            Console.WriteLine($"{documentType.Name ?? documentType.Id}: {supported} supported profiles");
        }

        using HttpResponseMessage raw = await client.Lookup.GetAsync(Channel.Peppol, IdentifierScheme.GLN, networkId);
    }

    internal static async Task CustomRequestAsync(EcourierClient client)
    {
        var query = new Dictionary<string, string[]> { ["filter[country][]"] = ["DK", "SE"] };
        using HttpResponseMessage response = await client.RequestAsync("GET", "companies", query: query);
        Console.WriteLine(await response.Content.ReadAsStringAsync());
    }

    internal static bool VerifyDelivery(byte[] body, string? signature, string secret)
    {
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
    }

    internal static async Task HandleErrorsAsync(EcourierClient client, string companyId)
    {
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
    }
}
