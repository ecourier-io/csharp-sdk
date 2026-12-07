using System.Text.Json;

namespace Ecourier;

/// <summary>Reads typed events from verified webhook bodies.</summary>
public static class WebhookEventFactory
{
    /// <summary>Returns a document event or preserves an unrecognised event and its payload.</summary>
    /// <param name="body">Original JSON body bytes. Verify the signature before parsing.</param>
    public static WebhookEvent FromRequestBody(byte[] body)
    {
        ArgumentNullException.ThrowIfNull(body);
        try
        {
            using var document = JsonDocument.Parse(body);
            return ModelReader.Read(document.RootElement, nameof(WebhookEvent), Parse, historical: true);
        }
        catch (JsonException)
        {
            // The parser's message can quote the body, which is private delivery data.
            throw new ArgumentException("The webhook body is not JSON.", nameof(body));
        }
        catch (UnreadableException failure)
        {
            throw new ArgumentException($"The webhook body cannot be read: {failure.Message}", nameof(body));
        }
    }

    private static WebhookEvent Parse(ModelReader json)
    {
        // A body has these two whatever its age. A field of the envelope below can be newer than the event.
        var name = json.OptionalString("event") ?? throw json.Missing("event");
        var id = json.OptionalString("event_id") ?? throw json.Missing("event_id");
        var kind = Kind(name);
        WebhookEvent result = kind == WebhookEventType.Unknown
            ? new UnknownWebhook { Event = kind, EventId = id, EventName = name, Payload = Payload(json) }
            : new DocumentWebhook { Event = kind, EventId = id, Document = Document(json) };
        return result with
        {
            OccurredAt = json.OptionalTimestamp("occurred_at"),
            Version = json.OptionalInteger("version"),
            TeamId = json.OptionalString("team_id"),
            Mode = json.OptionalValue("mode", static value => new Mode(value)),
            CompanyId = json.OptionalString("company_id"),
        };
    }

    private static WebhookEventType Kind(string name) => name switch
    {
        "Document.Send.Created" => WebhookEventType.DocumentSendCreated,
        "Document.Send.Delivered" => WebhookEventType.DocumentSendDelivered,
        "Document.Send.Failed" => WebhookEventType.DocumentSendFailed,
        "Document.Receive.Created" => WebhookEventType.DocumentReceiveCreated,
        "Document.Receive.Ready" => WebhookEventType.DocumentReceiveReady,
        "Document.Receive.Delivered" => WebhookEventType.DocumentReceiveDelivered,
        _ => WebhookEventType.Unknown,
    };

    // The payload outlives the parsed body, so it is copied out of it.
    private static JsonElement Payload(ModelReader json)
    {
        var payload = json.Raw("payload");
        return payload.ValueKind == JsonValueKind.Undefined ? default : payload.Clone();
    }

    private static DocumentData Document(ModelReader json)
    {
        var payload = json.OptionalSection("payload") ?? throw json.Missing("payload");
        return payload.OptionalObject("document", DocumentData.Read) ?? throw payload.Missing("document");
    }
}
