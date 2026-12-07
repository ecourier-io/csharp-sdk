using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ecourier.Tests.Conformance;

internal static partial class Caller
{
    // Verifies a webhook's body, and parses it where the fixture expects something of that.
    internal static JsonObject Webhook(byte[] body, string? signature, string secret, bool parse)
    {
        var result = new JsonObject { ["verify"] = WebhookSignature.Verify(body, signature, secret) };
        if (!parse)
        {
            return result;
        }

        try
        {
            var value = WebhookEventFactory.FromRequestBody(body);
            result["parse"] = EventResult(value);
        }
        catch (ArgumentException failure)
        {
            var text = failure.ToString();
            if (text.Contains("test-api-key", StringComparison.Ordinal) ||
                secret.Length > 0 && text.Contains(secret, StringComparison.Ordinal))
            {
                throw new Mismatch("expect.parse.error");
            }

            result["parse"] = new JsonObject { ["error"] = "invalid_argument" };
        }

        return result;
    }

    private static JsonObject EventResult(WebhookEvent value)
    {
        var fields = new JsonObject();
        foreach (var property in value.GetType().GetProperties())
        {
            if (property.Name is "Document" or "Payload" or "Event")
            {
                continue;
            }

            fields[JsonNamingPolicy.SnakeCaseLower.ConvertName(property.Name)] = Project(property.GetValue(value));
        }

        if (value is DocumentWebhook known)
        {
            fields["payload"] = new JsonObject { ["document"] = Project(known.Document) };
            fields["event"] = value.Event.ToString().Replace("DocumentSend", "Document.Send.", StringComparison.Ordinal)
                .Replace("DocumentReceive", "Document.Receive.", StringComparison.Ordinal);
        }
        else if (value is UnknownWebhook unknown)
        {
            fields["payload"] = unknown.Payload.ValueKind == JsonValueKind.Undefined ? null :
                JsonSerializer.SerializeToNode(unknown.Payload);
            fields["event"] = unknown.EventName;
        }

        return new JsonObject
        {
            ["class"] = value.GetType().Name,
            ["event"] = value.Event.ToString(),
            ["fields"] = fields,
        };
    }
}
